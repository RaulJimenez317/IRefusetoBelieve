using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Adds to the open scene. Never rebuilds or deletes existing user objects.
public static partial class MansionSceneBuilder
{
    [MenuItem("Tools/I Refuse to Believe/Extend Mansion With Garden")]
    public static void ExtendWithGarden()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath) throw new InvalidOperationException("Open MansionScene outside Play Mode.");
        if (GameObject.Find("Garden and service passages") != null) throw new InvalidOperationException("Garden already exists; inspect it instead of duplicating it.");
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        var rooms = GameObject.Find("Rooms - provisional layout").transform;
        // Retain every existing object; only the relevant old wall instances are deactivated.
        CutFace(rooms.Find("Dining Room"), new Vector3(22, 0, 0), 90, 12, null, true);
        CutFace(rooms.Find("Lounge"), new Vector3(21, 0, -16), 90, 10, -3f, false);
        CutFace(rooms.Find("Greenhouse"), new Vector3(21, 0, 16), 90, 10, 3f, false);
        CutFace(rooms.Find("Library"), new Vector3(-16, 0, 6), 0, 12, 4.1f, true);
        CutFace(rooms.Find("Chapel"), new Vector3(-16, 0, 10), 180, 12, -4.1f, true);
        var hall = rooms.Find("Central Hall");
        hall.localScale = new Vector3(4f / 3f, 1, 4f / 3f);
        var ceilings = GameObject.Find("Ceilings - toggle for inspection").transform;
        foreach (Transform child in ceilings)
        {
            var collider = child.GetComponent<BoxCollider>();
            if (child.name == "Central Hall ceiling" || collider != null && new Vector2(collider.bounds.center.x, collider.bounds.center.z).magnitude < 0.1f)
                child.gameObject.SetActive(false);
        }
        Roof(Vector3.zero, new Vector2(16, 16), ceilings, "Expanded Central Hall");
        foreach (float x in new[] { -3.8f, 3.8f })
        foreach (float z in new[] { -3.8f, 3.8f })
            Furniture(Kit + "Furnitures/dfk_shelf_01.prefab", new Vector3(x, 0, z), 0, new Vector3(3.2f, 2.1f, 0.5f), hall);

        var garden = new GameObject("Garden and service passages").transform;
        var earth = GardenMaterial("GardenEarth", new Color(0.12f, 0.16f, 0.09f));
        var foliage = GardenMaterial("GardenFoliage", new Color(0.075f, 0.12f, 0.055f));
        var bark = GardenMaterial("GardenBark", new Color(0.13f, 0.095f, 0.065f));
        var water = GardenMaterial("GardenWater", new Color(0.07f, 0.13f, 0.14f));
        // Ground is a real imported floor module; independent collider gives a flat continuous surface.
        Place(Kit + "Floors/dfk_floor_01.prefab", new Vector3(36, 0, 0), 0, new Vector3(28, 0, 46), garden, earth);
        Box("Garden ground collision", new Vector3(36, -0.15f, 0), new Vector3(28, 0.3f, 46), garden);
        foreach (float z in new[] { -23f, 23f })
            for (int i = 0; i < 7; i++) Wall(new Vector3(24 + i * 4, 0, z), z > 0 ? 0 : 180, 4.02f, false, false, garden);
        for (int i = 0; i < 10; i++) Wall(new Vector3(50, 0, -20.7f + i * 4.6f), 90, 4.62f, false, false, garden);
        // West enclosure has one broad entry and two low, concealed returns.
        SegmentedFace(new Vector3(22, 0, 0), 90, 46, new[] { (-13f, 1.8f, 1.3f), (0f, 4.8f, 3f), (13f, 1.8f, 1.3f) }, garden);
        LowPassage("Lounge - garden concealed return", new Vector3(23.4f, 0, -13), true, 5.2f, garden);
        LowPassage("Greenhouse - garden concealed return", new Vector3(23.4f, 0, 13), true, 5.2f, garden);
        LowPassage("Library - chapel service passage", new Vector3(-11.9f, 0, 8), false, 4.6f, garden);
        // Stone paths form a ring around the fountain and join the entrance/service route.
        Path(new Vector3(31, 0.008f, 0), new Vector2(18, 3.2f), garden);
        Path(new Vector3(26.5f, 0.009f, 0), new Vector2(3, 32), garden);
        foreach (float z in new[] { -5f, 5f }) Path(new Vector3(39, 0.008f, z), new Vector2(14, 3), garden);
        Path(new Vector3(45, 0.008f, 0), new Vector2(3, 13), garden);
        foreach (float z in new[] { -9f, 9f })
            Primitive("Overgrown hedge - line of sight break", PrimitiveType.Cube, new Vector3(30.5f, 1.05f, z), new Vector3(1.1f, 2.1f, 10), foliage, garden);
        Primitive("Fountain basin - provisional", PrimitiveType.Cylinder, new Vector3(39, 0.25f, 0), new Vector3(4.5f, 0.25f, 4.5f), stoneWall, garden);
        var surface = Primitive("Still water - provisional", PrimitiveType.Cylinder, new Vector3(39, 0.52f, 0), new Vector3(3.7f, 0.02f, 3.7f), water, garden);
        surface.GetComponent<Collider>().enabled = false;
        Primitive("Fountain column", PrimitiveType.Cylinder, new Vector3(39, 1.2f, 0), new Vector3(0.5f, 0.8f, 0.5f), stoneWall, garden);
        foreach (float z in new[] { -18f, 18f })
        foreach (float x in new[] { 35f, 45f }) Tree(new Vector3(x, 0, z), bark, foliage, garden);
        foreach (float z in new[] { -8f, 8f })
        {
            Furniture(Kit + "Furnitures/dfk_chair_01.prefab", new Vector3(46, 0, z), 270, new Vector3(0, 1f, 0), garden);
            LightAt("Warm garden pool", new Vector3(45, 2.8f, z), garden, 4, 8);
        }
        LightAt("House garden entrance", new Vector3(24, 2.8f, 0), garden, 6, 8);
        var palette = GardenMaterial("ExistingPlantPalette", Color.white);
        palette.SetTexture("_BaseMap", Load<Texture2D>("Assets/Poly Haven/Textures/mdvl_palette.png"));
        for (int i = 0; i < 4; i++)
            Place("Assets/Poly Haven/FBX/mdvl_interiors_pottedplant_01.fbx", new Vector3(33 + i * 3, 0, 20.5f), 0,
                new Vector3(0, 1.1f, 0), garden, palette);
        EditorUtility.SetDirty(palette);
        AddLocalPosture();
        RefineGarden();
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        string validation = ValidateCurrent();
        File.WriteAllText(Output + "/GardenInspection.txt",
            "Extensión incremental. Objetos manuales conservados; copia de la escena abierta en Library/MansionSceneBackups.\n" +
            "Casa aproximadamente 43 x 43 m; vestíbulo 16 x 16 m. Jardín 28 x 46 m. Conjunto principal aproximadamente 72 x 46 m, excluyendo añadidos manuales fuera del mapa.\n" +
            "Se conservan 12 pasos principales y 4 bucles interiores. Jardín conectado por comedor y dos pasos bajos (salón/invernadero); paso bajo adicional biblioteca-capilla.\n" +
            "Pasos bajos: ancho 1.8 m, altura libre 1.3 m. C sostenida: cápsula de 1.1 m, velocidad 60 %, valores provisionales. Se evita levantarse bajo techo.\n" +
            "Sin exclusión automática de monstruos, invisibilidad, IA, red ni escape funcional. Los accesos discretos solo aportan geometría/ocultación visual.\n" + validation);
        Debug.Log("GARDEN EXTENSION: " + validation);
    }

    [MenuItem("Tools/I Refuse to Believe/Refine Garden Clearance and Light")]
    public static void RefineGarden()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open extended MansionScene outside Play Mode.");
        var garden = GameObject.Find("Garden and service passages");
        if (garden == null) throw new InvalidOperationException("Garden not present.");
        var chest = GameObject.Find("Rooms - provisional layout").transform.Find("Chapel/Furniture - keep central routes clear/dfk_chest_02_closed");
        if (chest != null && chest.position.x > -12.5f)
        {
            chest.position += Vector3.left * 2f;
            PrefabUtility.RecordPrefabInstancePropertyModifications(chest);
        }
        foreach (float z in new[] { -12f, 12f })
        {
            string name = "Cool garden visibility " + z;
            if (garden.transform.Find(name) != null) continue;
            LightAt(name, new Vector3(37, 5, z), garden.transform, 6, 20);
            garden.transform.Find(name).GetComponent<Light>().color = new Color(0.55f, 0.65f, 0.82f);
        }
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        Debug.Log("Garden clearance refined: chapel chest moved clear of service route; scene-local cool fill lights added.");
    }

    private static void CutFace(Transform room, Vector3 c, float yaw, float width, float? lowOffset, bool doorway)
    {
        if (room == null) throw new InvalidOperationException("Missing room for opening.");
        bool eastWest = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)) > 0.5f;
        foreach (Transform child in room)
        {
            if (!child.name.StartsWith("dfk_wall_") || !child.gameObject.activeSelf) continue;
            Bounds b = BoundsOf(child.gameObject);
            if (Mathf.Abs(eastWest ? b.center.x - c.x : b.center.z - c.z) < 0.4f) child.gameObject.SetActive(false);
        }
        var replacement = Group("Reversible opening - original wall instances retained inactive", room);
        var slots = new System.Collections.Generic.List<(float, float, float)>();
        if (doorway) slots.Add((0, 4.8f, 3f));
        if (lowOffset.HasValue) slots.Add((lowOffset.Value, 1.8f, 1.3f));
        SegmentedFace(c, yaw, width, slots.ToArray(), replacement);
    }

    private static void SegmentedFace(Vector3 c, float yaw, float width, (float offset, float width, float height)[] slots, Transform parent)
    {
        Vector3 tangent = Quaternion.Euler(0, yaw, 0) * Vector3.right;
        float cursor = -width / 2;
        foreach (var slot in slots.OrderBy(s => s.offset))
        {
            float left = slot.offset - slot.width / 2, right = slot.offset + slot.width / 2;
            if (left > cursor) Wall(c + tangent * (cursor + left) / 2, yaw, left - cursor + 0.01f, false, false, parent);
            // Keep the wall above the hole instead of drawing a wall through the opening.
            var lintel = Place(Kit + "Walls/dfk_wall_01a.prefab", c + tangent * slot.offset + Vector3.up * slot.height,
                yaw, new Vector3(slot.width, Height - slot.height, 0), parent, stoneWall);
            SolidBounds(lintel, "Opening header collision");
            cursor = right;
        }
        if (cursor < width / 2) Wall(c + tangent * (cursor + width / 2) / 2, yaw, width / 2 - cursor + 0.01f, false, false, parent);
    }

    private static void LowPassage(string name, Vector3 c, bool alongX, float length, Transform parent)
    {
        var root = Group(name, parent);
        Vector3 side = alongX ? Vector3.forward : Vector3.right;
        Vector3 dimensions = alongX ? new Vector3(length, 0, 1.8f) : new Vector3(1.8f, 0, length);
        Place(Kit + "Floors/dfk_floor_01.prefab", c, 0, dimensions, root, stone);
        Box("Service passage floor", c + Vector3.down * 0.15f, new Vector3(dimensions.x, 0.3f, dimensions.z), root);
        foreach (float sign in new[] { -1f, 1f })
        {
            var wall = Place(Kit + "Walls/dfk_wall_01a.prefab", c + side * sign * 0.96f, alongX ? 0 : 90,
                new Vector3(length, 1.3f, 0), root, stoneWall);
            SolidBounds(wall, "Low passage side collision");
        }
        var roof = Place(Kit + "Ceiling/dfk_ceiling_wood.prefab", c + Vector3.up * 1.3f, 0, dimensions, root, wood);
        Box("Low passage roof - prevents standing", c + Vector3.up * 1.4f, new Vector3(dimensions.x, 0.2f, dimensions.z + 0.1f), root);
        Group("Low entrance - C to crouch", root).position = c;
    }

    private static Material GardenMaterial(string name, Color color)
    {
        string path = Output + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")); material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", 0.1f); AssetDatabase.CreateAsset(material, path); return material;
    }

    private static GameObject Primitive(string name, PrimitiveType type, Vector3 p, Vector3 size, Material material, Transform parent)
    {
        var obj = GameObject.CreatePrimitive(type); obj.name = name; obj.transform.SetParent(parent);
        obj.transform.position = p; obj.transform.localScale = size; obj.GetComponent<Renderer>().sharedMaterial = material; return obj;
    }

    private static void Path(Vector3 c, Vector2 size, Transform parent)
    {
        Place(Kit + "Floors/dfk_floor_01.prefab", c, 0, new Vector3(size.x, 0, size.y), parent, stone);
    }

    private static void Tree(Vector3 p, Material bark, Material foliage, Transform parent)
    {
        var tree = Group("Provisional old garden tree", parent);
        Primitive("Trunk", PrimitiveType.Cylinder, p + Vector3.up * 1.8f, new Vector3(0.55f, 1.8f, 0.55f), bark, tree);
        for (int i = 0; i < 3; i++)
        {
            var crown = Primitive("Dark foliage", PrimitiveType.Sphere, p + new Vector3((i - 1) * 0.9f, 3.5f + (i % 2) * 0.6f, 0),
                new Vector3(2.8f, 2.5f, 2.6f), foliage, tree);
            crown.GetComponent<Collider>().enabled = false;
        }
    }

    private static void AddLocalPosture()
    {
        var player = GameObject.Find("Mansion Explorer");
        if (player.GetComponent<LocalCrouch>() != null) return;
        var visual = new GameObject("Explorer posture visual").transform; visual.SetParent(player.transform, false);
        visual.gameObject.AddComponent<MeshFilter>().sharedMesh = player.GetComponent<MeshFilter>().sharedMesh;
        visual.gameObject.AddComponent<MeshRenderer>().sharedMaterials = player.GetComponent<Renderer>().sharedMaterials;
        player.GetComponent<Renderer>().enabled = false;
        var pivot = new GameObject("Posture camera pivot").transform; pivot.SetParent(player.transform, false); pivot.localPosition = Vector3.up * 0.65f;
        var crouch = new SerializedObject(player.AddComponent<LocalCrouch>());
        crouch.FindProperty("inputActions").objectReferenceValue = Load<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        crouch.FindProperty("visual").objectReferenceValue = visual;
        crouch.FindProperty("cameraPivot").objectReferenceValue = pivot;
        crouch.ApplyModifiedPropertiesWithoutUndo();
        var camera = new SerializedObject(Camera.main.GetComponent<FollowCamera>());
        camera.FindProperty("posturePivot").objectReferenceValue = pivot; camera.ApplyModifiedPropertiesWithoutUndo();
    }

    [MenuItem("Tools/I Refuse to Believe/Inspect and Preserve Mansion")]
    public static void PreserveOpenScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath) throw new InvalidOperationException("Open MansionScene outside Play Mode.");
        Directory.CreateDirectory("Library/MansionSceneBackups");
        string backup = "Library/MansionSceneBackups/MansionScene-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".unity";
        if (!EditorSceneManager.SaveScene(scene, backup, true)) throw new IOException("Could not preserve the open scene.");
        var report = new StringBuilder("Saved full open scene including unsaved user additions: " + System.IO.Path.GetFullPath(backup) + "\n");
        foreach (var root in scene.GetRootGameObjects())
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) continue;
            Bounds b = renderers[0].bounds; foreach (var renderer in renderers) b.Encapsulate(renderer.bounds);
            report.AppendLine(root.name + " | center=" + b.center + " | size=" + b.size);
        }
        File.WriteAllText("Library/MansionSceneBackups/OpenSceneInspection.txt", report.ToString());
        Debug.Log(report.ToString());
    }
}
