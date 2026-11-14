using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Opt-in local integration tests and playable character previews; temporary objects only.</summary>
[InitializeOnLoad]
public static class SurvivorAbilityChecks
{
    private const string Pending = "SurvivorAbilityChecks.Pending";
    private static readonly Stack<IEnumerator> Routines = new();
    private static readonly StringBuilder Report = new();
    private static Keyboard keyboard;
    private static Mouse mouse;
    private static GameObject player, wall, ground, decoy;
    private static Rigidbody body;
    private static LocalCombat combat;
    private static SurvivorAbilities ability;
    private static bool initialCooldownBlocked;
    private static Transform monster;
    private static Vector3 start;
    static SurvivorAbilityChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.SetBool(Pending, false);
                EditorApplication.delayCall += Begin;
            }
            if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
    }
    [MenuItem("Tools/Survivor Abilities/Run All Ability Checks")]
    public static void Run() => Start("Duelista", true);
    [MenuItem("Tools/Survivor Abilities/Play Duelista")]
    public static void Duelista() => Start("Duelista", false);
    [MenuItem("Tools/Survivor Abilities/Play YoungBoy")]
    public static void YoungBoy() => Start("YoungBoy", false);
    [MenuItem("Tools/Survivor Abilities/Play Police")]
    public static void Police() => Start("police", false);
    private static void Start(string character, bool checks)
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Exit Play Mode and save scene work first.");
        EditorSceneManager.OpenScene(SurvivorAbilitySetup.TestScene);
        SessionState.SetString(Pending + ".Character", character); SessionState.SetBool(Pending + ".Checks", checks);
        SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
    }
    private static void Begin()
    {
        player = UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>().gameObject;
        combat = player.GetComponent<LocalCombat>(); body = player.GetComponent<Rigidbody>();
        ability = player.GetComponent<SurvivorAbilities>();
        initialCooldownBlocked=ability.State.Remaining(Time.timeAsDouble)>9&&!ability.TryActivate();
        string character = SessionState.GetString(Pending + ".Character", "Duelista");
        Select(character);
        var follow = Camera.main.GetComponent<FollowCamera>(); follow.enabled = false; follow.enabled = true;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        if (!SessionState.GetBool(Pending + ".Checks", false)) return;
        Report.Clear(); Report.AppendLine("Automated local Unity Play Mode tests; virtual input and isolated runtime fixtures, not manual gameplay.");
        keyboard = InputSystem.AddDevice<Keyboard>("AbilityValidationKeyboard");
        mouse = InputSystem.AddDevice<Mouse>("AbilityValidationMouse");
        monster = (Transform)new SerializedObject(combat).FindProperty("monster").objectReferenceValue;
        ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name = "Runtime ability test floor";
        ground.transform.position = new Vector3(0, -0.1f, 100); ground.transform.localScale = new Vector3(60, 0.2f, 60);
        start = new Vector3(0, 1.05f, 100); body.position = start; body.linearVelocity = Vector3.zero;
        monster.position = start + Vector3.forward;
        Routines.Push(Suite()); EditorApplication.update += Tick;
    }
    private static void Select(string character)
    {
        if (character != "Duelista") SurvivorCharacterSetup.ApplyVisual(player, character);
        else ability.Configure(SurvivorAbilityState.Kind.Parry, AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character)));
    }
    private static void Check(bool ok, string name) => Report.AppendLine((ok ? "PASS " : "FAIL ") + name);
    private static IEnumerator Wait(float seconds)
    { double end = Time.timeAsDouble + seconds; while (Time.timeAsDouble < end) yield return null; }
    private static IEnumerator PressQ(params Key[] directions)
    {
        var keys = new List<Key>(directions); keys.Add(Key.Q);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
        yield return Wait(0.06f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(directions));
        yield return null;
    }
    private static void ResetAbility() => ability.Configure(ability.State.Ability, ability.AnimationSet);
    private static void ResetPosition() { body.position = start; body.linearVelocity = Vector3.zero; Physics.SyncTransforms(); }
    private static IEnumerator Suite()
    {
        // Explicit-clock rules: boundaries without waiting for full production cooldowns.
        var parry = new SurvivorAbilityState(SurvivorAbilityState.Kind.Parry, 22, 0.25, 0);
        Check(parry.TryActivate(10, true) && !parry.TryActivate(10.1, true), "parry activation and cooldown");
        Check(!parry.TryParry(10.1, false) && parry.TryParry(10.2, true) && !parry.TryParry(10.21, true), "blockable attacks only; one parry per use");
        Check(!parry.TryActivate(31.99, true) && parry.TryActivate(32, true) && !parry.TryParry(32.25, true), "22s cooldown boundary and failed parry expiry");
        var pistol = new SurvivorAbilityState(SurvivorAbilityState.Kind.Pistol, 12, 0.5, 3);
        Check(pistol.TryActivate(1, true) && !pistol.TryActivate(2, true) && pistol.Ammo == 2 && pistol.TryActivate(13, true) && pistol.TryActivate(25, true) && !pistol.TryActivate(37, true), "optional finite state mode remains supported (production uses unlimited/90s)");
        var infinite = new SurvivorAbilityState(SurvivorAbilityState.Kind.Pistol,90,.5,0,true);
        Check(infinite.TryActivate(0,true) && !infinite.TryActivate(89.99,true) && infinite.TryActivate(90,true) && infinite.TryActivate(180,true),"production pistol: unlimited shots and 90s cooldown boundary");
        var dodge = new SurvivorAbilityState(SurvivorAbilityState.Kind.Dodge, 24, 0.4, 0);
        Check(!dodge.TryActivate(1, false) && dodge.TryActivate(1, true) && !dodge.Active(1.4) && !dodge.TryActivate(24.99, true) && dodge.TryActivate(25, true), "dodge 0.4s duration, 24s cooldown, blocked state");
        var fullParry=new SurvivorAbilityState(SurvivorAbilityState.Kind.Parry,22,.25,0);
        fullParry.TryActivate(10,true,1.4);
        Check(fullParry.Defending(10.01)&&fullParry.TryParry(11.3,true)&&fullParry.Defending(11.39)&&!fullParry.TryParry(11.39,true)&&!fullParry.Defending(11.4),"Parry protects full clip, including after one success; never repeats stun; exact expiry");
        var fullDodge=new SurvivorAbilityState(SurvivorAbilityState.Kind.Dodge,24,.4,0);
        fullDodge.TryActivate(10,true,1.7);
        Check(!fullDodge.Active(10.4)&&fullDodge.Defending(11.69)&&!fullDodge.Defending(11.7),"Dodge defense outlasts impulse without extending physical motion");
        fullDodge.CancelActive();Check(!fullDodge.Defending(10.1)&&!fullDodge.Active(10.1),"Interruption cancels defense and motion together");
        var dayPistol=new SurvivorAbilityState(SurvivorAbilityState.Kind.Pistol,90,.5,3);dayPistol.TryActivate(1,true);dayPistol.BeginDayCooldown(12,10);
        Check(dayPistol.Ammo==2&&dayPistol.Uses==1&&!dayPistol.TryActivate(21.999,true)&&dayPistol.TryActivate(22,true)&&dayPistol.Remaining(22)==90,"day wait replaces old cooldown at exact ten-second boundary without restoring ammo or changing normal cooldown");
        yield return Wait(0.15f);
        Check(initialCooldownBlocked||(ability.State.Remaining(Time.timeAsDouble)>9&&!ability.TryActivate()),"first playable day blocks ability before explicit test-profile reset");
        while(ability.State.Remaining(Time.timeAsDouble)>0)yield return null;
        yield return PressQ();
        Check(ability.State.Uses == 1, "Q activates Duelista through existing input/interactor");
        Check(player.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Parry"), "existing Parry clip on ability layer");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W,Key.LeftShift));yield return Wait(.08f);
        Check(ability.MovementBlocked && new Vector2(body.linearVelocity.x,body.linearVelocity.z).magnitude<.01f,"Parry locks movement without cancelling the defense");
        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
        int hits = combat.State.HitsToday;
        ResetAbility();Check(ability.TryActivate(),"controlled Parry window opened immediately before combat contact");
        combat.TryAttack();
        Check(combat.State.HitsToday == hits && combat.MonsterStatus.IsStunned && ability.State.ParrySucceeded, "parry blocks actual melee and stuns monster");
        combat.TryAttack(); Check(combat.State.HitsToday == hits, "stunned monster cannot attack");
        yield return Wait(1.1f); Check(!combat.MonsterStatus.IsStunned, "monster recovers from stun");
        Check(ability.MovementBlocked,"Parry remains stationary after defense window until full visual ends");
        yield return Wait(.3f);Check(!ability.MovementBlocked,"Parry movement lock releases after clip");
        ResetAbility(); yield return PressQ(); yield return Wait((float)ability.AnimationSet.special.length*.72f); combat.TryAttack();
        Check(combat.State.HitsToday==hits&&ability.State.ParrySucceeded,"Late actual Parry contact blocks beyond old 0.25s window");
        yield return Wait(1.1f);
        ResetAbility(); yield return PressQ(); yield return Wait(ability.AnimationSet.special.length+.12f); combat.TryAttack();
        Check(combat.State.Wounded && combat.State.HitsToday == hits + 1 && !ability.State.ParrySucceeded, "failed parry has no extended protection; wound applied");
        Select("YoungBoy"); ResetPosition(); monster.position = start + Vector3.right * 8;
        var camera = Camera.main; camera.GetComponent<FollowCamera>().enabled = false;
        camera.transform.SetPositionAndRotation(start + new Vector3(0, 1, -3), Quaternion.identity);
        yield return Wait(0.1f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W)); yield return Wait(0.05f);
        wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Runtime dodge wall";
        wall.transform.position = start + Vector3.forward * 1.7f; wall.transform.localScale = new Vector3(5, 4, 0.15f); Physics.SyncTransforms();
        ResetPosition(); yield return PressQ(Key.W,Key.LeftShift); yield return Wait(0.15f);
        Check(Vector3.Dot(ability.DodgeDirection, Vector3.forward) > 0.95f, "dodge follows movement input");
        Check(player.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Dodge"), "Dodge clip on ability layer");
        yield return Wait(0.23f); InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Wait(0.06f);
        Check(body.position.z > start.z + 0.1f && body.position.z < wall.transform.position.z - 0.45f, "physical dodge stops before solid wall");
        UnityEngine.Object.DestroyImmediate(wall); wall = null;
        yield return Wait(.3f);
        CombatRevisionSetup.Capture(player,"YoungBoy-Dodge");
        Check(ability.Presenting && player.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Dodge"),"sprint does not truncate Dodge after physical impulse");
        Check(!ability.State.Active(Time.timeAsDouble)&&ability.TryDefend(true),"Dodge still rejects melee after physical impulse while clip plays");
        yield return Wait(1f);
        Check(!ability.Presenting && player.GetComponentInChildren<Animator>().GetLayerWeight(1)<.01f,"Dodge returns to locomotion after full clip");
        Check(!ability.TryDefend(true),"Dodge cannot defend after the clip ends");
        ResetPosition(); ResetAbility(); yield return PressQ(Key.A);
        Check(Vector3.Dot(ability.DodgeDirection, Vector3.left) > 0.95f, "dodge direction left");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return Wait(0.45f);
        var visual = player.GetComponentInChildren<Animator>().transform.parent; visual.rotation = Quaternion.LookRotation(Vector3.right);
        ResetAbility(); yield return PressQ(); Check(Vector3.Dot(ability.DodgeDirection, Vector3.right) > 0.95f, "stationary dodge uses visual facing");
        yield return Wait(0.45f);
        Select("police"); ResetPosition(); monster.position = start + Vector3.forward * 6; Physics.SyncTransforms();
        camera.transform.position = start + new Vector3(0, 1, -3); camera.transform.LookAt(monster.position);
        yield return Wait(0.1f); yield return PressQ();
        Check(ability.Aiming && ability.State.Uses==0 && !combat.MonsterStatus.IsStunned,"Police Q draws without shooting or spending cooldown");
        Check(ability.TryActivate() && !ability.Aiming && ability.State.Uses==0,"Police Q cancels aim without cooldown");
        ability.TryActivate();
        float normalFov=camera.fieldOfView;
        camera.GetComponent<FollowCamera>().enabled=true;yield return Wait(.3f);
        Check(camera.fieldOfView<60 && Vector3.Distance(camera.transform.position,player.transform.position)<3.1f,"Police shoulder view narrows field and camera distance");
        var equipment=player.GetComponent<CharacterEquipment>();
        Check(equipment!=null && equipment.Muzzle!=null && equipment.Muzzle.IsChildOf(player.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand)),"Police pistol and muzzle bind to current right hand");
        CombatRevisionSetup.Capture(player,"Police-Aiming");
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime shoulder camera obstruction";
        wall.transform.position=start+Vector3.back*1.3f;wall.transform.localScale=new Vector3(5,4,.1f);Physics.SyncTransforms();yield return Wait(.15f);
        Check(camera.transform.position.z>wall.transform.position.z+.1f && !Physics.CheckSphere(camera.transform.position,.15f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"shoulder camera stays in front of wall without crossing it");
        UnityEngine.Object.DestroyImmediate(wall);wall=null;
        camera.GetComponent<FollowCamera>().enabled=false;
        Check(Mathf.Abs(camera.fieldOfView-normalFov)<.01f,"shoulder camera restores original FOV when disabled");
        camera.transform.position=start+new Vector3(0,1,-3);camera.transform.LookAt(monster.position);
        int interactions=0;player.GetComponent<SurvivorInteractor>().InteractionRequested+=()=>interactions++;
        InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));yield return Wait(.06f);
        InputSystem.QueueStateEvent(mouse,new MouseState());yield return Wait(.03f);
        Check(interactions==0,"aimed left click is reserved for shot, not world interactions");
        Check(ability.State.UnlimitedAmmo && ability.State.Uses==1 && combat.MonsterStatus.IsStunned,"Police aimed shot hits actual monster with unlimited ammo");
        Check(!ability.TryFire() && ability.State.Remaining(Time.timeAsDouble)>89,"Police 90s cooldown prevents repeated fire");
        yield return Wait(0.13f); Check(player.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Pistol Idle"), "existing Pistol Idle pose, no invented firing clip");
        yield return Wait(1.3f); Check(!combat.MonsterStatus.IsStunned, "Police stun expires");
        wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Runtime shot occluder";
        wall.transform.position = start + Vector3.forward * 3; wall.transform.localScale = new Vector3(4, 4, 0.2f); Physics.SyncTransforms();
        ResetAbility(); ability.TryActivate();ability.TryFire(); Check(!combat.MonsterStatus.IsStunned && ability.State.Uses==1 && ability.State.Remaining(Time.timeAsDouble)>89, "wall blocks shot; miss still starts cooldown");
        UnityEngine.Object.DestroyImmediate(wall); wall = null;
        decoy = GameObject.CreatePrimitive(PrimitiveType.Capsule); decoy.name = "Runtime non-target monster";
        decoy.transform.position = start + Vector3.right * 5; var other = decoy.AddComponent<LocalMonsterStatus>();
        camera.transform.LookAt(decoy.transform.position); Physics.SyncTransforms(); ResetAbility(); ability.TryActivate();ability.TryFire();
        Check(!other.IsStunned && !combat.MonsterStatus.IsStunned, "other objects/monster identities cannot be stunned by this target shot");
        UnityEngine.Object.DestroyImmediate(decoy); decoy = null;
        camera.transform.LookAt(start + Vector3.left * 8); ResetAbility(); ability.TryActivate();ability.TryFire();
        Check(!combat.MonsterStatus.IsStunned && ability.Notice == "Disparo fallido", "miss does not stun monster");
        yield return Wait(0.6f); ResetAbility(); yield return PressQ(Key.W, Key.LeftShift); yield return Wait(0.13f);
        Check(player.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Pistol Run"), "existing Pistol Run while moving; Rigidbody remains the motor");
        var runAnimator=player.GetComponentInChildren<Animator>();double runEnd=Time.timeAsDouble+ability.AnimationSet.specialRun.length*2.3;
        var runPose=new SurvivorPoseSample(runAnimator);
        while(Time.timeAsDouble<runEnd){runPose.Capture();yield return null;}
        Check(ability.AnimationSet.specialRun.isLooping && runAnimator.GetCurrentAnimatorStateInfo(1).IsName("Pistol Run") && runAnimator.GetCurrentAnimatorStateInfo(1).normalizedTime>2 && runPose.Moving,"Pistol Run repeats beyond two full cycles while aiming");
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        yield return Wait(ability.AnimationSet.special.length*2.2f);
        Check(ability.AnimationSet.special.isLooping && runAnimator.GetCurrentAnimatorStateInfo(1).IsName("Pistol Idle") && runAnimator.GetCurrentAnimatorStateInfo(1).normalizedTime>2,"Pistol Idle remains available over multiple aim cycles");
        yield return Wait(0.6f); ResetAbility(); int uses = ability.State.Uses;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.E));
        InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left)); yield return Wait(0.08f);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState()); InputSystem.QueueStateEvent(mouse, new MouseState());
        Check(ability.State.Uses == uses, "E and left click do not activate abilities/attacks");
        var motor = player.GetComponent<LocalPlayerMovement>(); motor.MovementLocked = true;
        Check(!ability.TryActivate(), "movement lock blocks ability"); motor.MovementLocked = false;
        ability.TryActivate(); // Spend a round before the day-boundary persistence check.
        Check(combat.State.Wounded,"ability uses do not heal prior wounds within the same day");
        monster.position = body.position + Vector3.forward; Physics.SyncTransforms(); combat.TryAttack();
        Check(combat.State.Transitioning && !ability.TryActivate(), "capture transition blocks ability");
        int ammoBeforeDay = ability.State.Ammo;
        while(combat.State.Transitioning)yield return null;
        Check(!combat.State.Transitioning && ability.State.Ammo == ammoBeforeDay && ability.State.Remaining(Time.timeAsDouble)>9.5 && !ability.TryActivate(), "new day preserves ammunition and resets ability wait to ten seconds, including Police aim");
        var match = new LocalCombatState(); for (int day = 0; day < 3; day++) { match.TryAttack(day * 10, true); match.TryAttack(day * 10 + 2, true); match.Advance(day * 10 + 7); }
        Check(!match.CanAct && !new SurvivorAbilityState(SurvivorAbilityState.Kind.Pistol, 12, 0.5, 3).TryActivate(40, match.CanAct), "finished match blocks ability");
        Check(combat.State.Day==2 && !combat.State.Wounded && combat.State.HitsToday==0, "Day 2 restores approved mobility without changing ability persistence");
    }
    private static void Tick()
    {
        try
        {
            if (!EditorApplication.isPlaying) { Cleanup(); return; }
            if (Routines.Count == 0) { Finish(); return; }
            var current = Routines.Peek();
            if (!current.MoveNext()) { Routines.Pop(); return; }
            if (current.Current is IEnumerator nested) Routines.Push(nested);
        }
        catch (Exception error) { Report.AppendLine("FAIL exception: " + error); Debug.LogException(error); Finish(); }
    }
    private static void Finish()
    { Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/SurvivorAbilityChecks.txt", Report.ToString()); Debug.Log("SURVIVOR ABILITY CHECKS\n" + Report); Cleanup(); EditorApplication.isPlaying = false; }
    private static void Cleanup()
    {
        EditorApplication.update -= Tick; Routines.Clear();
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (mouse != null) { InputSystem.RemoveDevice(mouse); mouse = null; }
        foreach (var item in new[] { wall, ground, decoy }) if (item != null) UnityEngine.Object.DestroyImmediate(item);
        wall = ground = decoy = null;
    }
}
