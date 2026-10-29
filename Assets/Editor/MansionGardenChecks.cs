using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

public static class MansionGardenChecks
{
    private struct Route
    {
        public string name;
        public Vector3 start, direction;
        public float length;
        public bool crouch, blocked, releaseInside;
    }
    private static readonly List<Route> Routes = new();
    private static readonly StringBuilder Report = new();
    private static Keyboard keyboard;
    private static Rigidbody body;
    private static LocalCrouch posture;
    private static Vector3 original;
    private static int index, passed, failed;
    private static float started, reachedAt, holdStarted;
    private static bool triedRelease, heldLow;

    [MenuItem("Tools/I Refuse to Believe/Run Garden and Crouch Checks")]
    public static void Start() => StartRoutes(false);

    [MenuItem("Tools/I Refuse to Believe/Retest Library Service Passage")]
    public static void RetestLibrary() => StartRoutes(true);

    private static void StartRoutes(bool serviceOnly)
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != MansionSceneBuilder.ScenePath || keyboard != null)
            throw new InvalidOperationException("Open extended MansionScene in Play Mode, with no other checks running.");
        body = GameObject.Find("Mansion Explorer").GetComponent<Rigidbody>();
        posture = body.GetComponent<LocalCrouch>();
        if (posture == null || Mathf.Abs(Mathf.DeltaAngle(Camera.main.transform.eulerAngles.y, 0)) > 0.1f)
            throw new InvalidOperationException("Restart Play Mode: crouch component and initial camera yaw zero required.");
        original = body.position; Routes.Clear(); Report.Clear(); index = passed = failed = 0;
        AddPair("Dining - garden", new Vector3(16, 0, 0), Vector3.right, 14, false);
        AddPair("Lounge concealed return", new Vector3(19.3f, 0, -13), Vector3.right, 8, true);
        AddPair("Greenhouse concealed return", new Vector3(19.3f, 0, 13), Vector3.right, 8, true);
        AddPair("Library - chapel service passage", new Vector3(-11.9f, 0, 4.8f), Vector3.forward, 6.4f, true);
        foreach (var route in new[] { Routes[2], Routes[4], Routes[6] })
            Routes.Add(new Route { name = route.name + " standing blocked", start = route.start, direction = route.direction, blocked = true, length = 1.25f });
        Routes.Add(new Route { name = "Garden east enclosure", start = new Vector3(47, 0, 10), direction = Vector3.right, blocked = true, length = 3.1f });
        Routes.Add(new Route { name = "Fountain basin collision", start = new Vector3(33, 0, 0), direction = Vector3.right, blocked = true, length = 3.8f });
        var release = Routes[2]; release.releaseInside = true; Routes[2] = release;
        if (serviceOnly) Routes.RemoveAll(route => !route.name.StartsWith("Library"));
        keyboard = InputSystem.AddDevice<Keyboard>("GardenValidationKeyboard");
        Report.AppendLine("Play Mode integration using virtual Input System keyboard and actual local movement, crouch, camera and Physics. Not a manual playtest. Each case temporarily repositions the player; scene is not saved.");
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += OnMode;
        AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
        Begin(); Debug.Log("GARDEN CHECKS started; do not provide physical input or start another check.");
    }

    private static void AddPair(string name, Vector3 start, Vector3 direction, float length, bool crouch)
    {
        Routes.Add(new Route { name = name + " outbound", start = start, direction = direction, length = length, crouch = crouch });
        Routes.Add(new Route { name = name + " inbound", start = start + direction * length, direction = -direction, length = length, crouch = crouch });
    }

    private static void Begin()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        body.position = Routes[index].start + Vector3.up; body.linearVelocity = Vector3.zero;
        started = Time.time; reachedAt = holdStarted = -1; triedRelease = false; heldLow = true;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || body == null) { Cleanup(); return; }
        try
        {
            Route route = Routes[index]; float elapsed = Time.time - started;
            if (elapsed < 0.35f) return;
            float distance = Vector3.Dot(body.position - route.start, route.direction);
            Key key = route.direction.x > 0 ? Key.D : route.direction.x < 0 ? Key.A : route.direction.z > 0 ? Key.W : Key.S;
            if (route.releaseInside && !triedRelease && distance > 3.6f)
            { triedRelease = true; holdStarted = Time.time; }
            if (holdStarted >= 0 && Time.time - holdStarted < 1)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                if (Time.time - holdStarted > 0.2f) heldLow &= posture.IsCrouched;
                return;
            }
            if (reachedAt >= 0)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                if (Time.time - reachedAt < 0.5f) return;
                bool ok = body.position.y > 0.9f && body.position.y < 1.15f;
                ok &= route.blocked ? distance > 0.05f && distance < route.length : distance >= route.length - 0.2f;
                if (route.crouch) ok &= !posture.IsCrouched && body.GetComponent<CapsuleCollider>().height > 1.99f;
                if (route.releaseInside) ok &= triedRelease && heldLow;
                if (ok) passed++; else failed++;
                Report.AppendLine($"{(ok ? "PASS" : "FAIL")} {route.name}: distance={distance:F3}, y={body.position.y:F3}, standing after exit={!posture.IsCrouched}, stayed low on release={heldLow}.");
                if (!ok)
                {
                    var capsule = body.GetComponent<CapsuleCollider>();
                    Vector3 center = body.transform.TransformPoint(capsule.center);
                    float half = capsule.height / 2 - capsule.radius;
                    foreach (var hit in Physics.CapsuleCastAll(center - Vector3.up * half, center + Vector3.up * half,
                                 capsule.radius * 0.99f, route.direction, 1, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.transform.IsChildOf(body.transform)) continue;
                        string path = hit.collider.name;
                        for (Transform p = hit.collider.transform.parent; p != null; p = p.parent) path = p.name + "/" + path;
                        Report.AppendLine("Blocking probe: " + path + " at " + hit.point + ", normal=" + hit.normal);
                    }
                }
                index++; if (index == Routes.Count) Finish(); else Begin(); return;
            }
            InputSystem.QueueStateEvent(keyboard, route.crouch && !(triedRelease && route.releaseInside)
                ? new KeyboardState(key, Key.C) : new KeyboardState(key));
            if (route.blocked ? elapsed > 2.5f : distance >= route.length - 0.15f || elapsed > 10) reachedAt = Time.time;
        }
        catch (Exception e) { failed++; Report.AppendLine("ERROR: " + e); Finish(); }
    }

    private static void Finish()
    {
        Report.AppendLine($"Result: {passed} passed, {failed} failed. Manual traversal, cover visibility and pursuit balance with two players remain pending.");
        string result = Report.ToString(); Cleanup();
        File.WriteAllText(MansionSceneBuilder.Output + "/GardenPlayModeChecks.txt", result);
        AssetDatabase.Refresh();
        if (failed > 0) Debug.LogError("GARDEN CHECKS: " + result); else Debug.Log("GARDEN CHECKS: " + result);
    }

    private static void OnMode(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingPlayMode) Cleanup();
    }

    private static void Cleanup()
    {
        EditorApplication.update -= Tick;
        EditorApplication.playModeStateChanged -= OnMode;
        AssemblyReloadEvents.beforeAssemblyReload -= Cleanup;
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (body != null && EditorApplication.isPlaying) { body.position = original; body.linearVelocity = Vector3.zero; }
    }
}
