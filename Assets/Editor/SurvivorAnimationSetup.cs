using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Explicit, incremental setup. Never rebuilds the mansion or changes FBX importers.</summary>
public static class SurvivorAnimationSetup
{
    public const string Root = "Assets/Characters/Survivors/";
    public const string ControllerPath = Root + "Shared/Animation/SurvivorLocomotion.controller";
    private static readonly string[] States = { "Idle", "Walk", "Running", "Crouch Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run" };
    private static readonly string[] Duelist = { "Idle", "Walk", "Running", "Crouch Idle", "CrouchWalk", "Injured Idle", "Injured Walk", "Injured Run" };
    private static readonly string[] Young = { "Idle", "Walking", "Running", "Crouching Idle", "Crouch Walk", "Injured Idle", "Injured Walk", "Injured Run" };

    [MenuItem("Tools/Survivor Animation/Create Controllers and Integrate Duelist")]
    public static void Setup()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
        if (Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Save or discard your scene edits before setup; nothing was changed.");
        var originalScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ControllerPath));
            AssetDatabase.Refresh();
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            foreach (string p in new[] { "IsRunning", "IsCrouched", "IsInjured" }) controller.AddParameter(p, AnimatorControllerParameterType.Bool);
            var machine = controller.layers[0].stateMachine;
            for (int i = 0; i < States.Length; i++)
            {
                var state = machine.AddState(States[i], new Vector3(260 + i % 3 * 230, 70 + i / 3 * 120));
                state.motion = Clip("Duelista", Duelist[i]);
                state.writeDefaultValues = false;
                if (i == 0) machine.defaultState = state;
                var transition = machine.AddAnyStateTransition(state);
                transition.hasExitTime = false;
                transition.hasFixedDuration = true;
                transition.duration = 0.1f;
                transition.canTransitionToSelf = false;
                bool crouched = i == 3 || i == 4;
                bool injured = i >= 5;
                bool moving = i != 0 && i != 3 && i != 5;
                transition.AddCondition(crouched ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "IsCrouched");
                if (!crouched) transition.AddCondition(injured ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "IsInjured");
                transition.AddCondition(moving ? AnimatorConditionMode.Greater : AnimatorConditionMode.Less, 0.1f, "Speed");
                if (moving && !crouched) transition.AddCondition(i == 2 || i == 7 ? AnimatorConditionMode.If : AnimatorConditionMode.IfNot, 0, "IsRunning");
            }
        }
        CreateOverride(controller, "Duelista", "Duelista", Duelist);
        CreateOverride(controller, "YoungBoy", "YoungBoy", Young);
        CreateOverride(controller, "police", "Police", Duelist);
        AssetDatabase.SaveAssets();
        const string prefabPath = "Assets/Prefabs/Characters/Survivor.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(prefabPath);
        try { Integrate(prefab); PrefabUtility.SaveAsPrefabAsset(prefab, prefabPath); }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        foreach (string path in new[] { "Assets/Scenes/GameplayTestScene.unity", "Assets/Scenes/MansionScene.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path);
            var motor = UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>();
            if (motor == null) throw new InvalidOperationException("Missing survivor in " + path);
            Integrate(motor.gameObject);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        if (!string.IsNullOrEmpty(originalScene)) EditorSceneManager.OpenScene(originalScene);
        AssetDatabase.SaveAssets();
        Debug.Log("SURVIVOR SETUP COMPLETE: shared controller, three overrides, existing prefab and two scenes integrated. No FBX importers changed.");
    }

    private static AnimationClip Clip(string character, string name)
    {
        var clip = AssetDatabase.LoadAllAssetsAtPath(Root + character + "/Animations/" + name + ".fbx")
            .OfType<AnimationClip>().FirstOrDefault(c => !c.name.StartsWith("__preview__"));
        if (clip == null || !clip.isHumanMotion || !clip.isLooping) throw new InvalidOperationException("Invalid looping Humanoid clip: " + character + "/" + name);
        return clip;
    }

    private static void CreateOverride(AnimatorController controller, string folder, string name, string[] clips)
    {
        string path = Root + folder + "/Animations/" + name + "Locomotion.overrideController";
        if (AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path) != null) return;
        var result = new AnimatorOverrideController(controller);
        var mappings = new List<KeyValuePair<AnimationClip, AnimationClip>>();
        for (int i = 0; i < States.Length; i++) mappings.Add(new KeyValuePair<AnimationClip, AnimationClip>(Clip("Duelista", Duelist[i]), Clip(folder, clips[i])));
        result.ApplyOverrides(mappings);
        AssetDatabase.CreateAsset(result, path);
    }

    private static void Integrate(GameObject player)
    {
        if (player.GetComponent<SurvivorAnimationDriver>() != null)
        {
            ApplyMaterial(player.GetComponentInChildren<Animator>().gameObject);
            return;
        }
        var presentation = player.GetComponent<SurvivorPresentation>();
        if (presentation == null) throw new InvalidOperationException("Missing presentation on " + player.name);
        var visual = (Transform)new SerializedObject(presentation).FindProperty("visual").objectReferenceValue;
        if (visual == null)
        {
            visual = new GameObject("Survivor visual").transform;
            visual.SetParent(player.transform, false);
            var settings = new SerializedObject(presentation);
            settings.FindProperty("visual").objectReferenceValue = visual;
            settings.ApplyModifiedPropertiesWithoutUndo();
        }
        var capsule = player.GetComponent<CapsuleCollider>();
        var modelAsset = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Duelista/Animations/Idle.fbx");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(modelAsset, visual);
        model.name = "Duelista animated model";
        model.transform.localPosition = Vector3.zero;
        model.transform.localRotation = Quaternion.identity;
        model.transform.localScale = Vector3.one;
        ApplyMaterial(model);
        var animator = model.GetComponent<Animator>();
        if (animator == null || animator.avatar == null || !animator.avatar.isValid || !animator.avatar.isHuman)
            throw new InvalidOperationException("Duelista requires a valid Humanoid Avatar.");
        animator.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(Root + "Duelista/Animations/DuelistaLocomotion.overrideController");
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Bounds bounds = BoundsOf(model);
        float scale = capsule.height * 0.95f / bounds.size.y;
        model.transform.localScale = Vector3.one * scale;
        bounds = BoundsOf(model);
        model.transform.position += player.transform.up * (player.transform.TransformPoint(capsule.center - Vector3.up * capsule.height / 2).y - bounds.min.y);
        if (visual.TryGetComponent<Renderer>(out var placeholder)) placeholder.enabled = false;
        if (player.TryGetComponent<Renderer>(out var rootPlaceholder)) rootPlaceholder.enabled = false;
        var posture = player.GetComponent<LocalCrouch>();
        if (posture == null) posture = player.AddComponent<LocalCrouch>();
        var crouch = new SerializedObject(posture);
        crouch.FindProperty("scaleProvisionalVisual").boolValue = false;
        crouch.ApplyModifiedPropertiesWithoutUndo();
        var driver = new SerializedObject(player.AddComponent<SurvivorAnimationDriver>());
        driver.FindProperty("animator").objectReferenceValue = animator;
        driver.FindProperty("combat").objectReferenceValue = player.GetComponent<LocalCombat>();
        driver.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        Debug.Log($"DUELISTA INTEGRATED {player.name}: height={BoundsOf(model).size.y:F3}, scale={scale:F3}, rootMotion={animator.applyRootMotion}");
    }

    private static Bounds BoundsOf(GameObject model)
    {
        var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0) throw new InvalidOperationException("Missing skinned mesh.");
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
        return bounds;
    }

    private static void ApplyMaterial(GameObject model)
    {
        const string path = Root + "Duelista/Materials/DuelistaBodyURP.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "Duelista/Model/tripo_convert_9678ba9d-c31b-4ee8-bebf-2d4608b7d59c.fbm/tripo_node_6075606a-53ba-43d1-8a16-a6d257e9202b_BaseColor.png");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (texture == null || shader == null) throw new InvalidOperationException("Missing original Duelista color texture or URP/Lit shader.");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            AssetDatabase.Refresh();
            material = new Material(shader);
            material.SetTexture("_BaseMap", texture);
            AssetDatabase.CreateAsset(material, path);
        }
        foreach (var renderer in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++) materials[i] = material;
            renderer.sharedMaterials = materials;
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
    }
}
