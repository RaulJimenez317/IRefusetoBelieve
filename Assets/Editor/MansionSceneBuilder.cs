using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Explicit authoring only. Existing scenes, source prefabs and materials are never saved here.
public static partial class MansionSceneBuilder
{
    public const string ScenePath = "Assets/Scenes/MansionScene.unity";
    public const string Output = "Assets/Scenes/Mansion";
    private const string Kit = "Assets/Room02/DarkFantasyKit [Free]/Prefabs/";
    private const string Shared = "Assets/Scenes/MansionPrototype/";
    private const float Height = 3.6f;
    public const float Spacing = 16f;
    private const float PassageWidth = 3.8f;
    private static readonly Dictionary<Material, Material> Converted = new();
    private static readonly string[,] Names = {
        { "Study", "Library", "Chapel" },
        { "Kitchen", "Central Hall", "Rear Hall" },
        { "Lounge", "Dining Room", "Greenhouse" }
    };
    private static readonly HashSet<string> Used = new();
    private static Material wood, stone, stoneWall;

    public static Vector3 RoomCenter(int x, int z) => new((x - 1) * Spacing, 0, (z - 1) * Spacing);
    public static float RoomSize(int x, int z) => z == 1 || x == 0 && z == 2 ? 12f : 10f;

    [MenuItem("Tools/I Refuse to Believe/Build Mansion Scene")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Sal de Play Mode y conserva los cambios sin guardar antes de construir.");
        if (File.Exists(ScenePath))
        {
            throw new InvalidOperationException("MansionScene ya existe: se conserva. Usa las herramientas incrementales sobre la escena abierta.");
        }
        Directory.CreateDirectory(Output);
        AssetDatabase.Refresh();
        wood = Load<Material>(Shared + "Floor_Planks025C.mat");
        stone = Load<Material>(Shared + "Threshold_PavingStones111.mat");
        stoneWall = AssetDatabase.LoadAssetAtPath<Material>(Output + "/StoneWall.mat");
        if (stoneWall == null)
        {
            stoneWall = new Material(stone);
            stoneWall.SetColor("_BaseColor", new Color(0.55f, 0.56f, 0.58f));
            stoneWall.SetTextureScale("_BaseMap", new Vector2(2, 1));
            AssetDatabase.CreateAsset(stoneWall, Output + "/StoneWall.mat");
        }
        Used.Clear(); Converted.Clear();
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var rooms = new GameObject("Rooms - provisional layout").transform;
        var corridors = new GameObject("Corridors - twelve connections").transform;
        var ceilings = new GameObject("Ceilings - toggle for inspection").transform;
        for (int x = 0; x < 3; x++)
        for (int z = 0; z < 3; z++)
        {
            Vector3 c = RoomCenter(x, z);
            float size = RoomSize(x, z), half = size / 2;
            var room = Group(Names[x, z], rooms);
            Material floor = (x == 1 && z == 0) || (x == 0 && z == 2) || (x == 2 && z == 2) ? stone : wood;
            foreach (float dx in new[] { -size / 4, size / 4 })
            foreach (float dz in new[] { -size / 4, size / 4 })
                Place(Kit + "Floors/dfk_floor_01.prefab", c + new Vector3(dx, 0, dz), 0, new Vector3(half, 0, half), room, floor);
            Box("Floor collision", c + Vector3.down * 0.15f, new Vector3(size + 0.1f, 0.3f, size + 0.1f), room);
            Roof(c, new Vector2(size, size), ceilings, Names[x, z]);
            for (int side = 0; side < 4; side++)
            {
                bool connected = side == 0 ? z < 2 : side == 1 ? x < 2 : side == 2 ? z > 0 : x > 0;
                bool exit = x == 1 && z == 2 && side == 0;
                Vector3 normal = Quaternion.Euler(0, side * 90, 0) * Vector3.forward;
                Vector3 tangent = Quaternion.Euler(0, side * 90, 0) * Vector3.right;
                Vector3 middle = c + normal * half;
                if (connected || exit)
                {
                    float flank = (size - 4.8f) / 2;
                    Wall(middle - tangent * (2.4f + flank / 2), side * 90, flank + 0.02f, false, false, room);
                    Wall(middle + tangent * (2.4f + flank / 2), side * 90, flank + 0.02f, false, false, room);
                    Wall(middle, side * 90, 4.8f, true, false, room);
                    if (exit)
                    {
                        var door = Place(Kit + "Doors and Gates/dfk_door_01.prefab", middle, side * 90,
                            new Vector3(2.88f, 3f, 0), room);
                        SolidBounds(door, "Closed exterior door collision");
                        Place("Assets/KeysLocks/key_lock/prefab/prf_lock_01.prefab", middle + new Vector3(0, 1.3f, -0.2f),
                            0, new Vector3(0.18f, 0, 0), room);
                        Group("Future exit - no interaction", room).position = middle - normal;
                    }
                }
                else
                {
                    Wall(middle - tangent * size / 4, side * 90, half + 0.02f, false, true, room);
                    Wall(middle + tangent * size / 4, side * 90, half + 0.02f, false, false, room);
                }
            }
            Furnish(x, z, c, room);
            LightAt(Names[x, z] + " warm light", c + Vector3.up * 3.1f, rooms, 6.5f, size);
            Group("Future item or mechanism - no rules", room).position = c + new Vector3(half - 1, 0, -half + 1);
            if (x < 2) CorridorBetween(c, RoomCenter(x + 1, z), half, RoomSize(x + 1, z) / 2, true, corridors, ceilings);
            if (z < 2) CorridorBetween(c, RoomCenter(x, z + 1), half, RoomSize(x, z + 1) / 2, false, corridors, ceilings);
        }
        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.38f);
        var fill = new GameObject("Cool structural fill").AddComponent<Light>();
        fill.type = LightType.Directional; fill.color = new Color(0.62f, 0.72f, 1f); fill.intensity = 0.45f;
        fill.shadows = LightShadows.Soft; fill.transform.rotation = Quaternion.Euler(55, -25, 0);
        CreateExplorer();
        Directory.CreateDirectory(Output);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.Refresh();
        string report = ValidateCurrent();
        File.WriteAllText(Output + "/Inspection.txt",
            "Distribución provisional: filas de sur a norte: Estudio / Cocina / Salón; Biblioteca / Vestíbulo central / Comedor; Capilla / Vestíbulo trasero / Invernadero.\n" +
            "9 habitaciones: Biblioteca, Capilla, Vestíbulo central y Comedor 12 x 12 m; las otras cinco 10 x 10 m. Centros separados 16 m. Pasillos 3.8 m de ancho y 4-6 m de largo; altura 3.6 m. Huella aproximada 43 x 43 m. 12 conexiones bidireccionales, 4 bucles independientes.\n" +
            "Ruta sugerida: Vestíbulo central -> Biblioteca -> Capilla -> Vestíbulo trasero -> Invernadero -> Comedor -> Salón -> Cocina -> Estudio -> Biblioteca. Conexiones adicionales vía centro.\n" +
            "Sin sótano: no se localizaron prefabs de escaleras. Invernadero: ventanas y bancos de cultivo provisionales sin plantas. Estudio: novena habitación provisional.\n" +
            "Puerta exterior cerrada; vanos interiores abiertos sin mecánica. Llave y candado solo visuales. Sin combate, acertijos ni multijugador.\n" +
            "Techos agrupados para ocultarlos en inspección. Colisiones independientes de suelos; vanos con jambas/dintel y sin colisión en el umbral decorativo; muebles con cajas. Materiales originales intactos; copias URP existentes y nuevas copias de materiales Standard opacos seleccionados.\n" +
            "Cámara opcional: distancia 3.5 m, FOV 65, pivote 0.65 m sobre centro del jugador, pitch inicial 15°, límites -15° a 55°, esfera 0.3 m. RMB + ratón para girar, stick derecho disponible.\n" +
            report + "\nRecursos usados:\n" + string.Join("\n", Used.OrderBy(p => p)) +
            "\nPendiente: recorrido manual, calidad de encuadre en esquinas, materiales y marcos vistos de cerca, rendimiento e iluminación.\n");
        AssetDatabase.Refresh();
        Selection.activeGameObject = GameObject.Find("Mansion Explorer");
        Debug.Log("MANSION BUILD: " + report);
    }

    private static void Wall(Vector3 c, float yaw, float width, bool opening, bool window, Transform parent)
    {
        var obj = Place(Kit + "Walls/" + (opening ? "dfk_wall_01a_door" : window ? "dfk_wall_01a_window_01" : "dfk_wall_01a") + ".prefab",
            c, yaw, new Vector3(width, Height, 0), parent);
        if (parent.name == "Chapel" || parent.name == "Kitchen" || parent.name == "Greenhouse")
        {
            foreach (var renderer in obj.GetComponentsInChildren<Renderer>())
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => m.name.StartsWith("dfk_wall_a") ? stoneWall : m).ToArray();
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
            Used.Add(Output + "/StoneWall.mat");
        }
        if (opening)
        {
            // Imported decorative frame mesh includes a raised threshold that blocked all
            // 24 doorway sweeps. Preserve visuals, but model collision as jambs and lintel.
            Quaternion rotation = Quaternion.Euler(0, yaw, 0);
            Vector3 tangent = rotation * Vector3.right;
            float clear = width * 0.6f, flank = (width - clear) / 2;
            Vector3 jambSize = Mathf.Abs(tangent.x) > 0.5f ? new Vector3(flank, Height, 0.35f) : new Vector3(0.35f, Height, flank);
            foreach (float sign in new[] { -1f, 1f })
                Box("Door jamb collision", c + tangent * sign * (clear / 2 + flank / 2) + Vector3.up * Height / 2, jambSize, obj.transform);
            Vector3 lintelSize = Mathf.Abs(tangent.x) > 0.5f ? new Vector3(clear, 0.6f, 0.35f) : new Vector3(0.35f, 0.6f, clear);
            Box("Door lintel collision", c + Vector3.up * (Height - 0.3f), lintelSize, obj.transform);
        }
        else SolidBounds(obj, "Wall collision");
    }

    private static void CorridorBetween(Vector3 a, Vector3 b, float halfA, float halfB, bool eastWest, Transform parent, Transform ceilings)
    {
        Vector3 direction = (b - a).normalized;
        Vector3 c = (a + direction * halfA + b - direction * halfB) / 2;
        float length = Spacing - halfA - halfB;
        var group = Group("Passage " + c.x + ", " + c.z, parent);
        Vector3 size = eastWest ? new Vector3(length + 0.1f, 0, PassageWidth) : new Vector3(PassageWidth, 0, length + 0.1f);
        Place(Kit + "Floors/dfk_floor_01.prefab", c, 0, size, group, stone);
        Box("Passage floor", c + Vector3.down * 0.15f, new Vector3(size.x, 0.3f, size.z), group);
        if (eastWest)
        {
            Wall(c + Vector3.forward * PassageWidth / 2, 0, length + 0.12f, false, false, group);
            Wall(c - Vector3.forward * PassageWidth / 2, 180, length + 0.12f, false, false, group);
        }
        else
        {
            Wall(c + Vector3.right * PassageWidth / 2, 90, length + 0.12f, false, false, group);
            Wall(c - Vector3.right * PassageWidth / 2, 270, length + 0.12f, false, false, group);
        }
        Roof(c, new Vector2(size.x, size.z), ceilings, group.name);
        LightAt("Passage light", c + Vector3.up * 2.6f, group, 2.5f, 5f);
    }

    private static void Roof(Vector3 c, Vector2 size, Transform parent, string name)
    {
        var obj = Place(Kit + "Ceiling/dfk_ceiling_wood.prefab", c + Vector3.up * Height, 0,
            new Vector3(size.x, 0, size.y), parent, wood);
        obj.name = name + " ceiling";
        Box("Ceiling collision", c + Vector3.up * (Height + 0.06f), new Vector3(size.x, 0.12f, size.y), parent);
    }

    private static void Furnish(int x, int z, Vector3 c, Transform room)
    {
        var furniture = Group("Furniture - keep central routes clear", room);
        float edge = RoomSize(x, z) / 2 - 0.6f;
        foreach (float sx in new[] { -1f, 1f })
        foreach (float sz in new[] { -1f, 1f })
            Furniture("Assets/Room/prefabs/pillers.prefab", c + new Vector3(sx * edge, 0, sz * edge), 0,
                new Vector3(0.45f, Height, 0.45f), furniture);
        var accent = Group("Warm corner accent", room);
        LightAt("Warm accent", c + new Vector3(-edge + 0.8f, 2.6f, edge - 0.8f), accent, 3.5f, 4.5f);
        if (z == 1 || x == 0 && z == 0)
            Place(Kit + "Decoration/Textiles/dfk_carpet_black_small.prefab", c + new Vector3(0, 0.015f, 0), 0,
                new Vector3(3.2f, 0, 3.8f), furniture);
        if (x == 0 && z == 0)
        {
            Furniture(Kit + "Furnitures/dfk_desk_02.prefab", c + new Vector3(-2.8f, 0, 3f), 0,
                new Vector3(2f, 0.9f, 0.9f), furniture);
            Furniture(Kit + "Furnitures/dfk_chair_01.prefab", c + new Vector3(-2.8f, 0, 1.9f), 180,
                new Vector3(0, 0.95f, 0), furniture);
            Furniture(Kit + "Furnitures/dfk_shelf_01.prefab", c + new Vector3(edge - 0.2f, 0, 2.5f), 270,
                new Vector3(2, 2.1f, 0.45f), furniture);
            Place("Assets/Room/prefabs/book.prefab", c + new Vector3(-2.8f, 0.93f, 3f), 15,
                new Vector3(0.3f, 0.08f, 0.4f), furniture);
            Place("Assets/KeysLocks/key_lock/prefab/prf_key_01.prefab", c + new Vector3(-2.4f, 0.93f, 3f), 0,
                new Vector3(0, 0.25f, 0), furniture);
        }
        else if (x == 0 && z == 1)
        {
            foreach (float sx in new[] { -1f, 1f })
            foreach (float offset in new[] { -3f, 3f })
            {
                Furniture(Kit + "Furnitures/dfk_shelf_01.prefab", c + new Vector3(sx * (edge - 0.2f), 0, offset), sx < 0 ? 90 : 270,
                    new Vector3(2.4f, 2.3f, 0.5f), furniture);
                Place("Assets/Room/prefabs/book.prefab", c + new Vector3(sx * (edge - 0.5f), 0.8f, offset), 0,
                    new Vector3(0.3f, 0.25f, 0.3f), furniture);
            }
            Furniture(Kit + "Furnitures/dfk_desk_02.prefab", c + new Vector3(-3, 0, 3), 0,
                new Vector3(2, 0.9f, 1), furniture);
        }
        else if (x == 2 && z == 2)
        {
            foreach (float offset in new[] { -3.3f, 3.3f })
            {
                var bench = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bench.name = "Provisional planting bench - no plants"; bench.transform.SetParent(furniture);
                bench.transform.position = c + new Vector3(offset, 0.45f, 3.2f);
                bench.transform.localScale = new Vector3(1.4f, 0.9f, 0.7f);
                bench.GetComponent<Renderer>().sharedMaterial = wood;
            }
        }
        else if (x == 0 && z == 2)
        {
            Furniture("Assets/Room/prefabs/tabel.prefab", c + new Vector3(0, 0, edge - 0.5f), 0,
                new Vector3(2.8f, 0.95f, 1.1f), furniture).name = "Chapel table - no religious iconography";
            foreach (float sx in new[] { -3f, 3f })
            foreach (float sz in new[] { -2.5f, 2.5f })
                Furniture(Kit + "Furnitures/dfk_chair_01.prefab", c + new Vector3(sx, 0, sz), 180,
                    new Vector3(0, 0.95f, 0), furniture);
        }
        else if (x == 1 && z == 2)
        {
            Furniture(Kit + "Furnitures/dfk_wardrobe_01.prefab", c + new Vector3(-edge + 0.3f, 0, 2.5f), 90,
                new Vector3(1.8f, 2.3f, 0.65f), furniture);
            Furniture(Kit + "Furnitures/dfk_shelf_01.prefab", c + new Vector3(edge - 0.2f, 0, -2.5f), 270,
                new Vector3(2, 2.1f, 0.45f), furniture);
        }
        else if (!(x == 1 && z == 1))
        {
            Furniture("Assets/Room/prefabs/tabel.prefab", c + new Vector3(-3f, 0, 3f), 0,
                new Vector3(x == 2 && z == 1 ? 3f : 2f, 0.85f, 1), furniture);
            Furniture(Kit + "Furnitures/dfk_chair_01.prefab", c + new Vector3(-3f, 0, 1.9f), 180,
                new Vector3(0, 0.95f, 0), furniture);
            if (x == 2)
                Furniture(Kit + "Furnitures/dfk_chair_01.prefab", c + new Vector3(-3f, 0, 4.1f), 0,
                    new Vector3(0, 0.95f, 0), furniture);
            if (x == 1 && z == 0)
                Furniture(Kit + "Furnitures/dfk_shelf_01.prefab", c + new Vector3(edge - 0.2f, 0, 2.5f), 270,
                    new Vector3(2, 1.9f, 0.45f), furniture);
        }
        if (!(x == 2 && z == 2))
            Furniture(Kit + "Containers/Chests/dfk_chest_02_closed.prefab", c + new Vector3(edge - 0.6f, 0, -edge + 0.6f), 0,
                new Vector3(0, 0.6f, 0), furniture);
    }

    private static GameObject Furniture(string path, Vector3 c, float yaw, Vector3 size, Transform parent)
    {
        var obj = Place(path, c, yaw, size, parent);
        SolidBounds(obj, "Furniture collision"); return obj;
    }

    private static void CreateExplorer()
    {
        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Mansion Explorer"; player.transform.position = new Vector3(0, 1.05f, 0);
        player.GetComponent<Renderer>().sharedMaterial = Load<Material>("Assets/Scenes/GameplayTestFloor.mat");
        var body = player.AddComponent<Rigidbody>(); body.constraints = RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        var cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>(); cameraObject.AddComponent<AudioListener>();
        camera.fieldOfView = 65; camera.nearClipPlane = 0.1f; camera.farClipPlane = 90;
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.02f, 0.025f, 0.04f);
        cameraObject.transform.rotation = Quaternion.Euler(15, 0, 0);
        cameraObject.transform.position = player.transform.position + Vector3.up * 0.65f + cameraObject.transform.rotation * Vector3.back * 3.5f;
        var input = Load<InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        var movement = new SerializedObject(player.AddComponent<LocalPlayerMovement>());
        movement.FindProperty("inputActions").objectReferenceValue = input;
        movement.FindProperty("movementCamera").objectReferenceValue = camera;
        movement.ApplyModifiedPropertiesWithoutUndo();
        var follow = new SerializedObject(cameraObject.AddComponent<FollowCamera>());
        follow.FindProperty("target").objectReferenceValue = player.transform;
        follow.FindProperty("inputActions").objectReferenceValue = input;
        follow.FindProperty("thirdPerson").boolValue = true;
        follow.FindProperty("lookHeight").floatValue = 0.65f;
        follow.ApplyModifiedPropertiesWithoutUndo();
    }

    private static T Load<T>(string path) where T : UnityEngine.Object
    {
        var asset = AssetDatabase.LoadAssetAtPath<T>(path);
        if (asset == null) throw new InvalidOperationException("Missing asset: " + path);
        Used.Add(path); return asset;
    }

    private static GameObject Place(string path, Vector3 bottomCenter, float yaw, Vector3 dimensions, Transform parent, Material material = null)
    {
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(path));
        obj.transform.SetParent(parent); obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        obj.transform.localScale = Vector3.one;
        Bounds bounds = BoundsOf(obj);
        Vector3 scale = Vector3.one;
        if (dimensions.x > 0 && dimensions.y == 0 && dimensions.z == 0) scale *= dimensions.x / bounds.size.x;
        else if (dimensions.y > 0 && dimensions.x == 0 && dimensions.z == 0) scale *= dimensions.y / bounds.size.y;
        else
        {
            if (dimensions.x > 0) scale.x = dimensions.x / bounds.size.x;
            if (dimensions.y > 0) scale.y = dimensions.y / bounds.size.y;
            if (dimensions.z > 0) scale.z = dimensions.z / bounds.size.z;
        }
        obj.transform.localScale = scale; obj.transform.rotation = Quaternion.Euler(0, yaw, 0);
        bounds = BoundsOf(obj); obj.transform.position += bottomCenter - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        foreach (var collider in obj.GetComponentsInChildren<Collider>(true))
        {
            collider.enabled = false; PrefabUtility.RecordPrefabInstancePropertyModifications(collider);
        }
        foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(source => material != null ? material : ExistingMaterial(source)).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
        return obj;
    }

    private static Material ExistingMaterial(Material source)
    {
        if (source == null) throw new InvalidOperationException("Missing source material");
        if (source.shader.name.StartsWith("Universal Render Pipeline/")) return source;
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
        string path = Shared + source.name.Replace("/", "_") + "_URP_" + guid.Substring(0, 8) + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) { Used.Add(path); return existing; }
        if (Converted.TryGetValue(source, out var cached)) return cached;
        bool specular = source.shader.name == "Standard (Specular setup)";
        if (source.shader.name != "Standard" && !specular || source.GetFloat("_Mode") != 0)
            throw new InvalidOperationException("Unsupported source shader; preserved: " + source.name);
        path = Output + "/" + source.name.Replace("/", "_") + "_URP_" + guid.Substring(0, 8) + ".mat";
        existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing == null)
        {
            existing = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            existing.SetColor("_BaseColor", source.GetColor("_Color"));
            foreach (var pair in new[] { ("_MainTex", "_BaseMap"), ("_BumpMap", "_BumpMap"), ("_MetallicGlossMap", "_MetallicGlossMap"), ("_OcclusionMap", "_OcclusionMap"), ("_EmissionMap", "_EmissionMap") })
            {
                if (!source.HasProperty(pair.Item1)) continue;
                existing.SetTexture(pair.Item2, source.GetTexture(pair.Item1));
                existing.SetTextureScale(pair.Item2, source.GetTextureScale(pair.Item1));
                existing.SetTextureOffset(pair.Item2, source.GetTextureOffset(pair.Item1));
            }
            foreach (string property in new[] { "_Metallic", "_BumpScale", "_OcclusionStrength" })
                if (source.HasProperty(property)) existing.SetFloat(property, source.GetFloat(property));
            bool metallic = !specular && source.GetTexture("_MetallicGlossMap") != null;
            bool specularMap = specular && source.GetTexture("_SpecGlossMap") != null;
            existing.SetFloat("_Smoothness", source.GetFloat(metallic || specularMap ? "_GlossMapScale" : "_Glossiness"));
            if (specular)
            {
                existing.SetFloat("_WorkflowMode", 0);
                existing.EnableKeyword("_SPECULAR_SETUP");
                existing.SetColor("_SpecColor", source.GetColor("_SpecColor"));
                existing.SetTexture("_SpecGlossMap", source.GetTexture("_SpecGlossMap"));
                existing.SetTextureScale("_SpecGlossMap", source.GetTextureScale("_SpecGlossMap"));
                existing.SetTextureOffset("_SpecGlossMap", source.GetTextureOffset("_SpecGlossMap"));
            }
            existing.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
            if (metallic || specularMap) existing.EnableKeyword("_METALLICSPECGLOSSMAP");
            if (existing.GetTexture("_BumpMap") != null) existing.EnableKeyword("_NORMALMAP");
            if (existing.GetTexture("_OcclusionMap") != null) existing.EnableKeyword("_OCCLUSIONMAP");
            if (source.IsKeywordEnabled("_EMISSION")) existing.EnableKeyword("_EMISSION");
            AssetDatabase.CreateAsset(existing, path);
        }
        Converted[source] = existing; Used.Add(path); return existing;
    }

    private static Bounds BoundsOf(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<MeshRenderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("No mesh in " + obj.name);
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static Transform Group(string name, Transform parent)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent); return obj.transform;
    }

    private static void SolidBounds(GameObject obj, string name)
    {
        Bounds bounds = BoundsOf(obj);
        Vector3 size = bounds.size;
        size.x = Mathf.Max(size.x, 0.12f); size.z = Mathf.Max(size.z, 0.12f);
        Box(name, bounds.center, size, obj.transform);
    }

    private static void Box(string name, Vector3 center, Vector3 size, Transform parent)
    {
        // Keep world scale/rotation independent from scaled source prefab roots.
        var obj = new GameObject(name); obj.transform.position = center;
        obj.AddComponent<BoxCollider>().size = size;
        obj.transform.SetParent(parent, true);
    }

    private static void LightAt(string name, Vector3 position, Transform parent, float intensity, float range)
    {
        var light = Group(name, parent).gameObject.AddComponent<Light>();
        light.transform.position = position; light.type = LightType.Point;
        light.color = new Color(1f, 0.73f, 0.46f); light.intensity = intensity; light.range = range;
        light.shadows = LightShadows.None;
    }

    [MenuItem("Tools/I Refuse to Believe/Validate Mansion Scene")]
    public static void ValidateMenu() => Debug.Log("MANSION VALIDATION: " + ValidateCurrent());

    public static string ValidateCurrent()
    {
        var scene = SceneManager.GetActiveScene();
        if (scene.path != ScenePath) throw new InvalidOperationException("Open MansionScene first.");
        int missing = 0, blocked = 0, floors = 0;
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh == null) missing++;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                foreach (var m in r.sharedMaterials)
                    if (m == null || m.shader == null || !m.shader.isSupported) missing++;
        }
        Physics.SyncTransforms();
        var player = GameObject.Find("Mansion Explorer").transform;
        int connections = 0;
        for (int x = 0; x < 3; x++)
        for (int z = 0; z < 3; z++)
        {
            Vector3 c = RoomCenter(x, z);
            if (Physics.Raycast(c + new Vector3(1, 0.5f, 1), Vector3.down, 1)) floors++;
            foreach (Vector3 direction in new[] { Vector3.right, Vector3.forward })
            {
                if (direction.x > 0 && x == 2 || direction.z > 0 && z == 2) continue;
                connections++;
                // Same capsule envelope as the player, lifted 5 cm above the floor.
                var hits = Physics.CapsuleCastAll(c + Vector3.up * 0.55f, c + Vector3.up * 1.55f,
                    0.5f, direction, Spacing, ~0, QueryTriggerInteraction.Ignore);
                foreach (var hit in hits)
                    if (!hit.transform.IsChildOf(player)) { blocked++; Debug.LogWarning("Blocked passage: " + c + " -> " + direction + " by " + hit.collider.name); }
            }
        }
        string result = $"Missing/unsupported references={missing}; floor probes={floors}/9; passage capsule sweeps={connections}/12; blocking hits={blocked}. Static geometry checks, not a manual traversal.";
        if (missing > 0 || blocked > 0 || floors != 9) Debug.LogError(result);
        return result;
    }
}
