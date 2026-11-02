using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Animations;
using UnityEngine.Playables;

/// <summary>Incremental scale authoring and an independent local series fixture. Never saves source scenes.</summary>
public static class LocalSeriesSetup
{
    public const string ScenePath = "Assets/Scenes/LocalSeriesTestScene.unity";
    public static readonly string[] Characters = { "Duelista", "YoungBoy", "police" };
    public static string SurvivorPath(string character) => "Assets/Prefabs/Characters/" + (character == "Duelista" ? "Survivor" : character == "police" ? "PoliceSurvivor" : "YoungBoySurvivor") + ".prefab";
    public static Bounds BoundsOf(GameObject root)
    {
        var animator = root.GetComponentInChildren<Animator>(true);
        var graph = PlayableGraph.Create("Character height reference pose");
        var controller = animator.runtimeAnimatorController;
        try
        {
            if (!Application.isPlaying)
            {
                var clip = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(animator.avatar)).OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));
                animator.runtimeAnimatorController = null; animator.Rebind();
                graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
                var playable = AnimationClipPlayable.Create(graph, clip); playable.SetTime(0);
                AnimationPlayableOutput.Create(graph, "Reference", animator).SetSourcePlayable(playable); graph.Play(); graph.Evaluate(0);
            }
            return BakedBounds(root);
        }
        finally { graph.Destroy(); if (!Application.isPlaying) animator.runtimeAnimatorController = controller; }
    }
    private static Bounds BakedBounds(GameObject root)
    {
        bool first = true; var bounds = new Bounds();
        foreach (var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var mesh = new Mesh();
            try
            {
                renderer.BakeMesh(mesh, true);
                foreach (var vertex in mesh.vertices)
                {
                    var point = renderer.transform.TransformPoint(vertex);
                    if (first) { bounds = new Bounds(point, Vector3.zero); first = false; } else bounds.Encapsulate(point);
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(mesh); }
        }
        if (first) throw new InvalidOperationException("Missing skinned geometry: " + root.name);
        return bounds;
    }
    private static void Guard()
    {
        if (EditorApplication.isPlaying || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Exit Play Mode and preserve unsaved scene work first.");
    }
    [MenuItem("Tools/Local Match/1 Inspect Character Heights")]
    public static void Inspect() => Measure(false);
    [MenuItem("Tools/Local Match/2 Apply Monster Height Adjustment")]
    public static void Resize() => Measure(true);
    private static void Measure(bool apply)
    {
        Guard(); var report = new StringBuilder("Baked skinned vertex world bounds in imported reference pose; meters. Not a human visual inspection.\n");
        float reference = 0;
        foreach (var character in Characters)
        {
            var player = PrefabUtility.LoadPrefabContents(SurvivorPath(character));
            try { var bounds = BoundsOf(player); report.AppendLine(character + " height=" + bounds.size.y.ToString("0.0000") + " capsule=" + player.GetComponent<CapsuleCollider>().height); reference += bounds.size.y / 3; }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }
        var monster = PrefabUtility.LoadPrefabContents(MonsterSetup.Prefab);
        try
        {
            var before = BoundsOf(monster); float target = reference * 1.2f;
            report.AppendLine($"Monster before={before.size.y:0.0000}; survivor mean={reference:0.0000}; target={target:0.0000}");
            if (apply)
            {
                var animator = monster.GetComponentInChildren<Animator>();
                var capsule = monster.GetComponent<CapsuleCollider>(); float bottom = capsule.center.y - capsule.height / 2;
                animator.transform.localScale *= target / before.size.y;
                var afterScale = BoundsOf(monster);
                animator.transform.position += Vector3.up * (monster.transform.position.y + bottom - afterScale.min.y);
                capsule.height = Mathf.Max(target + 0.05f, capsule.radius * 2);
                capsule.center = new Vector3(capsule.center.x, bottom + capsule.height / 2, capsule.center.z);
                var pivot = monster.transform.Find("Camera pivot"); pivot.localPosition += Vector3.up * (target - before.size.y);
                PrefabUtility.RecordPrefabInstancePropertyModifications(animator.transform);
                PrefabUtility.SaveAsPrefabAsset(monster, MonsterSetup.Prefab);
                report.AppendLine($"Monster after={BoundsOf(monster).size.y:0.0000}; capsule={capsule.height:0.0000}, center={capsule.center}, floor bottom unchanged={bottom}; radius unchanged={capsule.radius}; uniform model scale={animator.transform.localScale}");
                report.AppendLine("Root scale, Avatar, controller, root motion, walk/run speeds and combat reach unchanged. Camera pivot raised; original scene files untouched.");
            }
        }
        finally { PrefabUtility.UnloadPrefabContents(monster); }
        Directory.CreateDirectory("Logs"); File.WriteAllText(apply ? "Logs/MonsterHeightAdjustment.txt" : "Logs/CharacterHeightInspection.txt", report.ToString()); Debug.Log(report);
    }
    [MenuItem("Tools/Local Match/3 Create Local Series Test Scene")]
    public static void Build()
    {
        Guard(); if (File.Exists(ScenePath)) throw new InvalidOperationException("LocalSeriesTestScene exists; preserve it.");
        var scene = EditorSceneManager.OpenScene(SurvivorAbilitySetup.TestScene);
        var combat = UnityEngine.Object.FindAnyObjectByType<LocalCombat>();
        var oldMonster = (Transform)new SerializedObject(combat).FindProperty("monster").objectReferenceValue;
        var monster = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Prefab));
        monster.transform.SetPositionAndRotation(oldMonster.position, oldMonster.rotation);
        MonsterSetup.Set(combat, "monster", monster.transform);
        var binding = monster.AddComponent<MonsterCombatBinding>(); MonsterSetup.Set(binding, "target", combat);
        UnityEngine.Object.DestroyImmediate(oldMonster.gameObject); // Only the new, unsaved scene copy.
        var legacy = combat.GetComponent<LocalMonsterInput>(); if (legacy != null) legacy.enabled = false;
        var oldHud = combat.GetComponent<CombatHUD>(); if (oldHud != null) oldHud.enabled = false;
        foreach (var hud in UnityEngine.Object.FindObjectsByType<ExplorationHUD>(FindObjectsSortMode.None)) hud.enabled = false;
        var root = new GameObject("Round template - inactive; cloned for each round");
        foreach (var child in scene.GetRootGameObjects().Where(g => g != root)) child.transform.SetParent(root.transform, true);
        var follow = root.GetComponentInChildren<FollowCamera>(); MonsterSetup.Set(follow, "thirdPerson", true); MonsterSetup.Set(follow, "distance", 3.5f);
        root.SetActive(false);
        var session = new GameObject("Local series authority").AddComponent<LocalSeriesSession>();
        MonsterSetup.Set(session, "roundTemplate", root); session.gameObject.AddComponent<SeriesHUD>();
        var menuCamera = new GameObject("Series menu background camera").AddComponent<Camera>();
        menuCamera.clearFlags = CameraClearFlags.SolidColor; menuCamera.backgroundColor = new Color(0.025f, 0.025f, 0.03f);
        menuCamera.cullingMask = 0; MonsterSetup.Set(session, "menuCamera", menuCamera);
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("Independent local series scene created. Original gameplay/monster/mansion scenes not saved. Real key/door/exit and combat retained; no network or time defeat.");
    }
}
