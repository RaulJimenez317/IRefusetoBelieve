using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Opt-in Play Mode integration checks. No scene or project settings are saved.
public static class MansionPlayModeChecks
{
    private struct Route
    {
        public string name;
        public Vector3 start, direction;
        public bool wall;
    }
    private static readonly List<Route> Routes = new();
    private static readonly StringBuilder Results = new();
    private static Keyboard keyboard;
    private static Rigidbody body;
    private static Transform camera;
    private static int index, passed, failed;
    private static float started, maxSpeed;
    private static Vector3 originalPosition;
    private static Quaternion originalRotation;
    private static Gamepad orbitPad;
    private static int orbitStage, penetrations;
    private static float orbitStarted, orbitDegrees, previousYaw;
    private static readonly StringBuilder OrbitResults = new();

    [MenuItem("Tools/I Refuse to Believe/Run Mansion Camera Checks")]
    public static void StartCameraChecks()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != MansionSceneBuilder.ScenePath || keyboard != null || orbitPad != null)
            throw new InvalidOperationException("Enter MansionScene Play Mode with no other checks running.");
        body = GameObject.Find("Mansion Explorer").GetComponent<Rigidbody>(); camera = Camera.main.transform;
        originalPosition = body.position; originalRotation = body.rotation;
        orbitPad = InputSystem.AddDevice<Gamepad>("MansionOrbitValidation");
        orbitStage = 0; OrbitResults.Clear();
        OrbitResults.AppendLine("Play Mode: giro mediante stick virtual y FollowCamera real. Se comprueba una esfera de 0.09 m en la cámara contra los colliders, excluyendo al jugador. No es una prueba manual ni cubre todas las posiciones del mapa.");
        BeginOrbit();
        EditorApplication.update += OrbitTick;
        EditorApplication.playModeStateChanged += OrbitModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += StopOrbit;
    }

    private static void BeginOrbit()
    {
        bool frontWing = GameObject.Find("Completed structure - stair wings and lateral rooms") != null;
        body.position = orbitStage == 0 ? new Vector3(0, 1, 0) : new Vector3(frontWing ? 16 : -16, 1, -20.3f);
        body.linearVelocity = Vector3.zero;
        orbitStarted = Time.time; orbitDegrees = 0; penetrations = 0; previousYaw = camera.eulerAngles.y;
    }

    private static void OrbitTick()
    {
        if (!EditorApplication.isPlaying || body == null) { StopOrbit(); return; }
        float elapsed = Time.time - orbitStarted;
        if (elapsed < 0.3f) return;
        InputSystem.QueueStateEvent(orbitPad, new GamepadState { rightStick = new Vector2(0.85f, Mathf.Sin(elapsed * 2) * 0.3f) });
        orbitDegrees += Mathf.Abs(Mathf.DeltaAngle(previousYaw, camera.eulerAngles.y));
        previousYaw = camera.eulerAngles.y;
        foreach (var collider in Physics.OverlapSphere(camera.position, 0.09f, ~0, QueryTriggerInteraction.Ignore))
            if (!collider.transform.IsChildOf(body.transform)) penetrations++;
        if (elapsed < 5.5f) return;
        bool ok = orbitDegrees > 300 && penetrations == 0;
        OrbitResults.AppendLine($"{(ok ? "PASS" : "FAIL")} {(orbitStage == 0 ? "central room" : "near south wall")}: rotation={orbitDegrees:F1} degrees, camera overlaps={penetrations}.");
        orbitStage++;
        if (orbitStage < 2) { BeginOrbit(); return; }
        string result = OrbitResults.ToString();
        StopOrbit();
        File.WriteAllText(MansionSceneBuilder.Output + "/CameraChecks.txt", result);
        AssetDatabase.Refresh(); Debug.Log("MANSION CAMERA CHECKS: " + result);
    }

    private static void OrbitModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) StopOrbit();
    }

    private static void StopOrbit()
    {
        EditorApplication.update -= OrbitTick;
        EditorApplication.playModeStateChanged -= OrbitModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= StopOrbit;
        if (orbitPad != null) { InputSystem.RemoveDevice(orbitPad); orbitPad = null; }
        if (body != null && EditorApplication.isPlaying)
        {
            body.position = originalPosition; body.rotation = originalRotation; body.linearVelocity = Vector3.zero;
        }
    }

    [MenuItem("Tools/I Refuse to Believe/Run Mansion Play Mode Checks")]
    public static void Start()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != MansionSceneBuilder.ScenePath)
            throw new InvalidOperationException("Enter Play Mode in MansionScene first.");
        if (keyboard != null) throw new InvalidOperationException("Checks already running.");
        body = GameObject.Find("Mansion Explorer").GetComponent<Rigidbody>();
        camera = Camera.main.transform;
        if (Mathf.Abs(Mathf.DeltaAngle(camera.eulerAngles.y, 0)) > 0.1f)
            throw new InvalidOperationException("Restart Play Mode before running checks; initial camera yaw must be zero.");
        originalPosition = body.position; originalRotation = body.rotation;
        Routes.Clear(); Results.Clear(); passed = failed = index = 0;
        for (int x = 0; x < 3; x++)
        for (int z = 0; z < 3; z++)
        foreach (Vector3 d in new[] { Vector3.right, Vector3.forward })
        {
            if (d.x > 0 && x == 2 || d.z > 0 && z == 2) continue;
            Vector3 start = MansionSceneBuilder.RoomCenter(x, z);
            Routes.Add(new Route { name = start + " -> " + (start + d * MansionSceneBuilder.Spacing), start = start, direction = d });
            Routes.Add(new Route { name = (start + d * MansionSceneBuilder.Spacing) + " -> " + start, start = start + d * MansionSceneBuilder.Spacing, direction = -d });
        }
        Routes.Add(new Route { name = "West boundary", start = MansionSceneBuilder.RoomCenter(0, 1), direction = Vector3.left, wall = true });
        Routes.Add(new Route { name = "East boundary", start = MansionSceneBuilder.RoomCenter(2, 0), direction = Vector3.right, wall = true });
        // The user's front steps now occupy the kitchen-facing south entrance.
        // Test a real enclosure wall at the study instead of closing that preserved entrance.
        // Study now connects to the front wing. Check the still-closed Lounge facade instead.
        bool frontWing = GameObject.Find("Completed structure - stair wings and lateral rooms") != null;
        Routes.Add(new Route { name = "South boundary", start = MansionSceneBuilder.RoomCenter(frontWing ? 2 : 0, 0), direction = Vector3.back, wall = true });
        Routes.Add(new Route { name = "Closed exit", start = MansionSceneBuilder.RoomCenter(1, 2), direction = Vector3.forward, wall = true });
        keyboard = InputSystem.AddDevice<Keyboard>("MansionValidationKeyboard");
        Results.AppendLine("Pruebas de integración en Play Mode: teclado virtual del Input System -> LocalPlayerMovement real -> Rigidbody/Physics. No equivale a recorrido manual. Cada caso recoloca temporalmente al jugador al inicio; las escenas no se guardan.");
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload += Abort;
        BeginRoute();
        Debug.Log("MANSION PLAY CHECKS started. Do not provide physical movement/look input until completion.");
    }

    private static void BeginRoute()
    {
        body.position = Routes[index].start + Vector3.up * 1.05f;
        body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        started = Time.time; maxSpeed = 0;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || body == null) { Abort(); return; }
        try
        {
            float elapsed = Time.time - started;
            if (elapsed < 0.3f) return;
            Route route = Routes[index];
            Key key = route.direction.x > 0 ? Key.D : route.direction.x < 0 ? Key.A : route.direction.z > 0 ? Key.W : Key.S;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            maxSpeed = Mathf.Max(maxSpeed, new Vector2(body.linearVelocity.x, body.linearVelocity.z).magnitude);
            float progress = Vector3.Dot(body.position - route.start, route.direction);
            float expected = route.name == "West boundary" ? 5.4f : 4.4f;
            bool done = route.wall ? elapsed > 3f : progress >= MansionSceneBuilder.Spacing - 0.15f || elapsed > 6;
            if (!done) return;
            bool floor = body.position.y > 0.9f && body.position.y < 1.15f;
            bool ok = floor && maxSpeed > 3.5f && (route.wall ? Mathf.Abs(progress - expected) < 0.35f : progress >= MansionSceneBuilder.Spacing - 0.15f);
            if (ok) passed++; else failed++;
            Results.AppendLine($"{(ok ? "PASS" : "FAIL")} {route.name}: displacement={progress:F3} m, y={body.position.y:F3}, max horizontal velocity={maxSpeed:F3} m/s.");
            if (route.name == "South boundary")
            {
                float distance = Vector3.Distance(camera.position, body.position + Vector3.up * 0.65f);
                bool shortened = distance < 1.5f;
                if (shortened) passed++; else failed++;
                Results.AppendLine($"{(shortened ? "PASS" : "FAIL")} camera automatic pull-in at south wall: distance={distance:F3} m (nominal 3.5 m).");
            }
            index++;
            if (index >= Routes.Count) Finish(); else BeginRoute();
        }
        catch (Exception exception) { Results.AppendLine("ERROR: " + exception); failed++; Finish(); }
    }

    private static void Finish()
    {
        Results.AppendLine($"Result: {passed} passed, {failed} failed. Manual keyboard/mouse orbit, diagonal corners, furniture contacts and visual inspection remain necessary.");
        string result = Results.ToString();
        Cleanup();
        File.WriteAllText(MansionSceneBuilder.Output + "/PlayModeChecks.txt", result);
        AssetDatabase.Refresh();
        if (failed == 0) Debug.Log("MANSION PLAY CHECKS: " + result); else Debug.LogError("MANSION PLAY CHECKS: " + result);
    }

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) Abort();
    }

    private static void Abort()
    {
        if (keyboard == null) return;
        Debug.LogWarning("MANSION PLAY CHECKS interrupted; no successful completion claimed.");
        Cleanup();
    }

    private static void Cleanup()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        AssemblyReloadEvents.beforeAssemblyReload -= Abort;
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (body != null && EditorApplication.isPlaying)
        {
            body.position = originalPosition; body.rotation = originalRotation;
            body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        }
    }
}
