using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Applies scene-local art to the existing escape layout.</summary>
public static class MansionAtmosphere
{
    private const string RootName = "Mansion atmosphere - Block 2";
    private const string ArtPath = "Assets/ModelsHome/Escape/";
    private static readonly Color Brass = new(.88f, .71f, .43f);
    private static readonly Color Copper = new(.92f, .53f, .33f);
    private static readonly Color Sage = new(.59f, .78f, .71f);
    private static readonly Color Slate = new(.63f, .72f, .87f);
    private static Material timber, metal;
    private static Mesh cube;

    [MenuItem("Tools/Quality Review/6 Apply Mansion Atmosphere and Verify")]
    public static void Apply()
    {
        ProjectQualityReview.Guard();
        var scene = EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        var template = world.transform.root;
        if (template.Find(RootName) != null) throw new InvalidOperationException("Atmosphere already applied.");
        timber = Load<Material>("Assets/ModelsHome/Aged timber.mat");
        metal = Load<Material>(ArtPath + "Industrial iron.mat");
        cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
        var root = new GameObject(RootName).transform;
        root.SetParent(template, false);
        var report = new StringBuilder();
        bool wasActive = template.gameObject.activeSelf;
        try
        {
            template.gameObject.SetActive(true);
            Physics.SyncTransforms();
            TuneLighting(template, report);
            foreach (var room in world.points.GroupBy(p => p.room))
            {
                var first = room.First();
                var second = room.Last();
                var (label, accent) = Identity(room.Key);
                Vector3 direction = second.transform.position - first.approach.position;
                direction.y = 0;
                direction.Normalize();
                Vector3 origin = second.transform.position;
                origin.y = second.approach.position.y + 1.8f;
                var wall = Physics.RaycastAll(origin, direction, 12, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                    .Where(h => h.collider.bounds.size.y > 2.2f && Mathf.Abs(h.normal.y) < .15f && h.distance > .25f)
                    .OrderBy(h => h.distance).FirstOrDefault();
                if (wall.collider != null)
                {
                    Plaque(root, wall.point + wall.normal * .025f, wall.normal, label, accent, 1.7f);
                    if (room.Key.Contains("West upper gallery") || room.Key.Contains("Private Study"))
                        MountRelief(root, wall.point + wall.normal * .03f + Vector3.up * .58f, wall.normal);
                    if (room.Key.StartsWith("Basement"))
                        AddConduit(root, wall.point + wall.normal * .08f + Vector3.up * .38f, wall.normal, accent);
                    report.AppendLine("Wall landmark: " + room.Key + " / " + wall.collider.name);
                }
                foreach (var point in room)
                {
                    Vector3 toward = point.approach.position - point.transform.position;
                    toward.y = 0;
                    if (toward.sqrMagnitude < .01f) continue;
                    toward.Normalize();
                    var bounds = point.support.bounds;
                    Vector3 face = bounds.center + toward * (Mathf.Abs(toward.x) * bounds.extents.x + Mathf.Abs(toward.z) * bounds.extents.z + .018f);
                    face.y = bounds.max.y - .11f;
                    Plaque(root, face, toward, "•", accent, .22f);
                }
            }

            foreach (var target in world.mechanisms)
            {
                if (target.kind == MansionPuzzleTarget.Kind.Door) MarkExit(root, target);
                if (target.kind == MansionPuzzleTarget.Kind.Safe || target.kind == MansionPuzzleTarget.Kind.Generator)
                {
                    string text = target.kind == MansionPuzzleTarget.Kind.Generator ? "GENERADOR" : $"CAJA  {target.index + 1}";
                    Vector3 toward = target.approach.position - target.Point;
                    toward.y = 0;
                    if (toward.sqrMagnitude > .01f)
                        Plaque(root, target.Point + Vector3.up * .58f, toward.normalized, text, Brass, .62f);
                }
            }

            AddItemContrast(world);
            if (root.GetComponentsInChildren<Collider>(true).Length != 0)
                throw new InvalidOperationException("Atmosphere must remain visual only.");
            if (world.points.Any(p => !p.IsValid()))
                throw new InvalidOperationException("A spawn support failed validation after authoring.");
        }
        finally { template.gameObject.SetActive(wasActive); }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/MansionAtmosphere.txt", report.ToString());
        ProjectQualityReview.RenderRoomsTo("Logs/QualityViewsBlock2");
        ProjectQualityReview.Audit();
        EditorApplication.ExecuteMenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks");
    }

    [MenuItem("Tools/Quality Review/7 Finish Mansion Lettering and Verify")]
    public static void FinishLettering()
    {
        ProjectQualityReview.Guard();
        var scene = EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var world = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        var root = world.transform.root.Find(RootName);
        if (root == null) throw new InvalidOperationException("Apply the atmosphere first.");
        var material = AssetDatabase.LoadAssetAtPath<Material>(ArtPath + "World lettering.mat");
        if (material == null)
        {
            material = new Material(Load<Shader>(ArtPath + "WorldLettering.shader"));
            AssetDatabase.CreateAsset(material, ArtPath + "World lettering.mat");
        }
        foreach (var text in root.GetComponentsInChildren<TextMesh>(true))
        {
            if (text.GetComponent<MansionWorldLettering>() != null) continue;
            var sign = text.transform.parent;
            var backing = sign.Find("Timber backing");
            text.transform.localPosition = new Vector3(0, 0, -.04f);
            if (backing != null && backing.localScale.x > .3f)
            {
                text.characterSize *= 1.65f;
                sign.position -= sign.forward * .075f;
            }
            text.gameObject.AddComponent<MansionWorldLettering>().Bind(material);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        ProjectQualityReview.RenderRoomsTo("Logs/QualityViewsBlock2");
        ProjectQualityReview.Audit();
        EditorApplication.ExecuteMenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks");
    }

    private static T Load<T>(string path) where T : UnityEngine.Object =>
        AssetDatabase.LoadAssetAtPath<T>(path) ?? throw new InvalidOperationException("Missing art asset: " + path);

    private static (string, Color) Identity(string room)
    {
        string name = room.Split('/').Last().Trim();
        return name switch
        {
            "West storage" => ("S1  ·  RESERVAS", Copper),
            "East storage" => ("S2  ·  TALLER", Sage),
            "Circulation" => ("S3  ·  PASO DE SERVICIO", Brass),
            "West upper gallery room - empty" => ("GALERÍA OESTE", Copper),
            "East upper gallery room - empty" => ("GALERÍA ESTE", Slate),
            "Front upper chamber - empty" => ("CÁMARA NORTE", Sage),
            "Front lower antechamber - empty" => ("ANTECÁMARA", Brass),
            "Guest Bedroom" => ("DORMITORIO", Copper),
            "Upper Landing" => ("RELLANO", Brass),
            "Private Lounge" => ("SALÓN PRIVADO", Copper),
            "Private Study" => ("ESTUDIO PRIVADO", Slate),
            "Archive" => ("ARCHIVO", Slate),
            "Store Room" => ("DEPÓSITO", Sage),
            "Study" => ("ESTUDIO", Brass),
            "Library" => ("BIBLIOTECA", Copper),
            "Chapel" => ("CAPILLA", Brass),
            "Kitchen" => ("COCINA", Sage),
            "Central Hall" => ("VESTÍBULO", Brass),
            "Rear Hall" => ("PASILLO TRASERO", Brass),
            "Lounge" => ("SALÓN", Copper),
            "Dining Room" => ("COMEDOR", Copper),
            "Greenhouse" => ("INVERNADERO", Sage),
            _ => ("PATIO", Slate)
        };
    }

    private static void TuneLighting(Transform template, StringBuilder report)
    {
        foreach (var light in template.GetComponentsInChildren<Light>(true))
        {
            var p = light.transform.position;
            Color color;
            float intensity;
            if (light.name == "Basement warm light")
            {
                color = p.x < -10 ? new Color(1f, .72f, .52f) : p.x > 10 ? new Color(.62f, .82f, .79f) : new Color(.84f, .85f, 1f);
                intensity = 8;
            }
            else if (p.y > 6 && (light.name.Contains("gallery warm") || light.name.Contains("chamber warm")
                     || light.name.StartsWith("Private") || light.name.StartsWith("Archive")))
            {
                color = p.x < -8 && p.z > -18 ? new Color(1f, .72f, .52f) : new Color(.72f, .8f, 1f);
                intensity = light.intensity * 1.18f;
            }
            else continue;
            light.color = color;
            light.intensity = intensity;
            PrefabUtility.RecordPrefabInstancePropertyModifications(light);
            report.AppendLine("Retuned existing light: " + light.name + " " + p);
        }
    }

    private static void MarkExit(Transform parent, MansionPuzzleTarget target)
    {
        var door = target.GetComponentsInChildren<Renderer>().Select(r => r.bounds).ToArray();
        if (door.Length == 0) return;
        Bounds bounds = door[0];
        foreach (var part in door.Skip(1)) bounds.Encapsulate(part);
        Vector3 toward = target.approach.position - bounds.center;
        toward.y = 0;
        toward.Normalize();
        Vector3 location = bounds.center + toward * .32f;
        location.y = bounds.max.y - .26f;
        Color accent = target.index == 0 ? Brass : Sage;
        Plaque(parent, location, toward, target.index == 0 ? "SALIDA PRINCIPAL" : "SALIDA DE SERVICIO", accent, 1.55f);
        var lamp = new GameObject("Exit reading light " + target.index).AddComponent<Light>();
        lamp.transform.SetParent(parent, false);
        lamp.transform.position = location + toward * 1.15f - Vector3.up * .25f;
        lamp.type = LightType.Point;
        lamp.color = accent;
        lamp.range = 4.4f;
        lamp.intensity = 3.5f;
        lamp.shadows = LightShadows.None;
    }

    private static Transform Plaque(Transform parent, Vector3 position, Vector3 toward, string label, Color accent, float width)
    {
        var sign = new GameObject(label).transform;
        sign.SetParent(parent, false);
        sign.SetPositionAndRotation(position, Quaternion.LookRotation(-toward, Vector3.up));
        float height = width < .3f ? .13f : .24f;
        Panel(sign, "Timber backing", Vector3.zero, new Vector3(width, height, .035f), timber);
        if (width > .3f)
        {
            Panel(sign, "Upper metal edge", new Vector3(0, height * .46f, -.021f), new Vector3(width, .012f, .009f), metal);
            Panel(sign, "Lower metal edge", new Vector3(0, -height * .46f, -.021f), new Vector3(width, .012f, .009f), metal);
        }
        var text = new GameObject("In-world lettering").AddComponent<TextMesh>();
        text.transform.SetParent(sign, false);
        text.transform.localPosition = new Vector3(0, 0, -.023f);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.GetComponent<MeshRenderer>().sharedMaterial = text.font.material;
        text.text = label;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.fontSize = 64;
        text.characterSize = Mathf.Min(.035f, width / Mathf.Max(1, label.Length) * .12f);
        text.color = accent;
        return sign;
    }

    private static void Panel(Transform parent, string name, Vector3 position, Vector3 size, Material material)
    {
        var obj = new GameObject(name);
        obj.transform.SetParent(parent, false);
        obj.transform.localPosition = position;
        obj.transform.localScale = size;
        obj.AddComponent<MeshFilter>().sharedMesh = cube;
        var renderer = obj.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private static void AddConduit(Transform root, Vector3 position, Vector3 toward, Color accent)
    {
        var sign = Plaque(root, position, toward, "—", accent, .26f);
        Panel(sign, "Iron service conduit", new Vector3(0, .12f, 0), new Vector3(1.4f, .065f, .07f), metal);
        foreach (float x in new[] { -.52f, .52f })
            Panel(sign, "Conduit clamp", new Vector3(x, .12f, -.018f), new Vector3(.08f, .1f, .085f), timber);
    }

    private static void MountRelief(Transform root, Vector3 position, Vector3 toward)
    {
        var relief = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>("Assets/ModelsHome/Decoration/Sect relief.prefab"), root);
        relief.transform.SetPositionAndRotation(position, Quaternion.LookRotation(toward, Vector3.up));
        foreach (var collider in relief.GetComponentsInChildren<Collider>(true))
            UnityEngine.Object.DestroyImmediate(collider);
    }

    private static void AddItemContrast(MansionPuzzleWorld world)
    {
        // Give the small objects a readable surface in low light. Textures and silhouettes stay intact.
        var roots = world.itemVisuals.Concat(world.mechanisms.Where(t => t.kind == MansionPuzzleTarget.Kind.Safe).Select(t => t.content));
        var copies = new System.Collections.Generic.Dictionary<Material, Material>();
        foreach (var renderer in roots.SelectMany(r => r.GetComponentsInChildren<MeshRenderer>(true)))
        {
            renderer.sharedMaterials = renderer.sharedMaterials.Select(original =>
            {
                if (original == null || !original.HasProperty("_EmissionColor") || !AssetDatabase.GetAssetPath(original).StartsWith(ArtPath))
                    return original;
                if (copies.TryGetValue(original, out var existing)) return existing;
                string path = ArtPath + "Readability - " + original.name + ".mat";
                var copy = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (copy == null)
                {
                    copy = new Material(original);
                    copy.EnableKeyword("_EMISSION");
                    copy.SetColor("_EmissionColor", original.GetColor("_BaseColor") * .13f);
                    AssetDatabase.CreateAsset(copy, path);
                }
                copies.Add(original, copy);
                return copy;
            }).ToArray();
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }
}
