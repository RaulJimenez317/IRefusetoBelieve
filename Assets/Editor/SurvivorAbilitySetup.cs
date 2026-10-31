using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Incremental ability wiring. No FBX, network, input or mansion architecture edits.</summary>
public static class SurvivorAbilitySetup
{
    public const string TestScene = "Assets/Scenes/SurvivorAbilitiesTestScene.unity";
    [MenuItem("Tools/Survivor Abilities/Install Local Ability Components")]
    public static void Install()
    {
        if (EditorApplication.isPlaying || Enumerable.Range(0, UnityEngine.SceneManagement.SceneManager.sceneCount).Any(i => UnityEngine.SceneManagement.SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Exit Play Mode and save your scene work first.");
        AddLayer();
        foreach (string character in new[] { "Duelista", "YoungBoy", "police" })
        {
            string path = "Assets/Prefabs/Characters/" + (character == "Duelista" ? "Survivor" : character == "police" ? "PoliceSurvivor" : "YoungBoySurvivor") + ".prefab";
            var player = PrefabUtility.LoadPrefabContents(path);
            try { Wire(player, character); PrefabUtility.SaveAsPrefabAsset(player, path); }
            finally { PrefabUtility.UnloadPrefabContents(player); }
        }
        string original = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        foreach (string path in new[] { "Assets/Scenes/GameplayTestScene.unity", "Assets/Scenes/MansionScene.unity" })
        {
            var scene = EditorSceneManager.OpenScene(path);
            Wire(UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>().gameObject, "Duelista");
            EditorSceneManager.SaveScene(scene);
            if (path.Contains("GameplayTestScene") && !System.IO.File.Exists(TestScene)) EditorSceneManager.SaveScene(scene, TestScene, true);
        }
        ConfigureTestCamera();
        EditorSceneManager.OpenScene(original);
        AssetDatabase.SaveAssets();
        Debug.Log("SURVIVOR ABILITIES INSTALLED: additive components, separate test scene, ability animation layer. No FBX import changes.");
    }
    [MenuItem("Tools/Survivor Abilities/Configure Test Scene Camera")]
    public static void ConfigureTestCamera()
    {
        if (EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Exit Play Mode and save scene work first.");
        var scene = EditorSceneManager.OpenScene(TestScene);
        var player = UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>();
        var camera = Camera.main;
        var follow = new SerializedObject(camera.GetComponent<FollowCamera>());
        follow.FindProperty("thirdPerson").boolValue = true;
        follow.FindProperty("target").objectReferenceValue = player.transform;
        follow.FindProperty("posturePivot").objectReferenceValue = new SerializedObject(player.GetComponent<LocalCrouch>()).FindProperty("cameraPivot").objectReferenceValue;
        follow.FindProperty("distance").floatValue = 3.5f;
        follow.ApplyModifiedPropertiesWithoutUndo(); camera.fieldOfView = 65f;
        EditorSceneManager.SaveScene(scene);
    }
    public static void Wire(GameObject player, string character)
    {
        var ability = player.GetComponent<SurvivorAbilities>() ?? player.AddComponent<SurvivorAbilities>();
        ability.Configure(character == "YoungBoy" ? SurvivorAbilityState.Kind.Dodge : character == "police" ? SurvivorAbilityState.Kind.Pistol : SurvivorAbilityState.Kind.Parry,
            AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(character)));
        if (!player.TryGetComponent<SurvivorDodgeMotion>(out _)) player.AddComponent<SurvivorDodgeMotion>();
        if (!player.TryGetComponent<SurvivorAbilityPresentation>(out _)) player.AddComponent<SurvivorAbilityPresentation>();
        if (!player.TryGetComponent<SurvivorAbilityHUD>(out _)) player.AddComponent<SurvivorAbilityHUD>();
        var combat = player.GetComponent<LocalCombat>();
        if (combat != null)
        {
            var monster = (Transform)new SerializedObject(combat).FindProperty("monster").objectReferenceValue;
            if (monster != null && !monster.TryGetComponent<LocalMonsterStatus>(out _)) monster.gameObject.AddComponent<LocalMonsterStatus>();
        }
    }
    private static void AddLayer()
    {
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(SurvivorAnimationSetup.ControllerPath);
        if (controller.layers.Any(l => l.name == "Abilities")) return;
        controller.AddParameter("AbilityActive", AnimatorControllerParameterType.Bool);
        controller.AddParameter("AbilityKind", AnimatorControllerParameterType.Int);
        controller.AddParameter("AbilityMoving", AnimatorControllerParameterType.Bool);
        controller.AddLayer("Abilities");
        var layers = controller.layers; layers[layers.Length - 1].defaultWeight = 0; controller.layers = layers;
        var machine = controller.layers.Last().stateMachine;
        var empty = machine.AddState("Locomotion only"); empty.writeDefaultValues = false; machine.defaultState = empty;
        var reset = machine.AddAnyStateTransition(empty); reset.hasExitTime = false; reset.duration = 0.08f; reset.canTransitionToSelf = false;
        reset.AddCondition(AnimatorConditionMode.IfNot, 0, "AbilityActive");
        string[] names = { "Parry", "Dodge", "Pistol Idle", "Pistol Run" };
        for (int i = 0; i < names.Length; i++)
        {
            var state = machine.AddState(names[i], new Vector3(250, i * 90)); state.writeDefaultValues = false;
            state.motion = SurvivorCharacterSetup.Clip(i == 0 ? "Duelista" : i == 1 ? "YoungBoy" : "police", names[i]);
            var transition = machine.AddAnyStateTransition(state); transition.hasExitTime = false; transition.duration = 0.05f; transition.canTransitionToSelf = false;
            transition.AddCondition(AnimatorConditionMode.If, 0, "AbilityActive");
            transition.AddCondition(AnimatorConditionMode.Equals, i < 2 ? i : 2, "AbilityKind");
            if (i >= 2) transition.AddCondition(i == 2 ? AnimatorConditionMode.IfNot : AnimatorConditionMode.If, 0, "AbilityMoving");
        }
        EditorUtility.SetDirty(controller);
    }

    [MenuItem("Tools/Survivor Abilities/Repair Ability Layer Default Weight")]
    public static void RepairLayerWeight()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode first.");
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(SurvivorAnimationSetup.ControllerPath);
        var layers = controller.layers;
        int index = Array.FindIndex(layers, l => l.name == "Abilities");
        if (index < 0) throw new InvalidOperationException("Missing Abilities layer.");
        layers[index].defaultWeight = 0; controller.layers = layers;
        EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(controller);
    }
}
