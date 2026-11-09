using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Pure series cases and real round lifecycle integration, without saving scenes.</summary>
[InitializeOnLoad]
public static class LocalSeriesChecks
{
    private const string Pending = "LocalSeriesChecks.Pending";
    private static readonly StringBuilder report = new();
    private static readonly Stack<IEnumerator> routines = new();
    private static LocalSeriesSession session;
    private static Keyboard keyboard;
    static LocalSeriesChecks()
    {
        EditorApplication.playModeStateChanged += mode =>
        {
            if (mode == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            { SessionState.SetBool(Pending, false); EditorApplication.delayCall += Begin; }
            if (mode == PlayModeStateChange.ExitingPlayMode) Cleanup();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
    }
    [MenuItem("Tools/Local Match/4 Run Rules and Round Lifecycle Checks")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Exit Play Mode and preserve unsaved scenes.");
        EditorSceneManager.OpenScene(LocalSeriesSetup.ScenePath); SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
    }
    private static void Check(bool ok, string name)
    { report.AppendLine((ok ? "PASS " : "FAIL ") + name); Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/LocalSeriesChecks.txt", report.ToString()); }
    private static IEnumerator Wait(float seconds)
    { double end = Time.timeAsDouble + seconds; while (Time.timeAsDouble < end) yield return null; }
    private static void Begin()
    {
        report.Clear(); report.AppendLine("Pure authority rules and Unity Play Mode lifecycle. API-driven actions, not manual gameplay or network validation.");
        session = UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        keyboard = InputSystem.AddDevice<Keyboard>("Series test keyboard");
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        routines.Push(Suite()); EditorApplication.update += Tick;
    }
    private static void Rules()
    {
        for (int firstSurvivor = 1; firstSurvivor <= 2; firstSurvivor++)
        for (int winner1 = 1; winner1 <= 2; winner1++)
        for (int winner2 = 1; winner2 <= 2; winner2++)
        {
            var state = new SeriesState(); string label = $"roles={firstSurvivor}, winners={winner1}/{winner2}";
            Check(state.Current == SeriesState.Phase.Start && state.Begin() && state.Current == SeriesState.Phase.AssigningRoles && state.AssignRoles(firstSurvivor)
                && state.StartRound(), label + " explicit initial states and roles");
            var role1 = state.RoleOf(winner1);
            Check(state.CompleteRound(1, role1) && !state.CompleteRound(1, role1) && state.Wins(winner1) == 1 && state.Results.Count == 1, label + " result registered exactly once");
            Check(state.Continue() && state.Current == SeriesState.Phase.SwitchingRoles && state.Continue()
                && state.SurvivorPlayer == 3 - firstSurvivor && state.Current == SeriesState.Phase.PreparingRound && state.StartRound(), label + " mandatory role swap");
            Check(!state.CompleteRound(1, role1) && state.CompleteRound(2, state.RoleOf(winner2)), label + " stale result rejected and round two recorded");
            state.Continue();
            if (winner1 == winner2)
                Check(state.Current == SeriesState.Phase.FinalResult && state.Winner == winner1 && state.Wins(winner1) == 2
                    && !state.AssignRoles(1) && !state.StartRound(), label + " two consecutive wins finish after two rounds");
            else
            {
                Check(state.Current == SeriesState.Phase.PreparingDecider && state.Round == 3 && state.Winner == 0 && state.Wins(1) == 1 && state.Wins(2) == 1, label + " split wins require decisive round");
                int deciderSurvivor = firstSurvivor;
                Check(state.AssignRoles(deciderSurvivor) && state.StartRound() && state.CompleteRound(3, SeriesState.Role.Monster)
                    && state.Continue() && state.Current == SeriesState.Phase.FinalResult && state.Winner == 3 - deciderSurvivor, label + " decisive winner overrides streak requirement");
            }
            Check(state.Restart() && state.Current == SeriesState.Phase.Start && state.Round == 0 && state.Wins(1) == 0 && state.Wins(2) == 0
                && state.Results.Count == 0 && state.Winner == 0, label + " complete new match reset");
        }
        // The local authority uses Unity's real RNG; save/restore only runtime RNG state.
        var randomState = UnityEngine.Random.state;
        var seenInitial = new HashSet<int>(); var seenDecider = new HashSet<int>();
        try
        {
            UnityEngine.Random.InitState(192881);
            for (int i = 0; i < 100; i++)
            {
                var go = new GameObject("Temporary random role authority");
                try
                {
                    var authority = go.AddComponent<LocalSeriesSession>(); authority.Advance(); authority.Advance(); seenInitial.Add(authority.State.SurvivorPlayer);
                    var state = authority.State; state.StartRound(); state.CompleteRound(1, state.RoleOf(1)); state.Continue(); state.Continue();
                    state.StartRound(); state.CompleteRound(2, state.RoleOf(2)); state.Continue(); authority.Advance(); seenDecider.Add(state.SurvivorPlayer);
                }
                finally { UnityEngine.Object.DestroyImmediate(go); }
            }
            Check(seenInitial.SetEquals(new[] {1, 2}) && seenDecider.SetEquals(new[] {1, 2}), "real authority RNG reaches both role assignments in first and decisive rounds (100 samples; not a statistical fairness proof)");
        }
        finally { UnityEngine.Random.state = randomState; }
    }
    private static IEnumerator Suite()
    {
        Rules();
        session.Advance(); session.Advance(); int firstSurvivor = session.State.SurvivorPlayer;
        Check(session.State.Current == SeriesState.Phase.PreparingRound && session.Advance(), "runtime round preparation creates independent actors and real exploration route");
        yield return Wait(0.3f);
        var root1 = session.RoundInstance;
        var combat = session.Combat; var exploration = combat.GetComponent<LocalExploration>();
        var monster = root1.GetComponentInChildren<MonsterMotor>();
        Check(combat.State.CanAct && monster.Combat == combat && combat.MonsterStatus == monster.GetComponent<LocalMonsterStatus>(), "new monster and survivor share only the existing round combat adapter");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1)); yield return Wait(0.08f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Wait(0.05f);
        bool firstKey = session.ObservedPlayer == 1;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F2)); yield return Wait(0.08f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Wait(0.05f);
        Check(firstKey && session.ObservedPlayer == 2, "F1/F2 virtual keyboard changes observed player through actual HUD test bindings");
        foreach (string character in LocalSeriesSetup.Characters)
        {
            SurvivorCharacterSetup.ApplyVisual(combat.gameObject, character); yield return Wait(0.12f);
            var animator = combat.GetComponentInChildren<Animator>(); var sample = new SurvivorPoseSample(animator);
            for (int i = 0; i < 10; i++) { yield return Wait(0.03f); sample.Capture(); }
            Check(animator.avatar.isHuman && animator.avatar.isValid && !animator.applyRootMotion && sample.BoneCount >= 10 && sample.Finite
                && combat.GetComponent<SurvivorAbilities>().AnimationSet == AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character)), character + " uses own rig, animation set and ability within round");
        }
        var abilityBeforeReset = combat.GetComponent<SurvivorAbilities>();
        Check(abilityBeforeReset.TryActivate() && abilityBeforeReset.TryFire() && abilityBeforeReset.State.UnlimitedAmmo && abilityBeforeReset.State.Uses == 1,
            "real Police aimed shot starts cooldown before round reset");
        monster.GetComponent<LocalMonsterStatus>().Stun(6);
        var disposableTrap = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Trap), root1.transform);
        disposableTrap.transform.position = Vector3.up * 100; // Isolated lifecycle fixture, not a gameplay placement assertion.
        Check(session.Observe(firstSurvivor) && combat.GetComponent<SurvivorInput>().enabled && !monster.GetComponent<MonsterInput>().enabled,
            "observed survivor player owns survivor controls only");
        Check(session.Observe(3 - firstSurvivor) && !combat.GetComponent<SurvivorInput>().enabled && monster.GetComponent<MonsterInput>().enabled,
            "observed monster player owns monster controls only");
        session.Observe(firstSurvivor);
        yield return Escape(exploration, combat.GetComponent<Rigidbody>());
        yield return Wait(0.15f);
        Check(session.State.Current == SeriesState.Phase.RoundResult && session.State.Results[0].Winner == firstSurvivor
            && session.State.Wins(firstSurvivor) == 1, "real key/door/exit escape awards round to assigned survivor identity");
        Check(!combat.GetComponent<SurvivorInput>().enabled && !monster.GetComponent<MonsterInput>().enabled && monster.SessionLocked,
            "round result releases cursor and blocks both role inputs");
        session.Advance(); session.Advance(); session.Advance(); yield return Wait(0.2f);
        combat = session.Combat; var newExploration = combat.GetComponent<LocalExploration>();
        Check(root1 == null && session.State.Round == 2 && session.State.SurvivorPlayer == 3 - firstSurvivor
            && session.State.Wins(firstSurvivor) == 1 && !newExploration.HasKey && !newExploration.DoorOpened && !newExploration.Completed
            && !combat.State.Wounded && combat.State.Captures == 0 && combat.State.Day == 1 && combat.GetComponent<SurvivorAbilities>().State.Uses == 0
            && !session.RoundInstance.GetComponentInChildren<LocalMonsterStatus>().IsStunned && disposableTrap == null,
            "new round disposes old world, swaps roles, preserves scores, resets exploration/combat/abilities");
        SurvivorCharacterSetup.ApplyVisual(combat.gameObject, "police");
        Check(combat.GetComponent<SurvivorAbilities>().State.UnlimitedAmmo && combat.GetComponent<SurvivorAbilities>().State.Remaining(Time.timeAsDouble) == 0,
            "new survivor instance begins with unlimited ammunition and no ability cooldown");
        yield return CaptureThreeTimes(); yield return Wait(0.1f);
        Check(session.State.Current == SeriesState.Phase.RoundResult && session.State.Wins(firstSurvivor) == 2 && session.State.Winner == firstSurvivor,
            "three real captures in round two award same player a consecutive second win");
        session.Advance(); Check(session.State.Current == SeriesState.Phase.FinalResult, "runtime final result state");
        Check(session.NewMatch() && session.State.Current == SeriesState.Phase.Start && session.State.Results.Count == 0 && session.Combat == null,
            "new match command clears series results and round instance");
        yield return Wait(0.1f);
        // A split result through actual escape in both rounds exercises runtime decisive flow.
        session.Advance(); session.Advance(); session.Advance(); yield return Wait(0.2f);
        yield return Escape(session.Combat.GetComponent<LocalExploration>(), session.Combat.GetComponent<Rigidbody>()); yield return Wait(0.1f);
        session.Advance(); session.Advance(); session.Advance(); yield return Wait(0.2f);
        yield return Escape(session.Combat.GetComponent<LocalExploration>(), session.Combat.GetComponent<Rigidbody>()); yield return Wait(0.1f);
        session.Advance(); Check(session.State.Current == SeriesState.Phase.PreparingDecider && session.State.Wins(1) == 1 && session.State.Wins(2) == 1, "runtime split escapes lead to decisive round announcement");
        session.Advance(); Check(session.State.Current == SeriesState.Phase.PreparingRound && (session.State.SurvivorPlayer == 1 || session.State.SurvivorPlayer == 2), "runtime decisive roles assigned by authority");
        session.Advance(); yield return Wait(0.2f);
        yield return Escape(session.Combat.GetComponent<LocalExploration>(), session.Combat.GetComponent<Rigidbody>()); yield return Wait(0.1f);
        int expected = session.State.SurvivorPlayer; session.Advance();
        Check(session.State.Current == SeriesState.Phase.FinalResult && session.State.Winner == expected && session.State.Results.Count == 3, "runtime third round escape determines final winner");
        Check(session.NewMatch(), "second complete session reset succeeds");
    }
    private static IEnumerator Escape(LocalExploration exploration, Rigidbody body)
    {
        foreach (string name in new[] { "key", "door", "exit" })
        {
            var target = (GameObject)new SerializedObject(exploration).FindProperty(name).objectReferenceValue;
            body.position = new Vector3(target.transform.position.x, 1.05f, target.transform.position.z - 0.65f); body.linearVelocity = Vector3.zero; Physics.SyncTransforms();
            yield return Wait(0.15f); exploration.TryInteract(); yield return null;
        }
        Check(exploration.HasKey && exploration.DoorOpened && exploration.Completed, "actual existing exploration interactions complete key, door and exit");
    }
    private static IEnumerator CaptureThreeTimes()
    {
        var combat = session.Combat; var target = combat.GetComponent<Rigidbody>(); var monster = session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>();
        for (int day = 0; day < 3; day++)
        {
            for (int hit = 0; hit < 2; hit++)
            {
                monster.position = target.position + Vector3.forward * 1.2f; monster.linearVelocity = Vector3.zero; Physics.SyncTransforms();
                yield return Wait(0.12f); combat.TryAttack(false); yield return Wait(Mathf.Max(1.4f,(float)combat.State.DayTransitionRemaining(Time.timeAsDouble)+.15f));
            }
            Check(combat.State.Captures == day + 1, "existing combat capture " + (day + 1));
        }
    }
    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try { if (routines.Count == 0) { Finish(); return; } var current = routines.Peek(); if (!current.MoveNext()) routines.Pop(); else if (current.Current is IEnumerator nested) routines.Push(nested); }
        catch (Exception error) { Check(false, "Unexpected exception: " + error); Finish(); }
    }
    private static void Finish() { Debug.Log("LOCAL SERIES CHECKS\n" + report); Cleanup(); EditorApplication.isPlaying = false; }
    private static void Cleanup()
    {
        EditorApplication.update -= Tick; routines.Clear();
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard); keyboard = null;
    }
}
