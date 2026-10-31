using System;
using System.IO;
using System.Text;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Opt-in Play Mode checks using virtual input and the existing combat adapter.</summary>
[InitializeOnLoad]
public static class SurvivorAnimationChecks
{
    private const string Pending = "SurvivorAnimationChecks.Pending";
    private static readonly string[] Expected = { "Idle", "Walk", "Running", "Crouch Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run", "Crouch Walk", "Injured Idle" };
    private static readonly StringBuilder Report = new();
    private static Keyboard keyboard;
    private static Gamepad cameraPad;
    private static bool mansion;
    private static string character;
    private static float cameraYaw;
    private static Rigidbody body;
    private static LocalPlayerMovement motor;
    private static LocalCombat combat;
    private static Animator animator;
    private static Transform monster;
    private static Vector3 start, modelPosition, modelScale, monsterPosition;
    private static int stage;
    private static float started;
    private static bool sampled;
    private static SurvivorPoseSample pose;

    static SurvivorAnimationChecks()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending, false))
            {
                SessionState.SetBool(Pending, false);
                EditorApplication.delayCall += Begin;
            }
            if (state == PlayModeStateChange.ExitingPlayMode) Stop();
        };
        AssemblyReloadEvents.beforeAssemblyReload += Stop;
    }

    [MenuItem("Tools/Survivor Animation/Run Duelist Play Mode Checks")]
    public static void Run()
    {
        StartScene("Assets/Scenes/GameplayTestScene.unity", false);
    }

    [MenuItem("Tools/Survivor Animation/Run Mansion Animation and Camera Checks")]
    public static void RunMansion()
    {
        StartScene("Assets/Scenes/MansionScene.unity", true);
    }

    [MenuItem("Tools/Survivor Animation/Run YoungBoy Play Mode Checks")]
    public static void RunYoungBoy() => StartScene("Assets/Scenes/GameplayTestScene.unity", false, "YoungBoy");

    [MenuItem("Tools/Survivor Animation/Run Police Play Mode Checks")]
    public static void RunPolice() => StartScene("Assets/Scenes/GameplayTestScene.unity", false, "police");

    [MenuItem("Tools/Survivor Animation/Preview YoungBoy in Mansion")]
    public static void PreviewYoungBoy() => StartScene("Assets/Scenes/MansionScene.unity", true, "YoungBoy");

    [MenuItem("Tools/Survivor Animation/Preview Police in Mansion")]
    public static void PreviewPolice() => StartScene("Assets/Scenes/MansionScene.unity", true, "police");

    private static void StartScene(string path, bool isMansion, string selectedCharacter = "Duelista")
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before starting checks.");
        if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save your scene edits first.");
        EditorSceneManager.OpenScene(path);
        SessionState.SetBool(Pending + ".Mansion", isMansion);
        SessionState.SetString(Pending + ".Character", selectedCharacter);
        SessionState.SetBool(Pending, true);
        EditorApplication.isPlaying = true;
    }

    private static void Begin()
    {
        motor = UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>();
        character = SessionState.GetString(Pending + ".Character", "Duelista");
        if (character != "Duelista") SurvivorCharacterSetup.ApplyVisual(motor.gameObject, character);
        var follow = Camera.main.GetComponent<FollowCamera>();
        if (follow != null) { follow.enabled = false; follow.enabled = true; }
        body = motor.GetComponent<Rigidbody>();
        combat = motor.GetComponent<LocalCombat>();
        animator = motor.GetComponentInChildren<Animator>();
        mansion = SessionState.GetBool(Pending + ".Mansion", false);
        if (animator == null || (!mansion && combat == null)) { Debug.LogError("Animation checks require the integrated scene."); return; }
        if (combat != null)
        {
            monster = (Transform)new SerializedObject(combat).FindProperty("monster").objectReferenceValue;
            monsterPosition = monster.position;
        }
        start = body.position; modelPosition = animator.transform.localPosition; modelScale = animator.transform.localScale;
        keyboard = InputSystem.AddDevice<Keyboard>("SurvivorAnimationValidation");
        cameraPad = InputSystem.AddDevice<Gamepad>("SurvivorCameraValidation");
        Report.Clear(); Report.AppendLine("Automated Unity Play Mode checks. Virtual keyboard; not manual keyboard/mouse gameplay.");
        Report.AppendLine("Scene: " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().path);
        Report.AppendLine("Character: " + character);
        ValidateCharacter();
        var capsule = body.GetComponent<CapsuleCollider>();
        var direction = Vector3.ProjectOnPlane(Camera.main.transform.forward, Vector3.up).normalized;
        var center = body.transform.TransformPoint(capsule.center);
        foreach (var hit in Physics.CapsuleCastAll(center + Vector3.up * (capsule.height / 2 - capsule.radius), center - Vector3.up * (capsule.height / 2 - capsule.radius), capsule.radius, direction, 5f))
            if (!hit.collider.transform.IsChildOf(body.transform)) Report.AppendLine($"Route obstacle: {hit.collider.name}, distance={hit.distance:F3}");
        stage = 0; BeginStage();
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
        EditorApplication.update += Tick;
    }

    private static void BeginStage()
    {
        body.position = start; body.linearVelocity = Vector3.zero;
        started = Time.time; sampled = false;
        pose = null;
        if (stage == 5 && !mansion)
        {
            monster.position = body.position + Vector3.forward;
            combat.TryAttack();
            Report.AppendLine($"{(combat.State.Wounded && combat.State.HitsToday == 1 ? "PASS" : "FAIL")} injury from existing TryAttack: hits={combat.State.HitsToday}, wounded={combat.State.Wounded}");
            monster.position = monsterPosition;
        }
        if (stage == 9) { combat.enabled = false; motor.MovementLocked = true; }
        cameraYaw = Camera.main.transform.eulerAngles.y;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || keyboard == null || animator == null) { Stop(); return; }
        try
        {
            bool move = stage == 1 || stage == 2 || stage == 4 || stage == 6 || stage == 7 || stage == 8 || stage == 9;
            bool run = stage == 2 || stage == 7 || stage == 8 || stage == 9;
            bool crouch = stage == 3 || stage == 4 || stage == 8;
            var keys = new System.Collections.Generic.List<Key>();
            if (move) keys.Add(Key.W);
            if (run) keys.Add(Key.LeftShift);
            if (crouch) keys.Add(Key.C);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys.ToArray()));
            InputSystem.QueueStateEvent(cameraPad, new GamepadState { rightStick = mansion && stage == 5 ? new Vector2(0.6f, 0) : Vector2.zero });
            float elapsed = Time.time - started;
            if (elapsed > 0.15f && !sampled)
            {
                pose ??= new SurvivorPoseSample(animator);
                pose.Capture();
            }
            if (elapsed > 0.4f && !sampled)
            {
                sampled = true;
                var state = animator.GetCurrentAnimatorStateInfo(0);
                string expected = mansion && stage == 5 ? "Idle" : Expected[stage];
                bool rightState = state.IsName(expected);
                bool rootStable = !animator.applyRootMotion && Vector3.Distance(modelPosition, animator.transform.localPosition) < 0.005f
                    && Vector3.Distance(modelScale, animator.transform.localScale) < 0.001f;
                bool inputWorks = !move || stage == 9 || Vector3.Distance(start, body.position) > 0.2f;
                bool runningCorrect = animator.GetBool("IsRunning") == (stage == 2 || stage == 7);
                bool cameraOk = !mansion || stage != 5 || Mathf.Abs(Mathf.DeltaAngle(cameraYaw, Camera.main.transform.eulerAngles.y)) > 1f;
                var clips = animator.GetCurrentAnimatorClipInfo(0);
                string[] names = character == "YoungBoy"
                    ? new[] { "Idle", "Walking", "Running", "Crouching Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run" }
                    : new[] { "Idle", character == "Duelista" ? "walkNew" : "Walk", "Running", "Crouch Idle", "CrouchWalk", "Injured Idle", "Injured Walk", "Injured Run" };
                var states = new[] { "Idle", "Walk", "Running", "Crouch Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run" };
                var expectedClip = SurvivorCharacterSetup.Clip(character, names[Array.IndexOf(states, expected)]);
                bool clipCorrect = clips.Length == 1 && clips[0].clip == expectedClip;
                bool injuredCorrect = animator.GetBool("IsInjured") == (!mansion && stage >= 5);
                bool crouchCorrect = animator.GetBool("IsCrouched") == crouch;
                bool bonesFinite = animator.isHuman && new[] { HumanBodyBones.Hips, HumanBodyBones.Head, HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot }
                    .All(b => { var t = animator.GetBoneTransform(b); return t != null && float.IsFinite(t.position.sqrMagnitude); });
                bool poseMoves = pose != null && pose.Moving;
                bool resting = expected == "Idle" || expected == "Crouch Idle" || expected == "Injured Idle";
                var set = AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character));
                float referenceError = !poseMoves && resting ? SurvivorPoseSample.ReferenceError(animator, set.model, expectedClip, state.normalizedTime) : -1;
                bool poseValid = poseMoves || (resting && referenceError >= 0 && referenceError < 1f);
                bool ok = rightState && rootStable && inputWorks && runningCorrect && cameraOk && clipCorrect && injuredCorrect && crouchCorrect && bonesFinite && poseValid;
                Report.AppendLine($"{(ok ? "PASS" : "FAIL")} {stage}: expected={expected}, stateMatch={rightState}, clip={clipCorrect}, rootStable={rootStable}, movement={inputWorks}, running={animator.GetBool("IsRunning")}, speed={animator.GetFloat("Speed"):F3}, displacement={Vector3.Distance(start, body.position):F3}, crouch={animator.GetBool("IsCrouched")}, injured={animator.GetBool("IsInjured")}, camera={cameraOk}, bonesFinite={bonesFinite}, finalPose={poseValid}, jointTravel={pose?.AngularTravel:F3}, restingReferenceError={referenceError:F3}");
            }
            if (elapsed < 1.05f) return;
            if (++stage < (mansion ? 6 : Expected.Length)) { BeginStage(); return; }
            Directory.CreateDirectory("Logs");
            File.WriteAllText("Logs/" + character + (mansion ? "Mansion" : "") + "AnimationChecks.txt", Report.ToString());
            Debug.Log("SURVIVOR ANIMATION CHECKS\n" + Report);
            Stop();
        }
        catch (Exception error) { Debug.LogException(error); Stop(); }
    }

    private static void ValidateCharacter()
    {
        var set = UnityEditor.AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character));
        bool configured = set != null && animator.runtimeAnimatorController == set.locomotion
            && animator.avatar == set.model.GetComponent<Animator>().avatar && animator.avatar.isHuman && animator.avatar.isValid
            && !animator.applyRootMotion && animator.GetComponentsInChildren<SkinnedMeshRenderer>().Length > 0;
        bool reserved = set != null && set.hit != null && set.death != null && set.special != null
            && (character != "police" || set.specialRun != null);
        if (reserved)
            reserved = new[] { set.hit, set.death, set.special, set.specialRun }.Where(c => c != null)
                .All(c => c.isHumanMotion && c.length > 0 && UnityEditor.AssetDatabase.GetAssetPath(c).StartsWith(SurvivorCharacterSetup.Root + character + "/"));
        Report.AppendLine($"{(configured ? "PASS" : "FAIL")} model, own Avatar, own override, ApplyRootMotion=false");
        Report.AppendLine($"{(reserved ? "PASS" : "FAIL")} Hit/Death/special references reserved; no ability activated");
    }

    private static void Stop()
    {
        EditorApplication.update -= Tick;
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (cameraPad != null) { InputSystem.RemoveDevice(cameraPad); cameraPad = null; }
        if (body != null && EditorApplication.isPlaying)
        {
            motor.MovementLocked = false;
            if (combat != null) combat.enabled = true;
            body.position = start; body.linearVelocity = Vector3.zero;
            if (monster != null) monster.position = monsterPosition;
        }
    }
}
