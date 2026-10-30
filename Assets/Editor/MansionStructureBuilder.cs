using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    private const string StructureRoot = "Completed structure - stair wings and lateral rooms";
    private const string HospitalParts = "Assets/Maps/Dnk_Dev/HospitalHorrorPack/Prefab/";

    [MenuItem("Tools/I Refuse to Believe/Complete Mansion Structure")]
    public static void CompleteMansionStructure()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find(StructureRoot) != null)
            throw new InvalidOperationException("Open MansionScene outside Play Mode; extension must not already exist.");
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        var root = new GameObject(StructureRoot).transform;
        var repairs = Group("Existing shell gaps - repaired", root);
        foreach (float x in new[] { -7.5f, 7.5f })
        foreach (float z in new[] { -9f, 9f }) Wall(new Vector3(x, UpperFloorY, z), z > 0 ? 180 : 0, 3.04f, false, false, repairs);
        foreach (float x in new[] { -5f, 5f }) Wall(new Vector3(x, 0, -19.5f), x < 0 ? 270 : 90, 3.12f, false, false, repairs);
        Wall(new Vector3(8, 0, -17.9f), 180, 6.12f, false, false, repairs);
        foreach (float z in new[] { -14.1f, -17.9f }) Wall(new Vector3(-8, 0, z), z > -16 ? 0 : 180, 6.12f, false, false, repairs);

        var upper = GameObject.Find("Playable upper floor").transform;
        // The six outer rail groups become internal door walls; atrium rails remain untouched.
        var oldGuards = upper.Find("Outer gallery edge guards");
        for (int i = 0; i < 6; i++) oldGuards.GetChild(i).gameObject.SetActive(false);
        foreach (float x in new[] { -15f, 15f }) BuildLateralRoom(x, root);
        BuildFrontWing(root);
        RetireIntrudingLegacyWall();
        EncloseStairWings(upper, root);
        AssetDatabase.SaveAssets(); Physics.SyncTransforms();
        EditorSceneManager.SaveScene(scene);
        var report = new StringBuilder(ValidateCurrent() + "\n" + ValidateUpperFloor() + "\n");
        int exposed = AuditFloorEdges(report);
        report.AppendLine("Exposed standing-capsule floor edge samples=" + exposed);
        report.AppendLine("Four new unfurnished rooms. Local geometry only; no escape rules, furniture, role exclusion or networking added.");
        File.WriteAllText(Output + "/StructureInspection.txt", report.ToString());
        Debug.Log("STRUCTURE BUILT: exposed edge samples=" + exposed + "; see StructureInspection.txt. Play Mode traversal still required.");
        Selection.activeGameObject = root.gameObject;
        SceneView.lastActiveSceneView?.LookAt(new Vector3(-4, 4, -6), Quaternion.Euler(60, 30, 0), 38);
    }

    private static void BuildLateralRoom(float x, Transform parent)
    {
        var room = Group(x < 0 ? "West upper gallery room - empty" : "East upper gallery room - empty", parent);
        Vector3 c = new Vector3(x, UpperFloorY, 0);
        ImportedFlatDeck("Lateral room floor", c, new Vector2(12, 10), room);
        foreach (float z in new[] { -5f, 5f })
            SegmentedFace(new Vector3(x, UpperFloorY, z), z > 0 ? 0 : 180, 12, new[] { (0f, 3.2f, 3f) }, room);
        SegmentedFace(new Vector3(x < 0 ? -9 : 9, UpperFloorY, 0), x < 0 ? 90 : 270, 10, new[] { (0f, 3.2f, 3f) }, room);
        foreach (float z in new[] { -2.5f, 2.5f })
            Wall(new Vector3(x < 0 ? -21 : 21, UpperFloorY, z), x < 0 ? 270 : 90, 5.04f, false, true, room);
        LightAt("Lateral gallery warm light", c + Vector3.up * 3, room, 5, 10);
    }

    private static void BuildFrontWing(Transform parent)
    {
        var lower = GameObject.Find("Rooms - provisional layout").transform;
        var upperRooms = GameObject.Find("Playable upper floor").transform.Find("Upper rooms");
        CutFace(lower.Find("Study"), new Vector3(-16, 0, -21), 180, 10, null, true);
        CutFace(upperRooms.Find("Guest Bedroom"), new Vector3(-15, UpperFloorY, -21), 180, 12, null, true);
        foreach (float y in new[] { 0f, UpperFloorY })
        {
            var room = Group(y == 0 ? "Front lower antechamber - empty" : "Front upper chamber - empty", parent);
            UpperDeck("Front wing room floor", new Vector3(-15, y, -30.5f), new Vector2(12, 15), room, wood);
            float northX = y == 0 ? -16 : -15;
            SegmentedFace(new Vector3(-15, y, -23), 0, 12, new[] { (northX + 15, 3.2f, 3f) }, room);
            SegmentedFace(new Vector3(-9, y, -30.5f), 90, 15, new[] { (-4f, 3.2f, 3f) }, room);
            foreach (float z in new[] { -34.25f, -26.75f }) Wall(new Vector3(-21, y, z), 270, 7.54f, false, true, room);
            foreach (float x in new[] { -18f, -12f }) Wall(new Vector3(x, y, -38), 180, 6.04f, false, true, room);
            StraightPassage("North wing link", new Vector3(northX, y, -22), new Vector2(3.2f, 2.04f), false, room);
            if (y == 0) StraightPassage("Lower wing cross link", new Vector3(-6.7f, y, -26.5f), new Vector2(4.6f, 3.2f), true, room);
            else StraightPassage("Upper wing bridge", new Vector3(-3.3f, y, -26.5f), new Vector2(11.4f, 3.2f), true, room);
            LightAt("Front chamber warm light", new Vector3(-15, y + 3, -30), room, 6, 11);
        }
        StructuralBand(new Vector3(-15, 3.6f, -38), 180, 12, parent);
        StructuralBand(new Vector3(-15, 3.6f, -23), 0, 12, parent);
        StructuralBand(new Vector3(-21, 3.6f, -30.5f), 270, 15, parent);
        StructuralBand(new Vector3(-9, 3.6f, -30.5f), 90, 15, parent);
        // Existing main return railing needs one opening at the new bridge, not removal of its full length.
        var stairs = GameObject.Find("Playable upper floor").transform.Find("Two stairs and covered lower route");
        foreach (Transform child in stairs)
        {
            var box = child.GetComponentInChildren<BoxCollider>();
            if (child.name == "Safety balustrade" && box != null && Mathf.Abs(box.bounds.center.x - 2.4f) < 0.1f
                && Mathf.Abs(box.bounds.center.z + 29) < 0.1f) child.gameObject.SetActive(false);
        }
        Rail(new Vector3(2.4f, UpperFloorY, -32.55f), false, 8.9f, parent);
        Rail(new Vector3(2.4f, UpperFloorY, -22.95f), false, 3.9f, parent);
    }

    private static void StraightPassage(string name, Vector3 c, Vector2 size, bool alongX, Transform parent)
    {
        var passage = Group(name, parent);
        UpperDeck(name + " floor", c, size, passage, stone);
        float length = alongX ? size.x : size.y;
        Vector3 side = alongX ? Vector3.forward : Vector3.right;
        foreach (float sign in new[] { -1f, 1f })
            Wall(c + side * sign * (alongX ? size.y : size.x) / 2, alongX ? (sign > 0 ? 0 : 180) : (sign > 0 ? 90 : 270), length + 0.04f, false, false, passage);
        LightAt("Link light", c + Vector3.up * 2.8f, passage, 3, 6);
    }

    private static void ImportedFlatDeck(string name, Vector3 c, Vector2 size, Transform parent)
    {
        var group = Group(name, parent);
        int nx = Mathf.CeilToInt(size.x / 3), nz = Mathf.CeilToInt(size.y / 3);
        for (int x = 0; x < nx; x++)
        for (int z = 0; z < nz; z++)
            Place(HospitalParts + "P_Floor_01.prefab", c + new Vector3(-size.x / 2 + (x + 0.5f) * size.x / nx, 0, -size.y / 2 + (z + 0.5f) * size.y / nz),
                0, new Vector3(size.x / nx, 0, size.y / nz), group, stone);
        Box("Deck collision", c - Vector3.up * 0.125f, new Vector3(size.x + 0.01f, 0.25f, size.y + 0.01f), group);
    }

    private static void EncloseStairWings(Transform upper, Transform parent)
    {
        var group = Group("Full stairwell envelopes", parent);
        var stairs = upper.Find("Two stairs and covered lower route");
        foreach (Transform child in stairs)
            if (child.gameObject.activeSelf && child.name.StartsWith("dfk_wall_")
                && Mathf.Abs(BoundsOf(child.gameObject).center.x + 4.4f) < 0.15f) child.gameObject.SetActive(false);
        SegmentedFace(new Vector3(-4.4f, 0, -30.5f), 270, 19, new[] { (4f, 3.2f, 3f) }, group);
        // Close the 2 m band between the existing lower walls and the upper floor.
        StructuralBand(new Vector3(-4.4f, 3.6f, -30.8f), 270, 19.6f, group);
        StructuralBand(new Vector3(5.7f, 3.6f, -30.8f), 90, 19.6f, group);
        StructuralBand(new Vector3(0.65f, 3.6f, -40), 180, 10.1f, group);
        SegmentedFace(new Vector3(-4.4f, UpperFloorY, -30.8f), 270, 19.6f, new[] { (4.3f, 3.2f, 3f) }, group);
        LongFacade(new Vector3(5.7f, UpperFloorY, -30.8f), 90, 19.6f, group);
        LongFacade(new Vector3(0.65f, UpperFloorY, -40.6f), 180, 10.1f, group);
        // Service tower retains its open stair void and guarded turning landing.
        foreach (var face in new[] { (new Vector3(-41.8f, 0, 13.8f), 270f, 9.6f),
                     (new Vector3(-31.3f, 0, 9), 180f, 21f), (new Vector3(-31.3f, 0, 18.6f), 0f, 21f) })
        {
            StructuralBand(face.Item1 + Vector3.up * 3.6f, face.Item2, face.Item3, group);
            LongFacade(face.Item1 + Vector3.up * UpperFloorY, face.Item2, face.Item3, group);
        }
        // Reuse the existing continuous ground court rather than duplicate its coplanar floor.
    }

    private static void RetireIntrudingLegacyWall()
    {
        var corridor = GameObject.Find("Corridors - twelve connections").transform.Find("Passage -8, -16");
        Bounds interior = new Bounds(new Vector3(-15, 1.8f, -30.5f), new Vector3(11, 3.2f, 14));
        foreach (var collider in corridor.GetComponentsInChildren<BoxCollider>())
            if (collider.enabled && collider.name == "Wall collision" && collider.bounds.Intersects(interior))
            {
                Debug.Log("Preserved inactive displaced corridor wall: " + HierarchyPath(collider.transform) + " | " + collider.bounds);
                collider.transform.parent.gameObject.SetActive(false);
            }
    }

    [MenuItem("Tools/I Refuse to Believe/Refine Front Wing Junction")]
    public static void RefineFrontWingJunction()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open MansionScene outside Play Mode.");
        var root = GameObject.Find(StructureRoot).transform;
        var link = root.Find("Front lower antechamber - empty/Lower wing cross link");
        if (link.Find("Junction refined") != null) return;
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        foreach (Transform child in link)
            if (child.name.StartsWith("dfk_wall_") || child.name == "Lower wing cross link floor")
            {
                child.gameObject.SetActive(false);
                child.name += " - initial retained inactive";
            }
        UpperDeck("Refined lower link floor", new Vector3(-6.7f, 0, -26.5f), new Vector2(4.6f, 3.2f), link, stone);
        foreach (float z in new[] { -28.1f, -24.9f })
            Wall(new Vector3(-6.7f, 0, z), z < -26.5f ? 180 : 0, 4.64f, false, false, link);
        var duplicate = root.Find("Full stairwell envelopes/Main stair lower foundation");
        if (duplicate != null) duplicate.gameObject.SetActive(false);
        RetireIntrudingLegacyWall();
        Group("Junction refined", link);
        Physics.SyncTransforms(); EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        var report = new StringBuilder(ValidateCurrent() + "\n" + ValidateUpperFloor() + "\n");
        int exposed = AuditFloorEdges(report);
        report.AppendLine("Exposed standing-capsule floor edge samples=" + exposed);
        report.AppendLine("Lower link walls stop at the stairwell boundary; displaced old corridor wall retained inactive. Existing stair ground court reused without a duplicate coplanar floor.");
        File.WriteAllText(Output + "/StructureInspection.txt", report.ToString());
        Debug.Log("STRUCTURE JUNCTION REFINED: exposed samples=" + exposed);
    }

    private static void StructuralBand(Vector3 c, float yaw, float width, Transform parent)
    {
        int n = Mathf.CeilToInt(width / 3);
        Vector3 tangent = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        for (int i = 0; i < n; i++)
        {
            Vector3 p = c + tangent * (-width / 2 + (i + 0.5f) * width / n);
            var panel = Place(HospitalParts + "P_Wall_01.prefab", p, yaw, new Vector3(width / n + 0.01f, 2, 0), parent, StructurePlaster());
            panel.name = "Stairwell infill - imported modular wall";
            Box("Structural wall collision", p + Vector3.up, Mathf.Abs(tangent.x) > 0.5f ? new Vector3(width / n + 0.02f, 2, 0.16f) : new Vector3(0.16f, 2, width / n + 0.02f), panel.transform);
        }
    }

    private static Material StructurePlaster()
    {
        string path = Output + "/StructureAgedPlaster.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetTexture("_BaseMap", Load<Texture2D>("Assets/TexturasJPG/Concrete035_2K-JPG_Color.jpg"));
        material.SetTextureScale("_BaseMap", new Vector2(1, 1));
        material.SetFloat("_Smoothness", 0.15f); material.SetFloat("_Cull", 0);
        AssetDatabase.CreateAsset(material, path); return material;
    }

    private static void LongFacade(Vector3 c, float yaw, float width, Transform parent)
    {
        int n = Mathf.CeilToInt(width / 5);
        Vector3 tangent = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        for (int i = 0; i < n; i++) Wall(c + tangent * (-width / 2 + (i + 0.5f) * width / n), yaw, width / n + 0.02f, false, i % 2 == 0, parent);
    }

    [MenuItem("Tools/I Refuse to Believe/Inspect Structure Edges")]
    public static void InspectStructureEdges()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open MansionScene outside Play Mode.");
        var report = new StringBuilder("Structural inspection; capsule radius 0.5, standing height 2. No scene changes.\n");
        foreach (string name in new[] { "P_Wall_01", "P_Wall_02", "P_Floor_01", "P_Column_01", "P_Module_DoorRoom_01" })
        {
            string path = HospitalParts + name + ".prefab";
            var obj = PrefabUtility.LoadPrefabContents(path);
            try
            {
                report.AppendLine(path + " | " + BoundsOf(obj));
                foreach (var renderer in obj.GetComponentsInChildren<MeshRenderer>(true))
                    report.AppendLine("  " + renderer.name + " | " + renderer.bounds + " | " +
                        string.Join(",", renderer.sharedMaterials.Select(m => m == null ? "MISSING" : m.name + ":" + m.shader.name)));
            }
            finally { PrefabUtility.UnloadPrefabContents(obj); }
        }
        Physics.SyncTransforms();
        int exposed = AuditFloorEdges(report);
        report.AppendLine("Exposed floor edge samples=" + exposed + ". Samples identify local geometry risks, not proof of reachability from spawn.");
        Directory.CreateDirectory("Library/MansionSceneBackups");
        File.WriteAllText("Library/MansionSceneBackups/StructureEdgeInspection.txt", report.ToString());
        Debug.Log("STRUCTURE INSPECTION: " + exposed + " exposed samples; report Library/MansionSceneBackups/StructureEdgeInspection.txt");
    }

    public static int AuditFloorEdges(StringBuilder report)
    {
        int exposed = 0;
        foreach (var floor in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<BoxCollider>()))
        {
            if (!floor.enabled || floor.isTrigger || !(floor.name == "Deck collision" || floor.name == "Floor collision"
                || floor.name == "Passage floor" || floor.name == "Service passage floor" || floor.name == "Garden ground collision")) continue;
            Bounds b = floor.bounds;
            report.AppendLine("FLOOR " + HierarchyPath(floor.transform) + " | " + b);
            foreach (Vector3 outward in new[] { Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
            {
                bool xFace = Mathf.Abs(outward.x) > 0.5f;
                float length = xFace ? b.size.z : b.size.x;
                int count = Mathf.CeilToInt(length / 0.75f);
                for (int i = 0; i < count; i++)
                {
                    Vector3 p = new Vector3(b.center.x, b.max.y, b.center.z);
                    p += outward * ((xFace ? b.size.x : b.size.z) / 2);
                    p += (xFace ? Vector3.forward : Vector3.right) * (-length / 2 + (i + 0.5f) * length / count);
                    Vector3 inside = p - outward * 0.65f, outside = p + outward * 0.65f;
                    if (HasFloor(outside, 0.4f)) continue;
                    bool blocked = Physics.CheckCapsule(inside + Vector3.up * 0.55f, inside + Vector3.up * 1.55f, 0.49f, ~0, QueryTriggerInteraction.Ignore)
                        || Physics.CapsuleCast(inside + Vector3.up * 0.55f, inside + Vector3.up * 1.55f, 0.49f, outward, 1.3f, ~0, QueryTriggerInteraction.Ignore);
                    if (blocked) continue;
                    exposed++; report.AppendLine("  EXPOSED " + p + " -> " + outward);
                }
            }
        }
        foreach (var ramp in new[] { (new Vector3(0, 0, -21), new Vector3(0, UpperFloorY, -37)),
                     (new Vector3(-22, 0, 16), new Vector3(-38, UpperFloorY, 16)) })
        {
            Vector3 along = ramp.Item2 - ramp.Item1; along.y = 0;
            Vector3 side = Vector3.Cross(Vector3.up, along.normalized);
            for (int i = 0; i <= 32; i++)
            foreach (float sign in new[] { -1f, 1f })
            {
                Vector3 p = Vector3.Lerp(ramp.Item1, ramp.Item2, i / 32f) + side * sign * 1.7f;
                Vector3 outward = side * sign, inside = p - outward * 0.65f;
                if (HasFloor(p + outward * 0.65f, 0.4f)) continue;
                if (Physics.CapsuleCast(inside + Vector3.up * 0.55f, inside + Vector3.up * 1.55f, 0.49f,
                        outward, 1.3f, ~0, QueryTriggerInteraction.Ignore)) continue;
                exposed++; report.AppendLine("RAMP EXPOSED " + p + " -> " + outward);
            }
        }
        return exposed;
    }

    private static bool HasFloor(Vector3 p, float tolerance)
    {
        return Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 0.3f + tolerance, ~0, QueryTriggerInteraction.Ignore)
            .Any(h => h.normal.y > 0.65f && Mathf.Abs(h.point.y - p.y) <= tolerance);
    }

    private static string HierarchyPath(Transform t)
    {
        string path = t.name;
        while (t.parent != null) { t = t.parent; path = t.name + "/" + path; }
        return path;
    }
}
