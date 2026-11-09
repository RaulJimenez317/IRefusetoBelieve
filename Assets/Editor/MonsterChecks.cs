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
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Opt-in actual Play Mode checks. Isolated runtime fixtures, never saves scene modifications.</summary>
[InitializeOnLoad]
public static class MonsterChecks
{
    private const string Pending = "MonsterChecks.Pending";
    private static readonly Stack<IEnumerator> routines = new();
    private static readonly StringBuilder report = new();
    private static Keyboard keyboard;
    private static Mouse mouse;
    private static GameObject monster, survivor, ground;
    private static Rigidbody body, targetBody;
    private static LocalCombat combat;
    private static MonsterMotor motor;
    private static MonsterAbilities abilities;
    private static Animator animator;
    private static double traceAt;
    private static readonly Vector3 start = new(0, 1.06f, 1000);
    static MonsterChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            { SessionState.SetBool(Pending, false); EditorApplication.delayCall += Begin; }
            if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
    }
    [MenuItem("Tools/Monster/3 Run Monster Play Mode Checks")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Exit Play Mode and preserve unsaved scene edits first.");
        EditorSceneManager.OpenScene(MonsterSetup.Scene);
        SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
    }
    [MenuItem("Tools/Monster/Diagnostics/Run Input and Melee Checks")]
    public static void Focused() { SessionState.SetBool(Pending + ".Focused", true); Run(); }
    private static void Begin()
    {
        report.Clear(); traceAt = -100; report.AppendLine("Unity Play Mode automatic checks; isolated physical floor, virtual input; not a manual/whole mansion traversal.");
        monster = UnityEngine.Object.FindAnyObjectByType<MonsterMotor>().gameObject;
        motor = monster.GetComponent<MonsterMotor>(); abilities = monster.GetComponent<MonsterAbilities>();
        body = monster.GetComponent<Rigidbody>(); animator = monster.GetComponentInChildren<Animator>();
        combat = motor.Combat; survivor = combat.gameObject; targetBody = survivor.GetComponent<Rigidbody>();
        ground = GameObject.CreatePrimitive(PrimitiveType.Cube); ground.name = "Runtime monster checks floor";
        ground.transform.SetPositionAndRotation(new Vector3(0, -0.1f, 1000), Quaternion.identity); ground.transform.localScale = new Vector3(70, 0.2f, 70);
        keyboard = InputSystem.AddDevice<Keyboard>("MonsterCheckKeyboard"); mouse = InputSystem.AddDevice<Mouse>("MonsterCheckMouse");
        // Editor menu/focus clicks are not gameplay input. Start this opt-in synthetic fixture neutral.
        InputSystem.QueueStateEvent(mouse, new MouseState());
        IsolateInput(monster.GetComponent<MonsterInput>(), "map");
        IsolateInput(survivor.GetComponent<SurvivorInput>(), "controls");
        Keys();
        var camera = Camera.main; camera.GetComponent<FollowCamera>().enabled = false;
        camera.transform.SetPositionAndRotation(start + new Vector3(0, 1, -3.5f), Quaternion.identity);
        body.position = start; targetBody.position = start + Vector3.right * 12; Physics.SyncTransforms();
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        routines.Push(Suite()); EditorApplication.update += Tick;
    }
    private static void Check(bool ok, string name)
    { report.AppendLine((ok ? "PASS " : "FAIL ") + name); File.WriteAllText("Logs/MonsterChecks.txt", report.ToString()); }
    private static IEnumerator Wait(float seconds)
    { double end = Time.timeAsDouble + seconds; while (Time.timeAsDouble < end) yield return null; }
    private static void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
    private static void Held(bool value) => InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left, value));
    private static void IsolateInput(MonoBehaviour component, string field)
    {
        // Keep native Editor menu clicks outside this synthetic integration fixture.
        var map = (InputActionMap)component.GetType().GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(component);
        map.devices = new InputDevice[] { keyboard, mouse };
    }
    private static void ResetMonster(Vector3 position)
    { body.position = position; body.linearVelocity = Vector3.zero; monster.transform.Find("Monster visual").rotation = Quaternion.identity; Physics.SyncTransforms(); }
    private static IEnumerator Suite()
    {
        Check(animator.avatar.isValid && animator.avatar.isHuman && !animator.applyRootMotion, "Monster valid Humanoid Avatar and root motion disabled");
        Check(monster.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0), "Monster prefab no missing scripts");
        yield return Wait(0.25f);
        var sample = new SurvivorPoseSample(animator);
        for (int i = 0; i < 10; i++) { yield return Wait(0.03f); sample.Capture(); }
        Check(sample.Moving && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"), "Idle actual skinned skeleton playback travel=" + sample.AngularTravel + " state=" + animator.GetCurrentAnimatorStateInfo(0).shortNameHash + " idleHash=" + Animator.StringToHash("Idle"));
        Keys(Key.W); yield return Wait(0.3f); sample = new SurvivorPoseSample(animator); Vector3 before = body.position;
        for (int i = 0; i < 8; i++) { yield return Wait(0.03f); sample.Capture(); }
        Check(body.position.z > before.z + 0.3f && sample.Moving && animator.GetCurrentAnimatorStateInfo(0).IsName("Walk"), "W input physical walking and final skeletal animation travel=" + sample.AngularTravel + " delta=" + (body.position-before) + " state=" + animator.GetCurrentAnimatorStateInfo(0).shortNameHash + " input=" + monster.GetComponent<MonsterInput>().Move);
        Keys(Key.W, Key.LeftShift); yield return Wait(0.3f);
        sample = new SurvivorPoseSample(animator);
        for (int i = 0; i < 8; i++) { yield return Wait(0.03f); sample.Capture(); }
        Check(motor.Running && body.linearVelocity.z > 5 && sample.Moving && animator.GetCurrentAnimatorStateInfo(0).IsName("Run"), "Shift physical running and final skeletal animation");
        Keys(); yield return Wait(0.1f); ResetMonster(start);
        yield return Wait(0.1f);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Runtime monster collision wall";
        wall.transform.position = start + Vector3.forward * 2; wall.transform.localScale = new Vector3(5, 4, 0.2f); Physics.SyncTransforms();
        Keys(Key.W, Key.LeftShift); yield return Wait(0.8f); Keys(); yield return Wait(0.1f);
        Check(body.position.z < start.z + 1.5f && body.position.y > 0.9f, "Monster solid wall and floor collisions during running");
        UnityEngine.Object.DestroyImmediate(wall); ResetMonster(start); yield return Wait(0.1f);
        wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Runtime camera obstruction";
        wall.transform.position = start + Vector3.back * 1.7f; wall.transform.localScale = new Vector3(5, 4, 0.2f); Physics.SyncTransforms();
        var follow = Camera.main.GetComponent<FollowCamera>(); follow.enabled = true; yield return Wait(0.2f);
        Check(Vector3.Distance(Camera.main.transform.position, monster.transform.Find("Camera pivot").position) < 1.6f
            && !Physics.CheckSphere(Camera.main.transform.position, 0.15f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore), "Shared camera pulls inward without crossing obstruction");
        follow.enabled = false; UnityEngine.Object.DestroyImmediate(wall);
        var library=Resources.Load<CombatEquipmentLibrary>("CombatEquipment");
        Check(library!=null && library.machete!=null && library.pistol!=null && library.dagger!=null && library.portal!=null && library.trap!=null,"all five imported equipment references are assigned");
        Check(monster.GetComponent<CharacterEquipment>()!=null && monster.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.RightHand).Find("Machete(Clone)")!=null,"monster weapon binds to active rig");
        var attack=monster.GetComponent<MonsterAttack>();
        Check(attack.TryAttack(),"Empty swing starts movement timing test");Keys(Key.W);
        yield return Wait(.3f);
        Check(!attack.MovementBlocked && body.linearVelocity.z>.1f,"Monster can move in first half of swing");
        double lockDeadline=Time.timeAsDouble+2;
        while(!attack.MovementBlocked && Time.timeAsDouble<lockDeadline)yield return null;
        double lockedAt=Time.timeAsDouble;
        Check(animator.GetCurrentAnimatorStateInfo(0).normalizedTime>=.28f && animator.GetCurrentAnimatorStateInfo(0).normalizedTime<.35f,"movement stops before contact when arm starts forward swing");
        yield return Wait(.2f);
        Check(attack.MovementBlocked && new Vector2(body.linearVelocity.x,body.linearVelocity.z).magnitude<.01f,"Monster remains still during forward swing");
        CombatRevisionSetup.Capture(monster,"Monster-Contact");
        while(attack.MovementBlocked && Time.timeAsDouble<lockedAt+2)yield return null;
        yield return Wait(.08f);
        Check(Time.timeAsDouble-lockedAt>=1 && body.linearVelocity.z>.1f,"Monster movement resumes after preserved strike recovery");
        Keys();yield return Wait(.5f);ResetMonster(start);yield return Wait(.1f);
        targetBody.position = start + Vector3.forward * 1.2f; Physics.SyncTransforms();
        float contactPhase=-1;combat.HitReceived+=()=>contactPhase=animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
        Held(true); yield return Wait(0.07f); Held(false); yield return Wait(0.35f);
        Check(combat.State.HitsToday==0,"Melee windup does not apply an early hit");
        yield return Wait(.95f);
        Check(combat.State.HitsToday == 1 && combat.State.Wounded, "Left click timed melee applies first wound through existing combat requests=" + monster.GetComponent<MonsterAttack>().Requests + " hits=" + combat.State.HitsToday + " monster=" + body.position + " target=" + targetBody.position);
        Check(contactPhase>=.35f && contactPhase<.5f,"actual wound occurs during configured forward-swing contact phase t="+contactPhase);
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") && !monster.GetComponent<MonsterAttack>().TryAttack(), "Attack animation and repeated request recovery guard");
        if (SessionState.GetBool(Pending + ".Focused", false)) yield break;
        yield return Wait(1.3f);
        var ability = survivor.GetComponent<SurvivorAbilities>();
        Check(ability.TryActivate(), "Passive Duelista can request existing Parry for controlled defense test");
        combat.TryAttack(); var status = monster.GetComponent<LocalMonsterStatus>();
        Check(status.IsStunned && status.Remaining > 5.8f && combat.State.HitsToday == 1, "Parry defends and uses monster-specific six second stun");
        Check(!abilities.TryPortal(0) && !abilities.TryPlaceTrap(), "Stun also blocks portal and trap requests");
        Keys(Key.W, Key.LeftShift); yield return Wait(0.3f); float remaining = status.Remaining; status.Stun(20);
        Check(status.Remaining <= remaining + 0.02f && !monster.GetComponent<MonsterAttack>().TryAttack() && new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude < 0.01f, "Repeated stun ignored; movement and attack blocked");
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Hit"), "Real HitReaction state on stun onset");
        yield return Wait(1.0f); sample = new SurvivorPoseSample(animator);
        for (int i = 0; i < 8; i++) { yield return Wait(0.03f); sample.Capture(); }
        Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Stunned") && sample.Moving, "Actual Stunn clip playback after impact reaction");
        yield return Wait(status.Remaining + 0.1f);
        Check(!status.IsStunned && motor.CanAct && body.linearVelocity.z > 0.1f, "Automatic control recovery after six seconds");
        Keys(); yield return Wait(0.1f); ResetMonster(start);
        // Police keeps its own model/controller; the existing shooting implementation is exercised unchanged.
        SurvivorCharacterSetup.ApplyVisual(survivor, "police"); ability = survivor.GetComponent<SurvivorAbilities>();
        targetBody.position = start; ResetMonster(start + Vector3.forward * 4);
        Camera.main.transform.SetPositionAndRotation(start + new Vector3(0, 0.4f, -3), Quaternion.identity);
        yield return Wait(0.1f);
        Check(ability.TryActivate() && ability.Aiming && ability.TryFire() && status.IsStunned && status.Remaining > 5.8f && ability.State.UnlimitedAmmo, "Police aims then shoots and stuns monster for six seconds");
        yield return Wait(status.Remaining + 0.1f);
        Check(!status.IsStunned && motor.CanAct, "Police stun recovers automatically");
        // Revalidate all authored destinations against actual mansion collision, excluding actors at the destination.
        var destinationArray = new SerializedObject(abilities).FindProperty("destinations");
        var realDestinations = new List<MonsterDestination>();
        for (int i = 0; i < destinationArray.arraySize; i++)
        {
            var point = destinationArray.GetArrayElementAtIndex(i).objectReferenceValue as MonsterDestination;
            realDestinations.Add(point);
            Check(point != null && point.TryGetPosition(monster.GetComponent<CapsuleCollider>(), out _), "Authored arrival clearance/support " + (MonsterDestination.Zone)i);
        }
        MonsterSetup.Set(abilities, "portalCooldown", 0f); // Only temporary runtime test instance.
        Check(!abilities.TryPortal(-1) && !abilities.TryPortal(4), "Invalid zone selection rejected");
        var blockedPoint = realDestinations[0];
        if (blockedPoint != null)
        {
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Runtime blocked arrival";
            wall.transform.position = blockedPoint.transform.position + Vector3.up * 1.5f; wall.transform.localScale = new Vector3(3, 3, 3); Physics.SyncTransforms();
            Check(!abilities.TryPortal(0) && !abilities.IsBusy, "Occupied destination rejected without teleport or cooldown");
            UnityEngine.Object.DestroyImmediate(wall);
            Vector3 beforePortal = body.position;
            Check(abilities.TryPortal(0), "Valid destination starts controlled arrival revalidation test");
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "Runtime destination becomes blocked during cast";
            wall.transform.position = blockedPoint.transform.position + Vector3.up * 1.5f; wall.transform.localScale = new Vector3(3, 3, 3); Physics.SyncTransforms();
            yield return Wait(1.15f);
            Check(!abilities.IsBusy && Vector3.Distance(body.position, beforePortal) < 0.2f && abilities.PortalRemaining == 0,
                "Destination obstructed during channel cancels arrival without cooldown");
            UnityEngine.Object.DestroyImmediate(wall);
        }
        for (int zone = 0; zone < 4; zone++)
        {
            ResetMonster(start + Vector3.right * 8);
            Keys(new[] { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4 }[zone], Key.Q);
            yield return Wait(0.08f); Keys();
            Check(abilities.IsBusy && abilities.SelectedZone == zone && !monster.GetComponent<MonsterAttack>().TryAttack(), "Number key and Q portal request, selection and melee lock " + zone);
            yield return Wait(1.15f);
            var point = realDestinations[zone];
            Check(point != null && Vector3.Distance(body.position, point.transform.position + Vector3.up * 1.06f) < 0.2f, "Actual Rigidbody teleport to checked zone " + zone);
        }
        ResetMonster(start + Vector3.right * 8);
        MonsterSetup.Set(abilities, "portalCooldown", 22f);
        Check(abilities.TryPortal(0), "Portal configurable cooldown setup"); yield return Wait(1.15f);
        Check(abilities.PortalRemaining > 21.7f && !abilities.TryPortal(1), "22 second portal cooldown prevents reuse");
        ResetMonster(start + Vector3.right * 80);
        Check(!abilities.TryPlaceTrap(), "Trap placement rejected without supporting floor");
        ResetMonster(start); targetBody.position = start + Vector3.right * 12; Physics.SyncTransforms();
        Keys(Key.F); yield return Wait(0.08f); Keys();
        Check(abilities.IsBusy, "F input trap surface and placement request body=" + body.position + " transform=" + monster.transform.position); yield return Wait(1.65f);
        var placed=UnityEngine.Object.FindObjectsByType<BearTrap>().FirstOrDefault(t=>t.Active);
        Check(placed!=null && placed.transform.Find("BearTrapVisual(Clone)")!=null,"placed trap uses imported visual and existing physics trigger");
        if(placed!=null)CombatRevisionSetup.Capture(placed.gameObject,"Imported-Trap");
        Check(abilities.ActiveTraps == 1 && abilities.TrapRemaining > 17.7f && !abilities.TryPlaceTrap(), "Trap placed with eighteen second cooldown active=" + abilities.ActiveTraps + " remaining=" + abilities.TrapRemaining + " notice=" + abilities.Notice + " body=" + body.position + " transform=" + monster.transform.position);
        MonsterSetup.Set(abilities, "trapCooldown", 0f);
        // Reuse a separate temporary ability instance to test the cap without advancing the real clock eighteen seconds.
        yield return Wait(abilities.TrapRemaining + 0.05f);
        ResetMonster(start + Vector3.right * 3);
        Check(abilities.TryPlaceTrap(), "Second trap valid placement"); yield return Wait(1.65f);
        ResetMonster(start + Vector3.right * 6);
        Check(abilities.ActiveTraps == 2 && !abilities.TryPlaceTrap(), "Two active traps cap enforced");
        var escape = new TrapEscapeState();
        Check(!escape.Advance(true, 4.9f) && !escape.Advance(false, 0.01f) && escape.Progress == 0 && !escape.Advance(true, 4.99f) && escape.Advance(true, 0.02f), "Continuous five second release rule, reset on release");
        monster.GetComponent<MonsterInput>().enabled = false;
        survivor.GetComponent<SurvivorInput>().enabled = true;
        foreach (string character in new[] { "Duelista", "YoungBoy", "police" })
        {
            SurvivorCharacterSetup.ApplyVisual(survivor, character);
            follow.enabled = false; MonsterSetup.Set(follow, "target", survivor.transform);
            MonsterSetup.Set(follow, "posturePivot", new SerializedObject(survivor.GetComponent<LocalCrouch>()).FindProperty("cameraPivot").objectReferenceValue);
            follow.enabled = true;
            var survivorMotor = survivor.GetComponent<LocalPlayerMovement>(); ability = survivor.GetComponent<SurvivorAbilities>();
            targetBody.position = start + Vector3.left * 8; targetBody.linearVelocity = Vector3.zero;
            var trap = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Trap)).GetComponent<BearTrap>();
            trap.transform.position = targetBody.position - Vector3.up;
            yield return Wait(0.15f); // The actual trigger must fire; do not call TryCatch to mask a trigger failure.
            var restraint = survivor.GetComponent<SurvivorRestraint>();
            Check(restraint != null && restraint.IsTrapped, character + " real trigger catches survivor");
            Keys(Key.W, Key.LeftShift, Key.C, Key.Q); yield return Wait(0.3f);
            Check(survivorMotor.IsRestrained && targetBody.linearVelocity.sqrMagnitude < 0.02f && !survivorMotor.IsRunning
                && !survivor.GetComponent<LocalCrouch>().IsCrouched && !ability.TryActivate(), character + " trap blocks move/run/crouch/ability");
            float cameraYaw = Camera.main.transform.eulerAngles.y;
            InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(40, 0) }); yield return Wait(0.12f); Held(false);
            Check(Mathf.Abs(Mathf.DeltaAngle(cameraYaw, Camera.main.transform.eulerAngles.y)) > 0.1f, character + " mouse camera remains functional while trapped");
            Keys(); Held(true); yield return Wait(0.5f); Held(false); yield return Wait(0.1f);
            Check(restraint.Progress == 0 && restraint.IsTrapped, character + " partial left hold resets progress");
            Held(true); yield return Wait(5.1f); Held(false); yield return Wait(0.1f);
            Check(trap==null,character+" used trap GameObject disappears after release");
            Check(!restraint.IsTrapped && (trap==null || !trap.Active), character + " five seconds actual held input releases and consumes trap");
            Keys(Key.W); yield return Wait(0.3f);
            Check(targetBody.linearVelocity.z > 0.1f && !survivorMotor.IsRestrained && ability.Allowed, character + " movement and abilities recover after release");
            Keys(); if(trap!=null)UnityEngine.Object.DestroyImmediate(trap.gameObject); yield return Wait(0.1f);
        }
        // All six actual monster clips must animate real skinned bones, not only advance state time.
        foreach (string file in new[] { "Monster_Iddle", "Monster_Walk", "Monster_Run", "Monster_Attack", "Monster_HitReaction", "Monster_Stunn" })
        {
            var model = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Animations + "Monster_Iddle.fbx"));
            var target = model.GetComponent<Animator>(); target.runtimeAnimatorController = null; target.applyRootMotion = false; target.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var graph = PlayableGraph.Create("Monster clip validation");
            try
            {
                var clip = MonsterSetup.Clip(file); var playable = AnimationClipPlayable.Create(graph, clip);
                AnimationPlayableOutput.Create(graph, "Pose", target).SetSourcePlayable(playable); graph.Play();
                var pose = new SurvivorPoseSample(target);
                double end = Time.timeAsDouble + clip.length + 0.1f;
                while (Time.timeAsDouble < end) { pose.Capture(); yield return null; }
                Check(clip.isHumanMotion && playable.GetTime() >= clip.length && pose.Moving, file + " full clip playback and final skinned joint motion");
            }
            finally { graph.Destroy(); UnityEngine.Object.DestroyImmediate(model); }
        }
        Check(!animator.applyRootMotion, "Monster root motion remains disabled");
    }
    private static void Tick()
    {
        if (!EditorApplication.isPlaying) return;
        try
        {
            if (SessionState.GetBool(Pending + ".Focused", false) && Time.timeAsDouble > traceAt + 0.2)
            {
                traceAt = Time.timeAsDouble; var input = monster.GetComponent<MonsterInput>(); var attack = monster.GetComponent<MonsterAttack>();
                report.AppendLine($"TRACE time={traceAt:0.000} frame={Time.frameCount} active={input.Active} focus={Application.isFocused} lock={Cursor.lockState} move={input.Move} sprint={input.Sprint} attackPress={input.AttackPressed} requests={attack.Requests} presenting={attack.Presenting} velocity={body.linearVelocity} state={animator.GetCurrentAnimatorStateInfo(0).shortNameHash}");
            }
            if (routines.Count == 0) { Finish(); return; }
            var routine = routines.Peek();
            if (!routine.MoveNext()) routines.Pop(); else if (routine.Current is IEnumerator nested) routines.Push(nested);
        }
        catch (Exception ex) { Check(false, "Unexpected exception: " + ex); Finish(); }
    }
    private static void Finish() { File.WriteAllText("Logs/MonsterChecks.txt", report.ToString()); Debug.Log("Monster checks finished: Logs/MonsterChecks.txt\n" + report); SessionState.SetBool(Pending + ".Focused", false); Cleanup(); EditorApplication.isPlaying = false; }
    private static void Cleanup()
    {
        EditorApplication.update -= Tick; routines.Clear();
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        if (mouse != null && mouse.added) InputSystem.RemoveDevice(mouse);
        keyboard = null; mouse = null;
    }
}
