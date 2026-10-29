using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit, one-time scene authoring tool. Never runs in Play Mode or on import.
public static class MansionPrototypeBuilder
{
    private const string ScenePath = "Assets/Scenes/MansionPrototypeScene.unity";
    private const string Output = "Assets/Scenes/MansionPrototype";
    private const string Kit = "Assets/Room02/DarkFantasyKit [Free]/Prefabs/";
    private static readonly Dictionary<Material, Material> Materials = new();
    private static readonly StringBuilder Report = new();

    [MenuItem("Tools/I Refuse to Believe/Build Mansion Prototype")]
    public static void Build()
    {
        if (EditorApplication.isPlaying || File.Exists(ScenePath))
            throw new InvalidOperationException("No se sobrescribe una escena existente ni se construye durante Play Mode.");
        var active = SceneManager.GetActiveScene();
        bool ownPartialScene = string.IsNullOrEmpty(active.path) && active.GetRootGameObjects().Length == 2
            && active.GetRootGameObjects()[0].name == "Architecture - approximately 8 x 8 m"
            && active.GetRootGameObjects()[1].name == "Furniture and visual props";
        if (active.isDirty && !ownPartialScene)
            throw new InvalidOperationException("La escena actual tiene cambios sin guardar. Consérvalos antes de construir.");
        Directory.CreateDirectory(Output);
        AssetDatabase.Refresh();
        if (Shader.Find("Universal Render Pipeline/Lit") == null) throw new InvalidOperationException("URP/Lit no disponible.");
        Materials.Clear(); Report.Clear();
        Report.AppendLine("MansionPrototypeScene: evaluación visual local, no diseño definitivo. Sin techo para inspeccionar el interior.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var architecture = new GameObject("Architecture - approximately 8 x 8 m").transform;
        var furniture = new GameObject("Furniture and visual props").transform;
        var wood = TextureMaterial("Floor_Planks025C", "Assets/TexturasJPG/Planks025C_2K-JPG_Color.jpg");
        var stone = TextureMaterial("Threshold_PavingStones111", "Assets/TexturasJPG/PavingStones111_2K-JPG_Color.jpg");
        foreach (float x in new[] { -2f, 2f })
        foreach (float z in new[] { -2f, 2f })
        {
            var tile = Place(Kit + "Floors/dfk_floor_01.prefab", new Vector3(x, 0, z), 0, new Vector3(4, 0, 4), architecture);
            foreach (var renderer in tile.GetComponentsInChildren<MeshRenderer>()) renderer.sharedMaterial = wood;
        }
        // Separate thick floor collider avoids depending on the imported zero-thickness floor collider.
        Box("Floor collision", new Vector3(0, -0.15f, 0), new Vector3(8.2f, 0.3f, 8.2f), architecture);
        for (int side = 0; side < 4; side++)
        for (int segment = 0; segment < 2; segment++)
        {
            string prefab = side == 0 && segment == 1 ? "dfk_wall_01a_door"
                : side == 2 && segment == 0 ? "dfk_wall_01a_window_01" : "dfk_wall_01a";
            float offset = segment == 0 ? -2 : 2;
            Vector3 center = side == 0 ? new Vector3(offset, 0, 4)
                : side == 1 ? new Vector3(4, 0, offset)
                : side == 2 ? new Vector3(offset, 0, -4) : new Vector3(-4, 0, offset);
            float yaw = side == 0 ? 0 : side == 1 ? 90 : side == 2 ? 180 : 270;
            Place(Kit + "Walls/" + prefab + ".prefab", center, yaw, new Vector3(4.02f, 3, 0), architecture);
        }
        // Door leaf fitted to the actual 1.5 x 2.5 m opening stretched with its 2.5 m wall module.
        Place(Kit + "Doors and Gates/dfk_door_01.prefab", new Vector3(2, 0, 4), 0,
            new Vector3(2.4f, 2.5f, 0), architecture);
        // Perimeter safety colliders also seal the decorative window and closed door.
        Box("North collision - closed visual door", new Vector3(0, 1.5f, 4.1f), new Vector3(8.4f, 3, 0.2f), architecture);
        Box("South collision - window", new Vector3(0, 1.5f, -4.1f), new Vector3(8.4f, 3, 0.2f), architecture);
        Box("East collision", new Vector3(4.1f, 1.5f, 0), new Vector3(0.2f, 3, 8.4f), architecture);
        Box("West collision", new Vector3(-4.1f, 1.5f, 0), new Vector3(0.2f, 3, 8.4f), architecture);
        var table = Place("Assets/Room/prefabs/tabel.prefab", new Vector3(-1.7f, 0, 1.5f), 0,
            new Vector3(1.8f, 0.85f, 1), furniture);
        Place(Kit + "Furnitures/dfk_chair_01.prefab", new Vector3(-1.7f, 0, 0.4f), 180,
            new Vector3(0, 0.95f, 0), furniture);
        Place(Kit + "Furnitures/dfk_shelf_01.prefab", new Vector3(-3.3f, 0, 2.5f), 90,
            new Vector3(2, 2.1f, 0.45f), furniture);
        Place(Kit + "Containers/Chests/dfk_chest_02_closed.prefab", new Vector3(3, 0, -2.8f), 0,
            new Vector3(0, 0.6f, 0), furniture);
        Place("Assets/KeysLocks/key_lock/prefab/prf_key_01.prefab", new Vector3(-1.7f, BoundsOf(table).max.y + 0.03f, 1.5f), 0,
            new Vector3(0, 0.25f, 0), furniture);
        Place("Assets/KeysLocks/key_lock/prefab/prf_lock_01.prefab", new Vector3(2, 1.15f, 3.78f), 0,
            new Vector3(0.18f, 0, 0), furniture);
        Report.AppendLine("OMITTED: dfk_candle_03.prefab contains a missing renderer material reference. Original unchanged.");
        var threshold = GameObject.CreatePrimitive(PrimitiveType.Cube);
        threshold.name = "Stone threshold - texture sample"; threshold.transform.SetParent(architecture);
        threshold.transform.position = new Vector3(2, 0.025f, 3.8f);
        threshold.transform.localScale = new Vector3(2.4f, 0.05f, 0.4f);
        threshold.GetComponent<Renderer>().sharedMaterial = stone;

        RenderSettings.skybox = null;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.18f, 0.2f, 0.25f);
        LightAt("Warm room fill", new Vector3(0, 2.7f, 0), new Color(1f, 0.72f, 0.45f), 3f, 9);
        LightAt("Cool window light", new Vector3(-2, 2.1f, -3.4f), new Color(0.45f, 0.62f, 1f), 2f, 6);
        LightAt("Table candle fill", new Vector3(-2.2f, 1.4f, 1.6f), new Color(1f, 0.5f, 0.22f), 0.8f, 3);

        var player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Local Explorer - WASD"; player.transform.position = new Vector3(0, 1.05f, -1.5f);
        var body = player.AddComponent<Rigidbody>(); body.constraints = RigidbodyConstraints.FreezeRotation;
        body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        player.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/Scenes/GameplayTestFloor.mat");
        var cameraObject = new GameObject("Main Camera"); cameraObject.tag = "MainCamera";
        var camera = cameraObject.AddComponent<Camera>(); cameraObject.AddComponent<AudioListener>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.025f, 0.03f, 0.05f);
        camera.farClipPlane = 80; cameraObject.transform.position = player.transform.position + new Vector3(0, 8, -5);
        cameraObject.transform.LookAt(player.transform.position);
        var movement = player.AddComponent<LocalPlayerMovement>();
        var movementData = new SerializedObject(movement);
        movementData.FindProperty("inputActions").objectReferenceValue = AssetDatabase.LoadAssetAtPath<UnityEngine.InputSystem.InputActionAsset>("Assets/InputSystem_Actions.inputactions");
        movementData.FindProperty("movementCamera").objectReferenceValue = camera;
        movementData.ApplyModifiedPropertiesWithoutUndo();
        var follow = cameraObject.AddComponent<FollowCamera>(); var followData = new SerializedObject(follow);
        followData.FindProperty("target").objectReferenceValue = player.transform;
        followData.FindProperty("offset").vector3Value = new Vector3(0, 8, -5);
        followData.ApplyModifiedPropertiesWithoutUndo();
        Validate(scene);
        EditorSceneManager.SaveScene(scene, ScenePath);
        AssetDatabase.SaveAssets();
        Report.AppendLine("Puerta y ventana son visuales/cerradas. Llave y candado sin interacción. Movimiento/cámara reutilizados sin modificaciones. Sin combate.");
        Report.AppendLine("Pendiente manual: recorrer con WASD, contactos en perímetro/muebles, inspección cercana de marcos y iluminación, calidad del mapeado PBR.");
        File.WriteAllText(Output + "/Inspection.txt", Report.ToString()); AssetDatabase.Refresh();
        Selection.activeGameObject = player;
        Debug.Log("Mansion prototype created and validated: " + ScenePath);
    }

    [MenuItem("Tools/I Refuse to Believe/Finalize Mansion Prototype")]
    public static void FinalizeScene()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath) throw new InvalidOperationException("Open MansionPrototypeScene outside Play Mode.");
        var shelf = GameObject.Find("dfk_shelf_01");
        if (shelf == null) throw new InvalidOperationException("Shelf not found.");
        Bounds b = BoundsOf(shelf);
        shelf.transform.localScale = Vector3.Scale(shelf.transform.localScale, new Vector3(2f / b.size.z, 1, 0.45f / b.size.x));
        b = BoundsOf(shelf);
        shelf.transform.position += new Vector3(-3.3f, 0, 2.5f) - new Vector3(b.center.x, b.min.y, b.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(shelf.transform);
        var key = GameObject.Find("prf_key_01");
        b = BoundsOf(key); key.transform.localScale *= 0.25f / b.size.y;
        b = BoundsOf(key); key.transform.position += new Vector3(-1.7f, 0.88f, 1.5f) - new Vector3(b.center.x, b.min.y, b.center.z);
        PrefabUtility.RecordPrefabInstancePropertyModifications(key.transform);
        RenderSettings.ambientLight = new Color(0.32f, 0.34f, 0.4f);
        foreach (var root in scene.GetRootGameObjects())
        {
            var light = root.GetComponent<Light>();
            if (light == null) continue;
            light.shadows = light.name == "Warm room fill" ? LightShadows.Soft : LightShadows.None;
            light.shadowCustomResolution = 256;
            light.intensity = light.name == "Warm room fill" ? 6f : light.name == "Cool window light" ? 3f : 1.5f;
        }
        var fillObject = GameObject.Find("Soft inspection fill");
        var fill = fillObject != null ? fillObject.GetComponent<Light>() : new GameObject("Soft inspection fill").AddComponent<Light>();
        fill.type = LightType.Directional; fill.color = new Color(0.72f, 0.8f, 1f); fill.intensity = 0.65f;
        fill.shadows = LightShadows.None; fill.transform.rotation = Quaternion.Euler(55, -25, 0);
        Validate(scene);
        EditorSceneManager.SaveScene(scene);
        File.AppendAllText(Output + "/Inspection.txt", "\nFinal inspection: shelf fitted to 0.45 x 2.1 x 2 m, key height 0.25 m. Warm fill 6, cool fill 3, table fill 1.5. Only warm point light casts shadows (256 px). Soft directional inspection fill 0.65. Original assets unchanged.\n");
        AssetDatabase.Refresh();
        Debug.Log("Mansion final dimensions and local lighting saved.");
    }

    private static GameObject Place(string path, Vector3 bottomCenter, float yaw, Vector3 dimensions, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (prefab == null) throw new InvalidOperationException("Prefab no disponible: " + path);
        var obj = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        obj.transform.SetParent(parent); obj.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        obj.transform.localScale = Vector3.one;
        Bounds b = BoundsOf(obj); Vector3 scale = Vector3.one;
        if (dimensions.x > 0 && dimensions.y == 0 && dimensions.z == 0) scale = Vector3.one * dimensions.x / b.size.x;
        else if (dimensions.y > 0 && dimensions.x == 0 && dimensions.z == 0) scale = Vector3.one * dimensions.y / b.size.y;
        else
        {
            if (dimensions.x > 0) scale.x = dimensions.x / b.size.x;
            if (dimensions.y > 0) scale.y = dimensions.y / b.size.y;
            if (dimensions.z > 0) scale.z = dimensions.z / b.size.z;
        }
        obj.transform.localScale = scale; obj.transform.rotation = Quaternion.Euler(0, yaw, 0);
        b = BoundsOf(obj); obj.transform.position += bottomCenter - new Vector3(b.center.x, b.min.y, b.center.z);
        foreach (var renderer in obj.GetComponentsInChildren<Renderer>(true))
        {
            var mats = renderer.sharedMaterials;
            for (int i = 0; i < mats.Length; i++) mats[i] = ConvertMaterial(mats[i]);
            renderer.sharedMaterials = mats;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(obj.transform);
        Report.AppendLine("Prefab: " + path + " | bounds=" + BoundsOf(obj).size);
        foreach (string dependency in AssetDatabase.GetDependencies(path, true)) Report.AppendLine("  Dependency: " + dependency);
        return obj;
    }

    private static Bounds BoundsOf(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<MeshRenderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("No mesh renderer: " + obj.name);
        Bounds b = renderers[0].bounds; foreach (var renderer in renderers) b.Encapsulate(renderer.bounds); return b;
    }

    private static Material ConvertMaterial(Material source)
    {
        if (source == null) throw new InvalidOperationException("Missing material reference");
        if (source.shader.name.StartsWith("Universal Render Pipeline/")) return source;
        if (Materials.TryGetValue(source, out var cached)) return cached;
        if (source.shader.name != "Standard" || (source.HasProperty("_Mode") && source.GetFloat("_Mode") != 0))
        {
            Report.AppendLine("PENDING: preserved material " + AssetDatabase.GetAssetPath(source) + " shader=" + source.shader.name);
            return source;
        }
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = source.name + "_URP";
        foreach (var pair in new[] { ("_MainTex", "_BaseMap"), ("_BumpMap", "_BumpMap"), ("_MetallicGlossMap", "_MetallicGlossMap"), ("_OcclusionMap", "_OcclusionMap"), ("_EmissionMap", "_EmissionMap") })
        {
            if (!source.HasProperty(pair.Item1) || !material.HasProperty(pair.Item2)) continue;
            material.SetTexture(pair.Item2, source.GetTexture(pair.Item1));
            material.SetTextureScale(pair.Item2, source.GetTextureScale(pair.Item1));
            material.SetTextureOffset(pair.Item2, source.GetTextureOffset(pair.Item1));
        }
        foreach (string property in new[] { "_Metallic", "_BumpScale", "_OcclusionStrength" })
            if (source.HasProperty(property)) material.SetFloat(property, source.GetFloat(property));
        material.SetColor("_BaseColor", source.GetColor("_Color"));
        bool metallicMap = source.GetTexture("_MetallicGlossMap") != null;
        material.SetFloat("_Smoothness", source.GetFloat(metallicMap ? "_GlossMapScale" : "_Glossiness"));
        material.SetColor("_EmissionColor", source.GetColor("_EmissionColor"));
        if (material.GetTexture("_BumpMap") != null) material.EnableKeyword("_NORMALMAP");
        if (metallicMap) material.EnableKeyword("_METALLICSPECGLOSSMAP");
        if (material.GetTexture("_OcclusionMap") != null) material.EnableKeyword("_OCCLUSIONMAP");
        if (source.IsKeywordEnabled("_EMISSION")) material.EnableKeyword("_EMISSION");
        string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
        string path = Output + "/" + material.name.Replace("/", "_") + "_" + guid.Substring(0, 8) + ".mat";
        var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null)
        {
            UnityEngine.Object.DestroyImmediate(material);
            material = existing;
        }
        else AssetDatabase.CreateAsset(material, path);
        Materials.Add(source, material); Report.AppendLine("URP COPY: " + AssetDatabase.GetAssetPath(source) + " -> " + AssetDatabase.GetAssetPath(material));
        return material;
    }

    private static Material TextureMaterial(string name, string texturePath)
    {
        var existing = AssetDatabase.LoadAssetAtPath<Material>(Output + "/" + name + ".mat");
        if (existing != null) return existing;
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
        if (texture == null) throw new InvalidOperationException("Missing texture: " + texturePath);
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.name = name; material.SetTexture("_BaseMap", texture); material.SetFloat("_Smoothness", 0.15f);
        material.SetTextureScale("_BaseMap", new Vector2(2, 2));
        AssetDatabase.CreateAsset(material, Output + "/" + name + ".mat");
        Report.AppendLine("Texture sample: " + texturePath); return material;
    }

    private static void Box(string name, Vector3 position, Vector3 size, Transform parent)
    {
        var obj = new GameObject(name); obj.transform.SetParent(parent); obj.transform.position = position;
        obj.AddComponent<BoxCollider>().size = size;
    }

    private static void LightAt(string name, Vector3 position, Color color, float intensity, float range)
    {
        var light = new GameObject(name).AddComponent<Light>(); light.type = LightType.Point;
        light.transform.position = position; light.color = color; light.intensity = intensity; light.range = range;
        light.shadows = LightShadows.Soft;
    }

    private static void Validate(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        foreach (var filter in root.GetComponentsInChildren<MeshFilter>(true))
            if (filter.sharedMesh == null) throw new InvalidOperationException("Missing mesh: " + filter.name);
        Report.AppendLine("Mesh references validated in Editor. Runtime movement/collisions require Play Mode verification.");
    }
}
