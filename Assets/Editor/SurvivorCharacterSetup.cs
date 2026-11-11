using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Creates missing character prefabs; never changes scenes or FBX importers.</summary>
public static class SurvivorCharacterSetup
{
    public const string Root = "Assets/Characters/Survivors/";
    public static string SetPath(string character) => Root + character + "/Animations/" + character + "AnimationSet.asset";

    public static AnimationClip Clip(string character, string clip) => AssetDatabase.LoadAllAssetsAtPath(
        Root + character + "/Animations/" + clip + ".fbx").OfType<AnimationClip>()
        .FirstOrDefault(c => !c.name.StartsWith("__preview__"))
        ?? throw new InvalidOperationException("Missing animation: " + character + "/" + clip);

    [MenuItem("Tools/Survivor Animation/Prepare YoungBoy and Police Prefabs")]
    public static void Prepare()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
        PrepareSet("Duelista", "Duelista", "HitReaction", "Parry", null);
        PrepareSet("YoungBoy", "YoungBoy", "Hit", "Dodge", null);
        PrepareSet("police", "Police", "Hit", "Pistol Idle", "Pistol Run");
        foreach (var character in new[] { "YoungBoy", "police" })
        {
            string path = "Assets/Prefabs/Characters/" + (character == "police" ? "Police" : character) + "Survivor.prefab";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) != null) continue;
            var player = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Characters/Survivor.prefab");
            try
            {
                ApplyVisual(player, character);
                player.name = character == "police" ? "Police Survivor" : "YoungBoy Survivor";
                PrefabUtility.SaveAsPrefabAsset(player, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("SURVIVOR CHARACTERS PREPARED: two prefabs, three reference sets. Existing scenes, controllers and FBX unchanged.");
    }

    private static void PrepareSet(string character, string controllerName, string hit, string special, string specialRun)
    {
        if (AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SetPath(character)) != null) return;
        var set = ScriptableObject.CreateInstance<SurvivorAnimationSet>();
        set.model = AssetDatabase.LoadAssetAtPath<GameObject>(Root + character + "/Animations/Idle.fbx");
        var avatar = set.model != null ? set.model.GetComponent<Animator>()?.avatar : null;
        if (avatar == null || !avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Invalid Avatar: " + character);
        set.locomotion = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Root + character + "/Animations/" + controllerName + "Locomotion.overrideController");
        if (set.locomotion == null) throw new InvalidOperationException("Missing controller: " + character);
        set.hit = Clip(character, hit); set.death = Clip(character, "Death");
        set.special = Clip(character, special);
        set.specialRun = specialRun == null ? null : Clip(character, specialRun);
        string materialPath = Root + character + "/Materials/" + (character == "police" ? "Police" : character) + "BodyURP.mat";
        set.bodyMaterial = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if (set.bodyMaterial == null)
        {
            var textures = Directory.GetFiles(Root + character + "/Model", "*_BaseColor.png", SearchOption.AllDirectories);
            if (textures.Length != 1) throw new InvalidOperationException("Expected one original body texture: " + character);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP/Lit unavailable.");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(textures[0].Replace('\\', '/'));
            if (texture == null) throw new InvalidOperationException("Missing base color: " + character);
            Directory.CreateDirectory(Path.GetDirectoryName(materialPath)); AssetDatabase.Refresh();
            set.bodyMaterial = new Material(shader);
            set.bodyMaterial.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(set.bodyMaterial, materialPath);
        }
        AssetDatabase.CreateAsset(set, SetPath(character));
    }

    // Also used on temporary Play Mode instances; no changes are saved to the scene.
    public static void ApplyVisual(GameObject player, string character)
    {
        var set = AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SetPath(character));
        if (set == null) throw new InvalidOperationException("Prepare character prefabs first: " + character);
        var driver = new SerializedObject(player.GetComponent<SurvivorAnimationDriver>());
        var old = (Animator)driver.FindProperty("animator").objectReferenceValue;
        if (old == null) throw new InvalidOperationException("Missing existing visual Animator.");
        var parent = old.transform.parent;
        var model = (GameObject)PrefabUtility.InstantiatePrefab(set.model, parent);
        model.name = character + " animated model";
        model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        model.transform.localScale = Vector3.one;
        var animator = model.GetComponent<Animator>();
        animator.runtimeAnimatorController = set.locomotion;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            renderer.sharedMaterials = renderer.sharedMaterials.Select(_ => set.bodyMaterial).ToArray();
        set.ApplyFace(animator);
        var capsule = player.GetComponent<CapsuleCollider>();
        var bounds = BoundsOf(model);
        if (bounds.size.y < 0.01f) throw new InvalidOperationException("Invalid model height: " + character);
        model.transform.localScale = Vector3.one * (capsule.height * 0.95f / bounds.size.y);
        bounds = BoundsOf(model);
        float bottom = player.transform.TransformPoint(capsule.center - Vector3.up * capsule.height / 2).y;
        model.transform.position += Vector3.up * (bottom - bounds.min.y);
        driver.FindProperty("animator").objectReferenceValue = animator;
        driver.ApplyModifiedPropertiesWithoutUndo();
        UnityEngine.Object.DestroyImmediate(old.gameObject);
        player.GetComponent<SurvivorAbilities>()?.Configure(character == "YoungBoy" ? SurvivorAbilityState.Kind.Dodge : character == "police" ? SurvivorAbilityState.Kind.Pistol : SurvivorAbilityState.Kind.Parry, set);
        foreach (var component in model.GetComponentsInChildren<Component>())
            if (component != null) PrefabUtility.RecordPrefabInstancePropertyModifications(component);
    }

    private static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("Missing skinned mesh.");
        var bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    [MenuItem("Tools/Survivor Animation/Validate Character Prefabs")]
    public static void ValidatePrefabs()
    {
        var report = new System.Text.StringBuilder("Unity asset validation; no manual visual assertions.\n");
        foreach (var character in new[] { "YoungBoy", "police" })
        {
            string path = "Assets/Prefabs/Characters/" + (character == "police" ? "Police" : character) + "Survivor.prefab";
            var player = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var set = AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SetPath(character));
                var animator = player.GetComponentInChildren<Animator>();
                var driver = new SerializedObject(player.GetComponent<SurvivorAnimationDriver>());
                var capsule = player.GetComponent<CapsuleCollider>();
                var body = player.GetComponent<Rigidbody>();
                bool valid = set != null && animator != null && animator.avatar.isHuman && animator.avatar.isValid
                    && animator.avatar == set.model.GetComponent<Animator>().avatar && animator.runtimeAnimatorController == set.locomotion
                    && !animator.applyRootMotion && driver.FindProperty("animator").objectReferenceValue == animator
                    && body != null && !body.isKinematic && capsule != null && !capsule.isTrigger && capsule.height == 2f && capsule.radius == 0.5f
                    && !new SerializedObject(player.GetComponent<LocalCrouch>()).FindProperty("scaleProvisionalVisual").boolValue
                    && player.GetComponentsInChildren<Transform>(true).All(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0)
                    && animator.GetComponentsInChildren<SkinnedMeshRenderer>().All(r => r.sharedMesh != null && r.sharedMaterials.All(m => m == set.PresentationMaterial))
                    && set.locomotion.overridesCount >= 8;
                report.AppendLine($"{(valid ? "PASS" : "FAIL")} {character}: prefab own model/avatar/controller/material, driver reference, inherited physics, no missing scripts, eight overrides");
            }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText("Logs/SurvivorCharacterAssets.txt", report.ToString());
        Debug.Log(report);
    }
}
