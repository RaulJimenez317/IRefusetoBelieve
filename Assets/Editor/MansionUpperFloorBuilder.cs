using System;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Incremental scene authoring. The original oversized sketch is retained inactive.
public static partial class MansionSceneBuilder
{
    public const float UpperFloorY = 5.6f;

    [MenuItem("Tools/I Refuse to Believe/Add Playable Upper Floor")]
    public static void AddUpperFloor()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find("Playable upper floor") != null)
            throw new InvalidOperationException("Open MansionScene outside Play Mode. Upper floor must not already exist.");
        PreserveOpenScene();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = Load<Material>(Output + "/StoneWall.mat");
        var reference = new GameObject("Original upper floor sketch - retained inactive").transform;
        foreach (var root in scene.GetRootGameObjects())
            if (Regex.IsMatch(root.name, @"^(Plane|Cube)( \(\d+\))?$")) root.transform.SetParent(reference, true);
        reference.gameObject.SetActive(false);
        var upper = new GameObject("Playable upper floor").transform;
        var rooms = Group("Upper rooms", upper);
        var galleries = Group("Upper galleries - continuous loop", upper);
        var roofs = Group("Optional upper ceilings - toggle for inspection", upper);
        // Keep the lower rooms intact; open only the existing central ceiling for the atrium.
        var oldCeilings = GameObject.Find("Ceilings - toggle for inspection").transform;
        foreach (Transform child in oldCeilings)
        {
            var collider = child.GetComponent<BoxCollider>();
            if (child.name.Contains("Central Hall") || collider != null && new Vector2(collider.bounds.center.x, collider.bounds.center.z).magnitude < 0.1f)
                child.gameObject.SetActive(false);
        }
        foreach (int z in new[] { -1, 1 })
        foreach (int x in new[] { -1, 0, 1 }) UpperRoom(x, z, rooms, roofs);
        UpperDeck("South gallery", new Vector3(0, UpperFloorY, -7), new Vector2(42, 4), galleries, wood);
        UpperDeck("North gallery", new Vector3(0, UpperFloorY, 7), new Vector2(42, 4), galleries, wood);
        UpperDeck("West gallery", new Vector3(-7, UpperFloorY, 0), new Vector2(4, 10), galleries, wood);
        UpperDeck("East gallery", new Vector3(7, UpperFloorY, 0), new Vector2(4, 10), galleries, wood);
        foreach (float z in new[] { -15f, 15f })
        foreach (float x in new[] { -7.5f, 7.5f })
        {
            UpperDeck("Side room connection", new Vector3(x, UpperFloorY, z), new Vector2(3, 3.4f), galleries, stone);
            Wall(new Vector3(x, UpperFloorY, z - 1.7f), 180, 3.04f, false, false, galleries);
            Wall(new Vector3(x, UpperFloorY, z + 1.7f), 0, 3.04f, false, false, galleries);
        }
        foreach (float z in new[] { -7f, 7f })
        foreach (float x in new[] { -21f, 21f }) Wall(new Vector3(x, UpperFloorY, z), x < 0 ? 270 : 90, 4.04f, false, true, galleries);
        foreach (float sign in new[] { -1f, 1f })
        {
            Rail(new Vector3(0, UpperFloorY, sign * 5), true, 10, galleries);
            Rail(new Vector3(sign * 5, UpperFloorY, 0), false, 10, galleries);
        }
        foreach (var p in new[] { new Vector3(0, UpperFloorY + 3, -7), new Vector3(0, UpperFloorY + 3, 7),
                     new Vector3(-7, UpperFloorY + 3, 0), new Vector3(7, UpperFloorY + 3, 0) })
            LightAt("Upper gallery warm pool", p, galleries, 5, 10);
        roofs.gameObject.SetActive(false);
        BuildUpperStairs(upper);
        AddUpperEdgeGuards();
        EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
        string validation = ValidateCurrent();
        string upperValidation = ValidateUpperFloor();
        File.WriteAllText(Output + "/UpperFloorInspection.txt",
            "Segundo piso provisional: 42 x 42 m, seis estancias de 12 x 12 m; galerías de 4 m y conexiones laterales de 3.4 m. Suelo Y=5.6 para librar las vigas existentes. Altura de paredes 3.6 m; techos opcionales agrupados e inactivos.\n" +
            "Anillo alrededor del atrio con barandillas, habitaciones con dos o más salidas, escalera principal frontal y escalera de servicio occidental. Camino inferior bajo la galería de acceso con dos entradas bajas hacia cocina.\n" +
            "Escaleras provisionales: 3.4 m de ancho, subida 5.6 m en 16 m (19.3 grados). Colisión mediante losa inclinada fina y peldaños visuales; no se cambió el controlador.\n" +
            "14 primitivas del boceto se conservan bajo Original upper floor sketch - retained inactive; copia completa previa en Library/MansionSceneBackups. La planta baja/jardín se conservan salvo aberturas de acceso y techo central del atrio.\n" +
            "Sin cambios de velocidad, salto, daño por caída, roles o reglas de victoria. Balance de persecución pendiente de prueba humana con dos jugadores.\n" + validation + "\n" + upperValidation);
        Selection.activeGameObject = upper.gameObject;
        if (SceneView.lastActiveSceneView != null)
            SceneView.lastActiveSceneView.LookAt(new Vector3(0, UpperFloorY, 0), Quaternion.Euler(55, 35, 0), 46);
        Debug.Log("UPPER FLOOR BUILT: " + validation);
    }

    [MenuItem("Tools/I Refuse to Believe/Add Upper Edge Guards")]
    public static void AddUpperEdgeGuards()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().path != ScenePath)
            throw new InvalidOperationException("Open MansionScene outside Play Mode.");
        var upper = GameObject.Find("Playable upper floor");
        if (upper == null) return;
        var kitchen = GameObject.Find("Rooms - provisional layout").transform.Find("Kitchen");
        foreach (Transform child in kitchen)
            if (child.gameObject.activeSelf && child.name == "dfk_wall_01a"
                && Mathf.Abs(BoundsOf(child.gameObject).center.z + 32.99f) < 0.2f)
            {
                Debug.Log("Preserved inactive lower route obstruction: " + child.name + ", bounds=" + BoundsOf(child.gameObject));
                child.gameObject.SetActive(false);
            }
        var existing = upper.transform.Find("Outer gallery edge guards");
        if (existing != null)
        {
            // Resize only the four newly authored edge rails; leave the 4 m gallery corners open.
            for (int i = 0; i < 4; i++)
            {
                var rail = existing.GetChild(i);
                var collision = rail.GetComponentInChildren<BoxCollider>();
                if (collision.size.x > 15 && Mathf.Approximately(rail.localScale.x, 1))
                {
                    rail.localScale = new Vector3(0.75f, 1, 1);
                    rail.localPosition = new Vector3(Mathf.Sign(collision.transform.localPosition.x) * 5.25f, 0, 0);
                }
            }
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
            ValidateUpperFloor();
            return;
        }
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        var guards = Group("Outer gallery edge guards", upper.transform);
        foreach (float z in new[] { -5f, 5f })
        foreach (float x in new[] { -15f, 15f }) Rail(new Vector3(x, UpperFloorY, z), true, 12, guards);
        foreach (float x in new[] { -9f, 9f }) Rail(new Vector3(x, UpperFloorY, 0), false, 10, guards);
        Rail(new Vector3(2.05f, UpperFloorY, -37), true, 0.7f, guards);
        Rail(new Vector3(-38, UpperFloorY, 13.75f), false, 1.1f, guards);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }

    [MenuItem("Tools/I Refuse to Believe/Validate Upper Floor")]
    public static string ValidateUpperFloor()
    {
        if (SceneManager.GetActiveScene().path != ScenePath || GameObject.Find("Playable upper floor") == null)
            throw new InvalidOperationException("Open the extended MansionScene first.");
        Physics.SyncTransforms(); int blocked = 0, total = 0, floorSamples = 0;
        foreach (var edge in MansionUpperFloorChecks.UpperEdges())
        {
            Vector3 delta = edge.end - edge.start;
            total++;
            foreach (var hit in Physics.CapsuleCastAll(edge.start + Vector3.up * 0.55f, edge.start + Vector3.up * 1.55f,
                         0.5f, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                blocked++; Debug.LogWarning("UPPER BLOCKED " + edge.name + " by " + hit.collider.name);
            }
        }
        foreach (var pair in new[] { (new Vector3(0, 0, -21), new Vector3(0, UpperFloorY, -37)),
                     (new Vector3(-22, 0, 16), new Vector3(-38, UpperFloorY, 16)) })
        for (int i = 0; i <= 16; i++)
        {
            Vector3 p = Vector3.Lerp(pair.Item1, pair.Item2, i / 16f);
            if (Physics.Raycast(p + Vector3.up * 2, Vector3.down, out var hit, 3)
                && Mathf.Abs(hit.point.y - p.y) < 0.06f) floorSamples++;
        }
        string report = $"Upper static: {total} route sweeps, blocking hits={blocked}, stair surface samples={floorSamples}/34. Runtime ascent/descent still requires Play Mode.";
        if (blocked != 0 || floorSamples != 34) Debug.LogError(report); else Debug.Log(report);
        return report;
    }

    private static void UpperRoom(int x, int z, Transform parent, Transform roofs)
    {
        string name = z < 0 ? x < 0 ? "Guest Bedroom" : x == 0 ? "Upper Landing" : "Private Lounge"
            : x < 0 ? "Private Study" : x == 0 ? "Archive" : "Store Room";
        Vector3 c = new Vector3(x * 15, UpperFloorY, z * 15);
        var room = Group(name, parent);
        UpperDeck(name + " floor", c, new Vector2(12, 12), room, x == 0 ? stone : wood);
        for (int side = 0; side < 4; side++)
        {
            bool galleryDoor = side == (z < 0 ? 0 : 2);
            bool sideDoor = x < 0 ? side == 1 : x > 0 ? side == 3 : side == 1 || side == 3;
            bool frontStair = x == 0 && z < 0 && side == 2;
            bool westStair = x < 0 && z > 0 && side == 3;
            Quaternion rotation = Quaternion.Euler(0, side * 90, 0);
            Vector3 middle = c + rotation * Vector3.forward * 6;
            if (frontStair || westStair)
            {
                // Room-local offset follows each wall's tangent.
                float offset = frontStair ? -4f : -3.4f;
                SegmentedFace(middle, side * 90, 12, new[] { (offset, 3.2f, 3f) }, room);
            }
            else if (galleryDoor || sideDoor)
            {
                Vector3 tangent = rotation * Vector3.right;
                Wall(middle - tangent * 4.2f, side * 90, 3.62f, false, false, room);
                Wall(middle + tangent * 4.2f, side * 90, 3.62f, false, false, room);
                Wall(middle, side * 90, 4.8f, true, false, room);
            }
            else
            {
                Wall(middle - rotation * Vector3.right * 3, side * 90, 6.02f, false, true, room);
                Wall(middle + rotation * Vector3.right * 3, side * 90, 6.02f, false, false, room);
            }
        }
        Roof(c, new Vector2(12, 12), roofs, name);
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
            Furniture("Assets/Room/prefabs/pillers.prefab", c + new Vector3(sx * 5.3f, 0, sz * 5.3f), 0,
                new Vector3(0.4f, 3.6f, 0.4f), room);
        if (name == "Guest Bedroom")
        {
            Furniture(Kit + "Furnitures/dfk_bed_single_02.prefab", c + new Vector3(-3.4f, 0, -3.2f), 0, new Vector3(1.6f, 1.2f, 2.6f), room);
            Furniture(Kit + "Furnitures/dfk_wardrobe_01.prefab", c + new Vector3(3.5f, 0, -3.8f), 180, new Vector3(1.8f, 2.2f, 0.7f), room);
        }
        else if (name == "Private Study" || name == "Private Lounge")
        {
            Furniture(name == "Private Study" ? Kit + "Furnitures/dfk_desk_02.prefab" : "Assets/Room/prefabs/tabel.prefab",
                c + new Vector3(-3, 0, 3), 0, new Vector3(2.2f, 0.9f, 1), room);
            Furniture(Kit + "Furnitures/dfk_chair_01.prefab", c + new Vector3(-3, 0, 1.8f), 180, new Vector3(0, 1f, 0), room);
        }
        foreach (float offset in name == "Guest Bedroom" ? new[] { 3.5f } : new[] { -3.5f, 3.5f })
            Furniture(Kit + "Furnitures/dfk_shelf_01.prefab", c + new Vector3(name == "Upper Landing" ? -3.8f : 3.8f, 0, offset), 270, new Vector3(2, 2.1f, 0.5f), room);
        Vector3 chestPosition = name == "Private Study" ? new Vector3(0, 0, 4.5f)
            : new Vector3(-3.5f, 0, name == "Guest Bedroom" ? 3.6f : -3.6f);
        Furniture(Kit + "Containers/Chests/dfk_chest_02_closed.prefab", c + chestPosition, 0,
            new Vector3(0, 0.6f, 0), room);
        LightAt(name + " warm light", c + Vector3.up * 3, room, 6, 10);
    }

    private static void UpperDeck(string name, Vector3 c, Vector2 size, Transform parent, Material material)
    {
        var deck = Group(name, parent);
        int nx = Mathf.CeilToInt(size.x / 6), nz = Mathf.CeilToInt(size.y / 6);
        Vector2 tile = new Vector2(size.x / nx, size.y / nz);
        for (int x = 0; x < nx; x++)
        for (int z = 0; z < nz; z++)
            Place(Kit + "Floors/dfk_floor_01.prefab", c + new Vector3(-size.x / 2 + (x + 0.5f) * tile.x, 0, -size.y / 2 + (z + 0.5f) * tile.y),
                0, new Vector3(tile.x, 0, tile.y), deck, material);
        Box("Deck collision", c - Vector3.up * 0.125f, new Vector3(size.x + 0.01f, 0.25f, size.y + 0.01f), deck);
    }

    private static void Rail(Vector3 c, bool alongX, float length, Transform parent)
    {
        var root = Group("Safety balustrade", parent);
        Vector3 railSize = alongX ? new Vector3(length, 1.2f, 0.16f) : new Vector3(0.16f, 1.2f, length);
        Box("Continuous safety collision", c + Vector3.up * 0.6f, railSize, root);
        foreach (float height in new[] { 0.45f, 1.1f })
        {
            Vector3 size = railSize; size.y = 0.1f;
            var beam = Primitive("Wood handrail", PrimitiveType.Cube, c + Vector3.up * height, size, wood, root);
            beam.GetComponent<Collider>().enabled = false;
        }
        Vector3 direction = alongX ? Vector3.right : Vector3.forward;
        int count = Mathf.CeilToInt(length / 2);
        for (int i = 0; i <= count; i++)
        {
            var post = Primitive("Balustrade post", PrimitiveType.Cube, c + direction * (-length / 2 + length * i / count) + Vector3.up * 0.6f,
                new Vector3(0.18f, 1.2f, 0.18f), wood, root);
            post.GetComponent<Collider>().enabled = false;
        }
    }

    private static void BuildUpperStairs(Transform upper)
    {
        var stairs = Group("Two stairs and covered lower route", upper);
        // Preserve prior facade instances and open only the two necessary access faces.
        var lowerRooms = GameObject.Find("Rooms - provisional layout").transform;
        var kitchen = lowerRooms.Find("Kitchen");
        ReplaceKitchenFront(kitchen);
        CutFace(lowerRooms.Find("Chapel"), new Vector3(-22, 0, 16), 270, 12, null, true);
        UpperDeck("Main stair ground court", new Vector3(0.5f, 0, -30.5f), new Vector2(11, 19), stairs, stone);
        UpperDeck("Service stair ground court", new Vector3(-31.3f, 0, 13.8f), new Vector2(21, 9.6f), stairs, stone);
        RampStair("Main stair", new Vector3(0, 0, -21), new Vector3(0, UpperFloorY, -37), stairs);
        RampStair("West service stair", new Vector3(-22, 0, 16), new Vector3(-38, UpperFloorY, 16), stairs);
        UpperDeck("Main upper turning landing", new Vector3(2, UpperFloorY, -38.8f), new Vector2(8, 3.6f), stairs, wood);
        UpperDeck("Main upper return gallery", new Vector3(4, UpperFloorY, -29.9f), new Vector2(3.2f, 17.8f), stairs, wood);
        UpperDeck("West upper turning landing", new Vector3(-39.8f, UpperFloorY, 13.8f), new Vector2(3.6f, 8), stairs, wood);
        UpperDeck("West upper return gallery", new Vector3(-30.4f, UpperFloorY, 11.6f), new Vector2(18.8f, 3.2f), stairs, wood);
        // Landing edges stay behind the ramp summit, preserving headroom on the ascent.
        Rail(new Vector3(2, UpperFloorY, -40.6f), true, 8, stairs);
        Rail(new Vector3(-2, UpperFloorY, -38.8f), false, 3.6f, stairs);
        Rail(new Vector3(6, UpperFloorY, -38.8f), false, 3.6f, stairs);
        Rail(new Vector3(-41.6f, UpperFloorY, 13.8f), false, 8, stairs);
        Rail(new Vector3(-39.8f, UpperFloorY, 9.8f), true, 3.6f, stairs);
        Rail(new Vector3(-39.8f, UpperFloorY, 17.8f), true, 3.6f, stairs);
        foreach (float x in new[] { 2.4f, 5.6f }) Rail(new Vector3(x, UpperFloorY, -29), false, 16, stairs);
        foreach (float z in new[] { 10f, 13.2f }) Rail(new Vector3(-29.5f, UpperFloorY, z), true, 17, stairs);
        foreach (float x in new[] { -4.4f, 5.7f })
            for (int i = 0; i < 6; i++) Wall(new Vector3(x, 0, -21 - (i + 0.5f) * 19 / 6), x < 0 ? 270 : 90, 19f / 6 + 0.02f, false, false, stairs);
        Wall(new Vector3(0.5f, 0, -40), 180, 10.2f, false, false, stairs);
        Wall(new Vector3(-41.8f, 0, 13.8f), 270, 9.62f, false, false, stairs);
        foreach (float z in new[] { 9f, 18.6f })
            for (int i = 0; i < 5; i++) Wall(new Vector3(-39.7f + i * 4.2f, 0, z), z > 10 ? 0 : 180, 4.22f, false, false, stairs);
        LightAt("Main staircase warm pool", new Vector3(0, 4, -29), stairs, 7, 12);
        LightAt("Service staircase warm pool", new Vector3(-30, 4, 16), stairs, 7, 12);
        LightAt("Covered lower route", new Vector3(4, 3, -31), stairs, 5, 10);
    }

    private static void ReplaceKitchenFront(Transform kitchen)
    {
        foreach (Transform child in kitchen)
            if (child.name.StartsWith("dfk_wall_") && child.gameObject.activeSelf && Mathf.Abs(BoundsOf(child.gameObject).center.z + 21) < 0.4f)
                child.gameObject.SetActive(false);
        var face = Group("Front stairs and two low service entrances - reversible", kitchen);
        SegmentedFace(new Vector3(0, 0, -21), 180, 10,
            new[] { (-3.5f, 1.8f, 1.3f), (0f, 4.8f, 3f), (3.5f, 1.8f, 1.3f) }, face);
    }

    private static void RampStair(string name, Vector3 start, Vector3 end, Transform parent)
    {
        var root = Group(name + " - smooth collision and visual treads", parent);
        Vector3 horizontal = end - start; horizontal.y = 0;
        float length = horizontal.magnitude;
        Vector3 direction = horizontal / length, side = Vector3.Cross(Vector3.up, direction);
        Vector3[] top = { start - side * 1.7f, start + side * 1.7f, end - side * 1.7f, end + side * 1.7f };
        var vertices = new Vector3[8];
        for (int i = 0; i < 4; i++) { vertices[i] = top[i]; vertices[i + 4] = top[i] - Vector3.up * 0.2f; }
        var mesh = new Mesh { name = name + " collision slab" };
        mesh.vertices = vertices;
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3, 4, 5, 6, 5, 7, 6,
            0, 1, 4, 1, 5, 4, 2, 6, 3, 3, 6, 7, 0, 4, 2, 2, 4, 6, 1, 3, 5, 3, 7, 5 };
        mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string path = Output + "/" + name.Replace(" ", "") + "Collision.asset";
        if (AssetDatabase.LoadAssetAtPath<Mesh>(path) != null) throw new InvalidOperationException("Preserved existing mesh: " + path);
        AssetDatabase.CreateAsset(mesh, path);
        root.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh;
        // Treads are visual only: the existing Rigidbody controller has no step-climbing logic.
        for (int i = 0; i < 32; i++)
        {
            float t = (i + 0.5f) / 32;
            Vector3 point = Vector3.Lerp(start, end, t);
            var step = Primitive("Visual wooden tread", PrimitiveType.Cube, point - Vector3.up * 0.08f,
                Mathf.Abs(direction.z) > 0.5f ? new Vector3(3.4f, 0.16f, length / 32 + 0.01f) : new Vector3(length / 32 + 0.01f, 0.16f, 3.4f), wood, root);
            step.GetComponent<Collider>().enabled = false;
        }
        // Sloped rails use the same incline as the treads, with a continuous physical barrier.
        foreach (float sign in new[] { -1f, 1f })
        {
            var rail = new GameObject("Sloped stair guard collision"); rail.transform.SetParent(root);
            rail.transform.position = (start + end) / 2 + side * sign * 1.85f + Vector3.up * 0.65f;
            rail.transform.rotation = Quaternion.LookRotation((end - start).normalized, Vector3.up);
            rail.AddComponent<BoxCollider>().size = new Vector3(0.14f, 1.3f, Vector3.Distance(start, end));
            var visual = Primitive("Sloped handrail", PrimitiveType.Cube, rail.transform.position + Vector3.up * 0.45f,
                new Vector3(0.12f, 0.12f, Vector3.Distance(start, end)), wood, root);
            visual.transform.rotation = rail.transform.rotation; visual.GetComponent<Collider>().enabled = false;
        }
    }
}
