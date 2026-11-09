using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Playables;

/// <summary>Final-pose and ability-return regression tests. Runtime clones never alter saved scenes.</summary>
[InitializeOnLoad]
public static class SurvivorPoseChecks
{
    private const string Pending = "SurvivorPoseChecks.Pending";
    private static readonly Stack<IEnumerator> Routines = new();
    private static readonly StringBuilder Report = new();
    private static readonly string[] States = { "Idle", "Walk", "Running", "Crouch Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run" };
    private static Keyboard keyboard;
    private static GameObject template, player, floor, preview;
    private static Rigidbody body;
    private static Animator animator;
    private static SurvivorAbilities ability;
    private static LocalCombat combat;
    private static Transform monster;
    private static Vector3 monsterPosition, modelPosition, modelScale;
    private static string character;
    private static bool mansion;
    private static PlayableGraph graph;
    private static Vector3 StartPosition => new(0, 1.1f, 1000);

    static SurvivorPoseChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            { SessionState.SetBool(Pending, false); EditorApplication.delayCall += Begin; }
            if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
    }
    [MenuItem("Tools/Survivor Animation/Run Final Pose and Ability Return Checks")]
    public static void Run() => Start(false);
    [MenuItem("Tools/Survivor Animation/Run Mansion Final Pose Checks")]
    public static void RunMansion() => Start(true);
    private static void Start(bool inMansion)
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Exit Play Mode and save your scene changes first.");
        EditorSceneManager.OpenScene(inMansion ? "Assets/Scenes/MansionScene.unity" : "Assets/Scenes/GameplayTestScene.unity");
        SessionState.SetBool(Pending + ".Mansion", inMansion); SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }
    private static string ReportPath => mansion ? "Logs/MansionFinalPoseChecks.txt" : "Logs/SurvivorFinalPoseChecks.txt";
    private static void Check(bool ok, string message)
    {
        Report.AppendLine((ok ? "PASS " : "FAIL ") + character + ": " + message);
        Directory.CreateDirectory("Logs"); File.WriteAllText(ReportPath, Report.ToString());
    }
    private static void Begin()
    {
        try
        {
            mansion = SessionState.GetBool(Pending + ".Mansion", false);
            Report.Clear(); Report.AppendLine("Automated Unity Play Mode final-pose tests, virtual input, runtime clones and isolated floor. Not manual gameplay.");
            Report.AppendLine("Scene: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
            template = UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>().gameObject;
            var originalCombat = template.GetComponent<LocalCombat>();
            if (originalCombat != null)
            {
                monster = (Transform)new SerializedObject(originalCombat).FindProperty("monster").objectReferenceValue;
                monsterPosition = monster.position;
            }
            template.SetActive(false);
            floor = GameObject.CreatePrimitive(PrimitiveType.Cube); floor.name = "Runtime final pose test floor";
            floor.transform.position = new Vector3(0, -0.1f, 1000); floor.transform.localScale = new Vector3(30, 0.2f, 30);
            keyboard = InputSystem.AddDevice<Keyboard>("FinalPoseValidationKeyboard");
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            Routines.Push(Suite()); EditorApplication.update += Tick;
        }
        catch (Exception error) { Fail(error); }
    }
    private static IEnumerator Wait(float seconds)
    { double end = Time.timeAsDouble + seconds; while (Time.timeAsDouble < end) yield return null; }
    private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    private static void ResetPosition() { body.position = StartPosition; body.linearVelocity = Vector3.zero; Physics.SyncTransforms(); }
    private static void CreatePlayer(string name)
    {
        character = name;
        player = UnityEngine.Object.Instantiate(template); player.name = "Runtime pose test " + name;
        if (name != "Duelista") SurvivorCharacterSetup.ApplyVisual(player, name);
        body = player.GetComponent<Rigidbody>(); body.position = StartPosition;
        player.SetActive(true);
        animator = player.GetComponentInChildren<Animator>(); ability = player.GetComponent<SurvivorAbilities>(); combat = player.GetComponent<LocalCombat>();
        modelPosition = animator.transform.localPosition; modelScale = animator.transform.localScale;
        if (monster != null) monster.position = StartPosition + Vector3.right * 10;
        var follow = Camera.main.GetComponent<FollowCamera>();
        if (follow != null)
        {
            follow.enabled = false; var settings = new SerializedObject(follow);
            settings.FindProperty("target").objectReferenceValue = player.transform;
            settings.FindProperty("posturePivot").objectReferenceValue = new SerializedObject(player.GetComponent<LocalCrouch>()).FindProperty("cameraPivot").objectReferenceValue;
            settings.ApplyModifiedPropertiesWithoutUndo(); follow.enabled = true;
        }
        Keys();
    }
    private static string ClipName(int index) => character == "YoungBoy"
        ? new[] { "Idle", "Walking", "Running", "Crouching Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run" }[index]
        : new[] { "Idle", character == "Duelista" ? "walkNew" : "Walk", "Running", "Crouch Idle", "CrouchWalk", "Injured Idle", "Injured Walk", "Injured Run" }[index];
    private static IEnumerator StatePose(int index, string phase)
    {
        ResetPosition();
        bool moving = index == 1 || index == 2 || index == 4 || index == 6 || index == 7;
        var keys = new List<Key>(); if (moving) keys.Add(Key.W);
        if (index == 2 || index == 7) keys.Add(Key.LeftShift);
        if (index == 3 || index == 4) keys.Add(Key.C);
        Keys(keys.ToArray()); yield return Wait(0.25f);
        var pose = new SurvivorPoseSample(animator); float time = animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        Vector3 position = body.position;
        double end = Time.timeAsDouble + 0.35f;
        while (Time.timeAsDouble < end) { pose.Capture(); yield return null; }
        var state = animator.GetCurrentAnimatorStateInfo(0); var clips = animator.GetCurrentAnimatorClipInfo(0);
        bool clip = clips.Length == 1 && clips[0].clip == SurvivorCharacterSetup.Clip(character, ClipName(index));
        bool stable = !animator.applyRootMotion && Vector3.Distance(modelPosition, animator.transform.localPosition) < 0.005f && Vector3.Distance(modelScale, animator.transform.localScale) < 0.001f;
        bool physical = !moving || Vector3.Distance(position, body.position) > 0.2f;
        bool layerOff = animator.GetLayerWeight(animator.GetLayerIndex("Abilities")) < 0.001f;
        bool advancing = state.normalizedTime > time + 0.01f;
        bool resting = index == 0 || index == 3 || index == 5;
        float referenceError = !pose.Moving && resting ? SurvivorPoseSample.ReferenceError(animator, ability.AnimationSet.model,
            SurvivorCharacterSetup.Clip(character, ClipName(index)), state.normalizedTime) : -1;
        bool poseValid = pose.Moving || (resting && referenceError >= 0 && referenceError < 1f);
        Check(state.IsName(States[index]) && clip && poseValid && stable && physical && layerOff && advancing,
            $"{phase} {States[index]} clip={clip}, finalPose={poseValid}, joints={pose.BoneCount}, travel={pose.AngularTravel:F3}, restingReferenceError={referenceError:F3}, timeAdvances={advancing}, physical={physical}, stableRoot={stable}, abilityLayerOff={layerOff}");
    }
    private static IEnumerator SpecialPose(string stateName, AnimationClip expected, Key[] keys)
    {
        Keys(keys.Concat(new[] { Key.Q }).ToArray()); yield return Wait(0.08f); Keys(keys);
        var pose = new SurvivorPoseSample(animator);
        double end = Time.timeAsDouble + 0.15f;
        while (Time.timeAsDouble < end) { pose.Capture(); yield return null; }
        int layer = animator.GetLayerIndex("Abilities"); var clips = animator.GetCurrentAnimatorClipInfo(layer);
        bool correct = clips.Any(c => c.clip == expected) && animator.GetCurrentAnimatorStateInfo(layer).IsName(stateName);
        float referenceError = !pose.Moving && stateName == "Pistol Idle" ? SurvivorPoseSample.ReferenceError(animator, ability.AnimationSet.model,
            expected, animator.GetCurrentAnimatorStateInfo(layer).normalizedTime) : -1;
        bool poseValid = pose.Moving || (stateName == "Pistol Idle" && referenceError >= 0 && referenceError < 1f);
        Check((ability.State.Uses > 0 || ability.Aiming) && correct && poseValid && animator.GetLayerWeight(layer) > 0.99f && !animator.applyRootMotion,
            $"Q {stateName} correctClip={correct}, finalPose={poseValid}, travel={pose.AngularTravel:F3}, restingReferenceError={referenceError:F3}, layerWeight={animator.GetLayerWeight(layer):F2}");
    }
    private static IEnumerator PreviewClip(AnimationClip clip, string name, bool requireMotion = true)
    {
        // Hit/Death are validated on their own rig without inventing new gameplay triggers.
        preview = UnityEngine.Object.Instantiate(ability.AnimationSet.model);
        preview.name = "Runtime clip preview " + name; preview.transform.position = StartPosition + Vector3.right * 6;
        var target = preview.GetComponent<Animator>(); target.runtimeAnimatorController = null; target.applyRootMotion = false;
        graph = PlayableGraph.Create("Survivor clip validation"); graph.SetTimeUpdateMode(DirectorUpdateMode.GameTime);
        var playable = AnimationClipPlayable.Create(graph, clip);
        AnimationPlayableOutput.Create(graph, "Pose", target).SetSourcePlayable(playable); graph.Play();
        yield return Wait(0.08f); var pose = new SurvivorPoseSample(target);
        double end = Time.timeAsDouble + Mathf.Max(0.1f, clip.length + 0.05f);
        while (Time.timeAsDouble < end) { pose.Capture(); yield return null; }
        Check(clip.isHumanMotion && playable.GetTime() >= clip.length && (pose.Moving || (!requireMotion && pose.Finite && pose.BoneCount >= 10)) && !target.applyRootMotion,
            $"isolated {name} full clip length={clip.length:F2}s, evaluatedTime={playable.GetTime():F2}s, sourceMotion={pose.Moving}, travel={pose.AngularTravel:F3}; not a gameplay trigger");
        graph.Destroy(); UnityEngine.Object.DestroyImmediate(preview); preview = null;
    }
    private static IEnumerator Suite()
    {
        foreach (string name in new[] { "Duelista", "YoungBoy", "police" })
        {
            CreatePlayer(name); yield return Wait(0.2f);
            for (int i = 0; i < 5; i++) yield return StatePose(i, "before ability");
            if (combat != null)
            {
                Keys(); ResetPosition(); yield return Wait(0.12f);
                monster.position = body.position + Vector3.forward; Physics.SyncTransforms(); combat.TryAttack();
                Check(combat.State.Wounded && combat.State.HitsToday == 1, "existing combat applies injury");
                monster.position = StartPosition + Vector3.right * 10;
                while(player.GetComponent<SurvivorAbilityPresentation>().ReactingToHit) yield return null;
                yield return Wait(0.15f);
                for (int i = 5; i < 8; i++) yield return StatePose(i, "before ability");
            }
            Keys(); ResetPosition(); yield return Wait(0.2f);
            if (name == "Duelista") yield return SpecialPose("Parry", ability.AnimationSet.special, Array.Empty<Key>());
            else if (name == "YoungBoy") yield return SpecialPose("Dodge", ability.AnimationSet.special, new[] { Key.W });
            else
            {
                yield return SpecialPose("Pistol Idle", ability.AnimationSet.special, Array.Empty<Key>());
                yield return Wait(0.6f);
                // Separate presentation case; cooldown/ammunition rules are tested by SurvivorAbilityChecks.
                ability.Configure(ability.State.Ability, ability.AnimationSet);
                Keys(Key.W, Key.LeftShift); yield return Wait(0.1f);
                yield return SpecialPose("Pistol Run", ability.AnimationSet.specialRun, new[] { Key.W, Key.LeftShift });
            }
            if(name=="police"){ability.TryFire();ability.TryActivate();}
            Keys(); double timeout = Time.timeAsDouble + ability.AnimationSet.special.length + 2;
            while (ability.Presenting && Time.timeAsDouble < timeout) yield return null;
            yield return Wait(0.2f);
            Check(!ability.Presenting && animator.GetLayerWeight(animator.GetLayerIndex("Abilities")) < 0.001f && ability.State.Remaining(Time.timeAsDouble) > 0,
                "ability ends, override layer releases, cooldown continues");
            if (combat != null)
            {
                for (int i = 5; i < 8; i++) yield return StatePose(i, "after ability");
                yield return StatePose(3, "after ability wounded"); yield return StatePose(4, "after ability wounded");
                Check(combat.State.Wounded && combat.State.HitsToday == 1, "ability preserves injury");
            }
            else for (int i = 0; i < 5; i++) yield return StatePose(i, "after ability");
            Keys(); yield return Wait(0.2f);
            // A fresh activation case also catches a zero-weight layer retaining its previous clip time.
            ability.Configure(ability.State.Ability, ability.AnimationSet);
            yield return SpecialPose(name == "Duelista" ? "Parry" : name == "YoungBoy" ? "Dodge" : "Pistol Idle", ability.AnimationSet.special,
                name == "YoungBoy" ? new[] { Key.W } : Array.Empty<Key>());
            if(name=="police")ability.TryActivate();
            Keys(); yield return Wait(ability.AnimationSet.special.length + 0.3f);
            yield return StatePose(combat != null ? 6 : 1, "after repeated ability");
            Keys(); yield return Wait(0.2f);
            if (!mansion)
            {
                if (name == "YoungBoy") yield return PreviewClip(SurvivorCharacterSetup.Clip(name, "Crouching Idle"), "Crouching Idle source diagnostic", false);
                if (name == "police")
                {
                    yield return PreviewClip(SurvivorCharacterSetup.Clip(name, "Idle"), "Idle source diagnostic", false);
                    yield return PreviewClip(ability.AnimationSet.special, "Pistol Idle source diagnostic", false);
                }
                yield return PreviewClip(ability.AnimationSet.hit, "Hit");
                yield return PreviewClip(ability.AnimationSet.death, "Death");
            }
            UnityEngine.Object.DestroyImmediate(player); player = null;
        }
    }
    private static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) { Cleanup(); return; }
            if (Routines.Count == 0) { Finish(); return; }
            var routine = Routines.Peek();
            if (!routine.MoveNext()) { Routines.Pop(); return; }
            if (routine.Current is IEnumerator nested) Routines.Push(nested);
        }
        catch (Exception error) { Fail(error); }
    }
    private static void Fail(Exception error) { Check(false, "exception " + error); Debug.LogException(error); Finish(); }
    private static void Finish() { Debug.Log("SURVIVOR FINAL POSE CHECKS\n" + Report); Cleanup(); EditorApplication.isPlaying = false; }
    private static void Cleanup()
    {
        EditorApplication.update -= Tick; Routines.Clear();
        if (graph.IsValid()) graph.Destroy();
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        foreach (var item in new[] { preview, player, floor }) if (item != null) UnityEngine.Object.DestroyImmediate(item);
        preview = player = floor = null;
        if (monster != null) monster.position = monsterPosition;
        if (template != null && EditorApplication.isPlaying) template.SetActive(true);
        template = null;
    }
}
