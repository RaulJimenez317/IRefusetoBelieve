using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;

// Opt-in integration checks through the real local input/controller and Physics.
public static class MansionUpperFloorChecks
{
    public struct Edge { public string name; public Vector3 start, end; }
    private struct Route { public Edge edge; public bool crouch, blocked; }
    private static readonly List<Route> Routes = new();
    private static readonly StringBuilder Report = new();
    private static Keyboard keyboard;
    private static Rigidbody body;
    private static Vector3 original;
    private static int index, passed, failed;
    private static float started, reached;
    private static bool junctionOnly;
    private static string reportPath;
    private static bool basementOnly;

    [MenuItem("Tools/I Refuse to Believe/Run Basement Play Checks")]
    public static void TestBasement()
    {
        basementOnly = true;
        try { Start(); } finally { basementOnly = false; }
    }

    [MenuItem("Tools/I Refuse to Believe/Retest Structural Junction")]
    public static void RetestJunction()
    {
        junctionOnly = true;
        try { Start(); }
        finally { junctionOnly = false; }
    }

    public static IEnumerable<Edge> UpperEdges()
    {
        float y = MansionSceneBuilder.UpperFloorY;
        Vector3[] corners = { new Vector3(-7, y, -7), new Vector3(7, y, -7), new Vector3(7, y, 7), new Vector3(-7, y, 7) };
        for (int i = 0; i < 4; i++) yield return new Edge { name = "Gallery loop " + i, start = corners[i], end = corners[(i + 1) % 4] };
        foreach (int z in new[] { -1, 1 })
        {
            foreach (int x in new[] { -1, 0, 1 })
                yield return new Edge { name = "Room to gallery " + x + "," + z, start = new Vector3(x * 15, y, z * 15), end = new Vector3(x * 15, y, z * 7) };
            foreach (int x in new[] { -1, 0 })
                yield return new Edge { name = "Side room link " + x + "," + z, start = new Vector3(x * 15, y, z * 15), end = new Vector3((x + 1) * 15, y, z * 15) };
        }
    }

    [MenuItem("Tools/I Refuse to Believe/Run Upper Floor Play Checks")]
    public static void Start()
    {
        if (!EditorApplication.isPlaying || SceneManager.GetActiveScene().path != MansionSceneBuilder.ScenePath || keyboard != null)
            throw new InvalidOperationException("Open MansionScene in Play Mode, no other checks running.");
        body = GameObject.Find("Mansion Explorer").GetComponent<Rigidbody>();
        if (Mathf.Abs(Mathf.DeltaAngle(Camera.main.transform.eulerAngles.y, 0)) > 0.1f)
            throw new InvalidOperationException("Restart Play Mode for initial camera yaw zero.");
        float y = MansionSceneBuilder.UpperFloorY;
        bool completedStructure = GameObject.Find("Completed structure - stair wings and lateral rooms") != null;
        Routes.Clear(); Report.Clear(); index = passed = failed = 0; original = body.position;
        foreach (var edge in UpperEdges()) AddPair(edge.name, edge.start, edge.end);
        AddPair("Main stair", new Vector3(0, 0, -20), new Vector3(0, y, -38));
        AddPair("West service stair", new Vector3(-21, 0, 16), new Vector3(-39, y, 16));
        AddPair("Main turning landing", new Vector3(0, y, -38.8f), new Vector3(4, y, -38.8f));
        AddPair("Main upper return", new Vector3(4, y, -38.8f), new Vector3(4, y, -15));
        AddPair("West turning landing", new Vector3(-39.8f, y, 16), new Vector3(-39.8f, y, 11.6f));
        AddPair("West upper return", new Vector3(-39.8f, y, 11.6f), new Vector3(-15, y, 11.6f));
        foreach (float x in new[] { -3.5f, 3.5f })
            AddPair("Lower low entrance " + x, new Vector3(x, 0, -19.5f), new Vector3(x, 0, -23), true);
        AddPair("Lower covered path", new Vector3(3.5f, 0, -23), new Vector3(3.5f, 0, -38.5f));
        AddPair("Lower rear link", new Vector3(3.5f, 0, -38.5f), new Vector3(-3.5f, 0, -38.5f));
        AddPair("Lower west return", new Vector3(-3.5f, 0, -38.5f), new Vector3(-3.5f, 0, -23));
        Routes.Add(new Route { edge = new Edge { name = "Atrium west railing", start = new Vector3(-7, y, 0), end = new Vector3(-3, y, 0) }, blocked = true });
        Routes.Add(new Route { edge = new Edge { name = "Atrium east railing", start = new Vector3(7, y, 0), end = new Vector3(3, y, 0) }, blocked = true });
        Routes.Add(new Route { edge = new Edge { name = "Atrium north railing", start = new Vector3(0, y, 7), end = new Vector3(0, y, 3) }, blocked = true });
        Routes.Add(new Route { edge = new Edge { name = "Atrium south railing", start = new Vector3(0, y, -7), end = new Vector3(0, y, -3) }, blocked = true });
        foreach (float x in new[] { -13f, 13f })
        foreach (float sign in new[] { -1f, 1f })
            Routes.Add(new Route { edge = new Edge { name = "Extended gallery railing " + x + "," + sign,
                start = new Vector3(x, y, sign * 7), end = new Vector3(x, y, sign * 3) }, blocked = true });
        foreach (float sign in new[] { -1f, 1f })
        {
            if (completedStructure) AddPair("New lateral room entry " + sign, new Vector3(sign * 7, y, 0), new Vector3(sign * 15, y, 0));
            else Routes.Add(new Route { edge = new Edge { name = "Outer side railing " + sign,
                start = new Vector3(sign * 7, y, 0), end = new Vector3(sign * 11, y, 0) }, blocked = true });
        }
        if (completedStructure)
        {
            foreach (float sign in new[] { -1f, 1f })
            {
                AddPair("Lateral north-south room " + sign, new Vector3(sign * 15, y, -7), new Vector3(sign * 15, y, 7));
                AddBlocked("Lateral exterior wall " + sign, new Vector3(sign * 19, y, 0), new Vector3(sign * 23, y, 0));
                AddBlocked("Main stair side guard " + sign, new Vector3(0, 2.8f, -29), new Vector3(sign * 4, 2.8f, -29));
                AddBlocked("West stair side guard " + sign, new Vector3(-30, 2.8f, 16), new Vector3(-30, 2.8f, 16 + sign * 4));
                AddBlocked("Kitchen side repair " + sign, new Vector3(sign * 3, 0, -19.5f), new Vector3(sign * 7, 0, -19.5f));
                foreach (float x in new[] { -7.5f, 7.5f })
                    AddBlocked("Upper gap repair " + x + "," + sign, new Vector3(x, y, sign * 7), new Vector3(x, y, sign * 11));
            }
            AddPair("Ground front wing north link", new Vector3(-16, 0, -16), new Vector3(-16, 0, -30.5f));
            AddPair("Upper front wing north link", new Vector3(-15, y, -15), new Vector3(-15, y, -30.5f));
            AddPair("Ground front wing cross link", new Vector3(-15, 0, -26.5f), new Vector3(-3.5f, 0, -26.5f));
            AddPair("Upper bridge over main stair", new Vector3(-15, y, -26.5f), new Vector3(4, y, -26.5f));
            AddBlocked("West corridor south repair", new Vector3(-8, 0, -16), new Vector3(-8, 0, -20));
            AddBlocked("West corridor north repair", new Vector3(-8, 0, -16), new Vector3(-8, 0, -12));
            AddBlocked("East corridor south repair", new Vector3(8, 0, -16), new Vector3(8, 0, -20));
            AddBlocked("Main landing west edge", new Vector3(0, y, -38.8f), new Vector3(-4, y, -38.8f));
            AddBlocked("Main landing front edge", new Vector3(0, y, -38.6f), new Vector3(0, y, -42.6f));
            AddBlocked("Main landing east edge", new Vector3(4, y, -38.8f), new Vector3(8, y, -38.8f));
            AddBlocked("Service landing west edge", new Vector3(-39.8f, y, 13.8f), new Vector3(-43.8f, y, 13.8f));
            AddBlocked("Service landing north edge", new Vector3(-39.8f, y, 16), new Vector3(-39.8f, y, 20));
        }
        if (junctionOnly)
            Routes.RemoveAll(r => !(r.edge.name.StartsWith("Lower west return") || r.edge.name.StartsWith("Ground front wing cross link")
                || r.edge.name.StartsWith("Ground front wing north link") || r.edge.name == "Main stair outbound" || r.edge.name == "Main stair inbound"));
        reportPath = MansionSceneBuilder.Output + (junctionOnly ? "/StructureJunctionPlayChecks.txt" : "/UpperFloorPlayChecks.txt");
        if (basementOnly)
        {
            Routes.Clear();
            AddPair("Chapel basement stair", new Vector3(-16, 0, 20), new Vector3(-16, -5.6f, 40));
            AddPair("Greenhouse basement stair", new Vector3(16, 0, 19), new Vector3(16, -5.6f, 40));
            AddPair("Basement south detour", new Vector3(-16, -5.6f, 39.2f), new Vector3(16, -5.6f, 39.2f));
            AddPair("Basement north detour", new Vector3(-16, -5.6f, 50.8f), new Vector3(16, -5.6f, 50.8f));
            foreach (float x in new[] { -16f, 16f })
                AddPair("Basement lateral route " + x, new Vector3(x, -5.6f, 40), new Vector3(x, -5.6f, 50.8f));
            AddBlocked("Second exit closed", new Vector3(0, -5.6f, 51), new Vector3(0, -5.6f, 55));
            AddPair("Atrium ground beneath fascia", new Vector3(0, 0, -6), new Vector3(0, 0, 6));
            reportPath = MansionSceneBuilder.Output + "/BasementPlayChecks.txt";
        }
        keyboard = InputSystem.AddDevice<Keyboard>("UpperFloorValidationKeyboard");
        Report.AppendLine("Play Mode integration: virtual keyboard -> existing movement/crouch -> Rigidbody/Physics. No manual playtest. Each segment repositions the player at its beginning; the scene is never saved by checks.");
        Report.AppendLine(basementOnly ? "Basement access, circulation, closed door and atrium regression suite." : junctionOnly ? "Targeted rerun after structural junction repair; full earlier run is retained separately." : "Full upper-floor and structure suite.");
        EditorApplication.update += Tick; EditorApplication.playModeStateChanged += OnMode; AssemblyReloadEvents.beforeAssemblyReload += Cleanup;
        Begin(); Debug.Log("UPPER CHECKS started: " + Routes.Count + " cases. Do not provide input or run other checks.");
    }

    private static void AddBlocked(string name, Vector3 start, Vector3 end)
    {
        Routes.Add(new Route { edge = new Edge { name = name, start = start, end = end }, blocked = true });
    }

    private static void AddPair(string name, Vector3 start, Vector3 end, bool crouch = false)
    {
        Routes.Add(new Route { edge = new Edge { name = name + " outbound", start = start, end = end }, crouch = crouch });
        Routes.Add(new Route { edge = new Edge { name = name + " inbound", start = end, end = start }, crouch = crouch });
    }

    private static void Begin()
    {
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        body.position = Routes[index].edge.start + Vector3.up; body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero;
        started = Time.time; reached = -1;
    }

    private static void Tick()
    {
        if (!EditorApplication.isPlaying || body == null) { Cleanup(); return; }
        try
        {
            var route = Routes[index]; Vector3 delta = route.edge.end - route.edge.start; delta.y = 0;
            Vector3 direction = delta.normalized; float length = delta.magnitude, elapsed = Time.time - started;
            if (elapsed < 0.35f) return;
            float progress = Vector3.Dot(body.position - route.edge.start, direction);
            if (reached >= 0)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                if (Time.time - reached < 0.6f) return;
                bool onFloor = Mathf.Abs(body.position.y - (route.edge.end.y + 1)) < 0.18f;
                bool ok = onFloor && (route.blocked ? progress > 1 && progress < 1.8f : progress >= length - 0.2f);
                if (route.crouch) ok &= !body.GetComponent<LocalCrouch>().IsCrouched;
                if (ok) passed++; else failed++;
                string line = $"{(ok ? "PASS" : "FAIL")} {route.edge.name}: progress={progress:F3}/{length:F3}, y={body.position.y:F3}, expected y={route.edge.end.y + 1:F3}.";
                Report.AppendLine(line); Debug.Log("UPPER CASE: " + line);
                if (!ok) BlockingProbe(direction);
                index++; if (index == Routes.Count) Finish(); else Begin(); return;
            }
            Key key = direction.x > 0.5f ? Key.D : direction.x < -0.5f ? Key.A : direction.z > 0 ? Key.W : Key.S;
            InputSystem.QueueStateEvent(keyboard, route.crouch ? new KeyboardState(key, Key.C) : new KeyboardState(key));
            float timeout = route.crouch ? length / 1.5f + 4 : length / 2.5f + 4;
            if (route.blocked ? elapsed > 2.5f : progress >= length - 0.13f || elapsed > timeout) reached = Time.time;
        }
        catch (Exception e) { failed++; Report.AppendLine("ERROR: " + e); Finish(); }
    }

    private static void BlockingProbe(Vector3 direction)
    {
        var capsule = body.GetComponent<CapsuleCollider>(); Vector3 center = body.transform.TransformPoint(capsule.center);
        float half = capsule.height / 2 - capsule.radius;
        foreach (var hit in Physics.CapsuleCastAll(center - Vector3.up * half, center + Vector3.up * half, capsule.radius * 0.99f,
                     direction, 1, ~0, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform.IsChildOf(body.transform)) continue;
            string path = hit.collider.name;
            for (var p = hit.collider.transform.parent; p != null; p = p.parent) path = p.name + "/" + path;
            Report.AppendLine("Blocking probe: " + path + ", point=" + hit.point + ", normal=" + hit.normal);
        }
    }

    private static void Finish()
    {
        Report.AppendLine($"Result: {passed} passed, {failed} failed. Manual camera handling, visual refinement and chase balance with two players remain pending.");
        string text = Report.ToString(); Cleanup(); File.WriteAllText(reportPath, text);
        AssetDatabase.Refresh(); if (failed > 0) Debug.LogError("UPPER CHECKS: " + text); else Debug.Log("UPPER CHECKS: " + text);
    }

    private static void OnMode(PlayModeStateChange state) { if (state == PlayModeStateChange.ExitingPlayMode) Cleanup(); }
    private static void Cleanup()
    {
        EditorApplication.update -= Tick; EditorApplication.playModeStateChanged -= OnMode; AssemblyReloadEvents.beforeAssemblyReload -= Cleanup;
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        if (body != null && EditorApplication.isPlaying) { body.position = original; body.linearVelocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
    }
}
