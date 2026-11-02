using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Explicit, non-destructive monster authoring. Never saves the source mansion.</summary>
public static class MonsterSetup
{
    public const string Root = "Assets/Characters/Monster/";
    public const string Animations = Root + "MonsterAnimations/";
    public const string Prefab = "Assets/Prefabs/Characters/Monster.prefab";
    public const string Trap = "Assets/Prefabs/Characters/BearTrap.prefab";
    public const string Scene = "Assets/Scenes/MonsterTestScene.unity";
    public const string Controller = Animations + "Monster.controller";
    public static AnimationClip Clip(string file) => AssetDatabase.LoadAllAssetsAtPath(Animations + file + ".fbx")
        .OfType<AnimationClip>().First(c => !c.name.StartsWith("__preview__"));

    [MenuItem("Tools/Monster/1 Prepare Monster Resources")]
    public static void Prepare()
    {
        Guard();
        var report = new StringBuilder("Monster preparation through Unity Editor APIs\n");
        string idlePath = Animations + "Monster_Iddle.fbx";
        var idleImporter = (ModelImporter)AssetImporter.GetAtPath(idlePath);
        if (idleImporter.animationType != ModelImporterAnimationType.Human)
        {
            idleImporter.animationType = ModelImporterAnimationType.Human;
            idleImporter.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            idleImporter.SaveAndReimport();
        }
        var source = AssetDatabase.LoadAssetAtPath<GameObject>(idlePath);
        var avatar = source.GetComponent<Animator>().avatar;
        if (avatar == null || !avatar.isValid || !avatar.isHuman) throw new InvalidOperationException("Monster Idle Avatar invalid. Stop and review humanoid mapping.");
        report.AppendLine("Idle Avatar valid Humanoid: " + avatar.name);
        string[] files = { "Monster_Iddle", "Monster_Walk", "Monster_Run", "Monster_Attack", "Monster_HitReaction", "Monster_Stunn" };
        foreach (string file in files)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(Animations + file + ".fbx");
            if (file != "Monster_Iddle")
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
                importer.sourceAvatar = avatar;
                importer.humanDescription = idleImporter.humanDescription;
            }
            var clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            if (clips.Length != 1) throw new InvalidOperationException("Expected one real clip: " + file);
            bool loop = file == "Monster_Iddle" || file == "Monster_Walk" || file == "Monster_Run" || file == "Monster_Stunn";
            clips[0].loopTime = loop; clips[0].loopPose = loop;
            clips[0].lockRootRotation = true; clips[0].lockRootHeightY = true; clips[0].lockRootPositionXZ = false;
            clips[0].rotationOffset = 0; clips[0].heightOffset = 0;
            clips[0].keepOriginalPositionY = true;
            importer.clipAnimations = clips; importer.SaveAndReimport();
            var clip = Clip(file);
            if (!clip.isHumanMotion || (file != "Monster_Iddle" && importer.sourceAvatar != avatar))
                throw new InvalidOperationException("Humanoid import failed: " + file);
            report.AppendLine($"{file}: Humanoid, own Avatar, loop={loop}, duration={clip.length:0.00}, original frames retained");
        }
        Directory.CreateDirectory(Root + "Materials"); AssetDatabase.Refresh();
        var material = AssetDatabase.LoadAssetAtPath<Material>(Root + "Materials/MonsterBodyURP.mat");
        if (material == null)
        {
            string texture = Directory.GetFiles(Root + "Model", "*_BaseColor.png", SearchOption.AllDirectories).Single();
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texture.Replace('\\', '/')));
            AssetDatabase.CreateAsset(material, Root + "Materials/MonsterBodyURP.mat");
        }
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(Controller);
            string[] states = { "Idle", "Walk", "Run", "Attack", "Hit", "Stunned" };
            for (int i = 0; i < states.Length; i++)
            {
                var state = controller.layers[0].stateMachine.AddState(states[i]); state.motion = Clip(files[i]);
                state.writeDefaultValues = false;
                if (i == 0) controller.layers[0].stateMachine.defaultState = state;
            }
            EditorUtility.SetDirty(controller); AssetDatabase.SaveAssetIfDirty(controller);
        }
        if (!File.Exists(Trap)) BuildTrap();
        if (!File.Exists(Prefab)) BuildMonster(source, material, controller);
        File.WriteAllText("Logs/MonsterPreparation.txt", report.ToString());
        Debug.Log("MONSTER PREPARED. Report: Logs/MonsterPreparation.txt; source FBX geometry and survivor assets unchanged.");
    }
    private static void BuildMonster(GameObject source, Material material, RuntimeAnimatorController controller)
    {
        var root = new GameObject("Monster"); root.SetActive(false);
        try
        {
            var capsule = root.AddComponent<CapsuleCollider>(); capsule.height = 2; capsule.radius = 0.5f;
            var body = root.AddComponent<Rigidbody>(); body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate; body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            var visual = new GameObject("Monster visual").transform; visual.SetParent(root.transform, false);
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, visual);
            var animator = model.GetComponent<Animator>(); animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false; animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>();
            Bounds bounds = renderers[0].bounds; foreach (var r in renderers) { bounds.Encapsulate(r.bounds); r.sharedMaterials = r.sharedMaterials.Select(_ => material).ToArray(); }
            model.transform.localScale = Vector3.one * (1.95f / bounds.size.y);
            bounds = renderers[0].bounds; foreach (var r in renderers) bounds.Encapsulate(r.bounds);
            model.transform.position += Vector3.up * (-1 - bounds.min.y);
            var pivot = new GameObject("Camera pivot").transform; pivot.SetParent(root.transform, false); pivot.localPosition = Vector3.up * 0.65f;
            root.AddComponent<MonsterInput>();
            var status = root.AddComponent<LocalMonsterStatus>(); Set(status, "stunDurationOverride", 6f); Set(status, "ignoreRepeatedStuns", true);
            var motor = root.AddComponent<MonsterMotor>(); Set(motor, "visual", visual);
            var attack = root.AddComponent<MonsterAttack>(); Set(attack, "attackClip", Clip("Monster_Attack"));
            var abilities = root.AddComponent<MonsterAbilities>(); Set(abilities, "trapPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Trap).GetComponent<BearTrap>());
            var signal = Primitive("Portal signal", PrimitiveType.Cylinder, root.transform, new Vector3(0, -0.92f, 0), new Vector3(1.5f, 0.025f, 1.5f));
            var signalMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit")); signalMaterial.SetColor("_BaseColor", new Color(0.15f, 0.65f, 0.7f));
            AssetDatabase.CreateAsset(signalMaterial, Root + "Materials/PortalSignal.mat"); signal.GetComponent<Renderer>().sharedMaterial = signalMaterial;
            signal.GetComponent<Renderer>().enabled = false; Set(abilities, "portalSignal", signal.GetComponent<Renderer>());
            var driver = root.AddComponent<MonsterAnimationDriver>(); Set(driver, "animator", animator); Set(driver, "hitClip", Clip("Monster_HitReaction"));
            root.AddComponent<MonsterHUD>(); root.SetActive(true);
            PrefabUtility.SaveAsPrefabAsset(root, Prefab);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    private static GameObject Primitive(string name, PrimitiveType shape, Transform parent, Vector3 position, Vector3 scale)
    {
        var go = GameObject.CreatePrimitive(shape); go.name = name; go.transform.SetParent(parent, false);
        go.transform.localPosition = position; go.transform.localScale = scale;
        UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>()); return go;
    }
    private static void BuildTrap()
    {
        var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", new Color(0.18f, 0.16f, 0.14f)); material.SetFloat("_Metallic", 0.75f); material.SetFloat("_Smoothness", 0.3f);
        AssetDatabase.CreateAsset(material, Root + "Materials/TrapMetal.mat");
        var root = new GameObject("Bear Trap - primitive prototype");
        try
        {
            var trap = root.AddComponent<BearTrap>();
            var trigger = root.AddComponent<BoxCollider>(); trigger.isTrigger = true; trigger.center = new Vector3(0, 0.2f, 0); trigger.size = new Vector3(1, 0.4f, 1);
            Primitive("Metal base", PrimitiveType.Cube, root.transform, Vector3.up * 0.05f, new Vector3(0.9f, 0.08f, 0.75f));
            Primitive("Pressure mechanism", PrimitiveType.Cylinder, root.transform, Vector3.up * 0.12f, new Vector3(0.28f, 0.04f, 0.28f));
            for (int side = -1; side <= 1; side += 2)
            {
                var jaw = new GameObject(side < 0 ? "Left toothed jaw" : "Right toothed jaw").transform;
                jaw.SetParent(root.transform, false); jaw.localPosition = new Vector3(side * 0.4f, 0.13f, 0);
                Primitive("Jaw beam", PrimitiveType.Cube, jaw, Vector3.zero, new Vector3(0.08f, 0.08f, 0.8f));
                for (int i = 0; i < 6; i++)
                {
                    var tooth = Primitive("Metal tooth " + i, PrimitiveType.Cube, jaw, new Vector3(-side * 0.055f, 0.04f, -0.33f + i * 0.13f), new Vector3(0.12f, 0.1f, 0.055f));
                    tooth.transform.localRotation = Quaternion.Euler(0, 0, side * 35);
                }
                Set(trap, side < 0 ? "leftJaw" : "rightJaw", jaw);
            }
            foreach (var renderer in root.GetComponentsInChildren<Renderer>()) renderer.sharedMaterial = material;
            PrefabUtility.SaveAsPrefabAsset(root, Trap);
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    public static void Set(UnityEngine.Object target, string property, object value)
    {
        var serialized = new SerializedObject(target); var field = serialized.FindProperty(property);
        if (field == null) throw new InvalidOperationException("Missing serialized property: " + property);
        if (value is bool b) field.boolValue = b;
        else if (value is float f) field.floatValue = f;
        else if (value is int i) field.intValue = i;
        else field.objectReferenceValue = (UnityEngine.Object)value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
    private static void Guard()
    {
        if (EditorApplication.isPlaying || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Exit Play Mode and preserve unsaved scenes before setup.");
    }

    [MenuItem("Tools/Monster/2 Create Independent Mansion Test Scene")]
    public static void BuildScene()
    {
        Guard(); if (File.Exists(Scene)) throw new InvalidOperationException("MonsterTestScene exists; preserve it. No rebuild.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        if (prefab == null) throw new InvalidOperationException("Prepare monster resources first.");
        EditorSceneManager.OpenScene(MansionSceneBuilder.ScenePath);
        var scene = SceneManager.GetActiveScene();
        var survivor = UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>();
        if (survivor == null) throw new InvalidOperationException("Missing mansion player.");
        Vector3 existingSpawn = survivor.transform.position;
        // The original mansion is not saved. Only its independent copy receives the following changes.
        var monster = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        monster.transform.position = existingSpawn;
        var capsule = monster.GetComponent<CapsuleCollider>();
        survivor.gameObject.SetActive(false);
        var follow = Camera.main.GetComponent<FollowCamera>(); Set(follow, "target", monster.transform);
        Set(follow, "posturePivot", monster.transform.Find("Camera pivot")); Set(follow, "thirdPerson", true); Set(follow, "distance", 3.5f);
        var anchors = new GameObject("Monster portal destinations - physics validated").transform;
        var report = new StringBuilder("Portal positions derived from existing spawn, route checks and actual physics\n");
        Vector3[][] candidates = {
            new[] { existingSpawn - Vector3.up, MansionSceneBuilder.RoomCenter(1, 1), MansionSceneBuilder.RoomCenter(1, 0) },
            MansionUpperFloorChecks.UpperEdges().SelectMany(e => new[] {e.start, e.end}).ToArray(),
            new[] { new Vector3(30, 0, 0), new Vector3(47, 0, 10), new Vector3(27.3f, 0, -13) },
            new[] { new Vector3(-16, -5.6f, 40), new Vector3(16, -5.6f, 40), new Vector3(-16, -5.6f, 45) }
        };
        Physics.SyncTransforms();
        var abilities = new SerializedObject(monster.GetComponent<MonsterAbilities>()); var array = abilities.FindProperty("destinations"); array.arraySize = 4;
        for (int zone = 0; zone < 4; zone++)
        {
            foreach (var candidate in candidates[zone])
            {
                // Exclude the traveller while validating authoring points.
                capsule.enabled = false;
                bool valid = MonsterDestination.TryPosition(candidate, capsule, out var position);
                capsule.enabled = true;
                if (!valid) continue;
                var point = new GameObject(((MonsterDestination.Zone)zone).ToString()).AddComponent<MonsterDestination>();
                point.zone = (MonsterDestination.Zone)zone; point.transform.SetParent(anchors); point.transform.position = position - Vector3.up * (capsule.height / 2 + 0.06f);
                array.GetArrayElementAtIndex(zone).objectReferenceValue = point;
                report.AppendLine(point.zone + " floor=" + point.transform.position + " clear capsule/support validated; source existing route"); break;
            }
            if (array.GetArrayElementAtIndex(zone).objectReferenceValue == null) report.AppendLine("PENDING zone " + zone + ": place MonsterDestination manually; no safe candidate.");
        }
        abilities.ApplyModifiedPropertiesWithoutUndo();
        // A passive, real survivor target keeps the existing combat/ability architecture testable locally.
        capsule.enabled = false;
        bool targetPlaced = false;
        foreach (var candidate in new[] { MansionSceneBuilder.RoomCenter(1, 1), MansionSceneBuilder.RoomCenter(1, 0), MansionSceneBuilder.RoomCenter(0, 1) })
        {
            if (!MonsterDestination.TryPosition(candidate, survivor.GetComponent<CapsuleCollider>(), out var position) || Vector3.Distance(position, existingSpawn) < 2.5f) continue;
            survivor.transform.position = position; targetPlaced = true; break;
        }
        capsule.enabled = true;
        if (targetPlaced)
        {
            survivor.gameObject.SetActive(true);
            survivor.GetComponent<SurvivorInput>().enabled = false;
            var exploration = survivor.GetComponent<LocalExploration>() ?? survivor.gameObject.AddComponent<LocalExploration>();
            Set(exploration, "player", survivor.transform);
            foreach (string property in new[] { "key", "door", "exit" })
            {
                var holder = new GameObject("Inactive combat fixture reference - " + property);
                holder.transform.SetParent(survivor.transform, false); holder.SetActive(false);
                Set(exploration, property, holder);
            }
            var combat = survivor.GetComponent<LocalCombat>() ?? survivor.gameObject.AddComponent<LocalCombat>();
            Set(combat, "monster", monster.transform); Set(combat, "survivor", survivor.GetComponent<Rigidbody>());
            Set(combat, "movement", survivor); Set(combat, "exploration", exploration); Set(exploration, "combat", combat);
            var binding = monster.AddComponent<MonsterCombatBinding>(); Set(binding, "target", combat);
            var driver = survivor.GetComponent<SurvivorAnimationDriver>(); if (driver != null) Set(driver, "combat", combat);
            var legacyAttack = survivor.GetComponent<LocalMonsterInput>(); if (legacyAttack != null) legacyAttack.enabled = false;
            var survivorHud = survivor.GetComponent<SurvivorAbilityHUD>(); if (survivorHud != null) survivorHud.enabled = false;
            report.AppendLine("Passive Duelista target at " + survivor.transform.position + "; original mansion explorer components retained in independent scene only.");
        }
        else report.AppendLine("PENDING: no safe passive target position. Bind LocalCombat manually before melee tests.");
        EditorSceneManager.SaveScene(scene, Scene);
        Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/MonsterPortalPlacement.txt", report.ToString());
    }
}
