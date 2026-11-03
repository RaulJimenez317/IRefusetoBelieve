using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Explicit, read-only scene audit and sequential reuse of existing Play Mode suites.</summary>
[InitializeOnLoad]
public static class ProjectQualityReview
{
    private const string Key = "ProjectQualityReview";
    private static readonly string[] Menus = {
        "Tools/Mansion Escape/2 Run Puzzle And Round Checks",
        "Tools/Local Match/4 Run Rules and Round Lifecycle Checks",
        "Tools/Monster/3 Run Monster Play Mode Checks",
        "Tools/Survivor Animation/Run Valid Hit Reaction Checks",
        "Tools/Survivor Animation/Run Final Pose and Ability Return Checks",
        "Tools/Survivor Abilities/Run All Ability Checks" };
    private static readonly string[] Reports = { "MansionEscapeChecks", "LocalSeriesChecks", "MonsterChecks", "SurvivorHitChecks", "SurvivorFinalPoseChecks", "SurvivorAbilityChecks" };
    static ProjectQualityReview()
    {
        EditorApplication.playModeStateChanged += state => {
            if (state == PlayModeStateChange.EnteredEditMode && SessionState.GetBool(Key, false))
                EditorApplication.delayCall += Next;
        };
    }
    internal static void Guard()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount).Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Exit Play Mode and preserve unsaved scenes before reviewing.");
    }
    public static string PathOf(Transform t) => t.parent == null ? t.name : PathOf(t.parent) + "/" + t.name;
    [MenuItem("Tools/Quality Review/1 Audit Existing Scenes")]
    public static void Audit()
    {
        Guard(); Directory.CreateDirectory("Logs");
        var report = new StringBuilder("Read-only Unity scene audit " + DateTime.Now.ToString("s") + "\nIncludes inactive templates; counts are not concurrent runtime costs.\n");
        var original = SceneManager.GetActiveScene();
        foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p))
        {
            var scene = SceneManager.GetSceneByPath(path); bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                var transforms = roots.SelectMany(r => r.GetComponentsInChildren<Transform>(true)).ToArray();
                var components = transforms.SelectMany(t => t.GetComponents<Component>()).Where(c => c != null).ToArray();
                int missingScripts = transforms.Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                int broken = 0;
                report.AppendLine("\nSCENE " + path + " objects=" + transforms.Length + " missing scripts=" + missingScripts);
                foreach (var c in components)
                {
                    var so = new SerializedObject(c); var p = so.GetIterator();
                    while (p.NextVisible(true))
                        if (p.propertyType == SerializedPropertyType.ObjectReference && p.objectReferenceValue == null && p.objectReferenceEntityIdValue != default)
                        { broken++; report.AppendLine("BROKEN " + PathOf(c.transform) + " " + c.GetType().Name + "." + p.propertyPath); }
                }
                report.AppendLine("Broken serialized references=" + broken);
                foreach (var b in components.OfType<BoxCollider>())
                {
                    Vector3 s = b.transform.lossyScale;
                    if (s.x < 0 || s.y < 0 || s.z < 0 || b.size.x < 0 || b.size.y < 0 || b.size.z < 0)
                        report.AppendLine($"NEGATIVE BOX {PathOf(b.transform)} enabled={b.enabled} local={b.transform.localScale} world={s} size={b.size} center={b.center} bounds={b.bounds}");
                }
                var renderers = components.OfType<Renderer>().ToArray();
                var materials = renderers.SelectMany(r => r.sharedMaterials).Where(m => m != null).Distinct().ToArray();
                foreach (var m in materials.Where(m => m.shader == null || !m.shader.isSupported || m.shader.name == "Hidden/InternalErrorShader"))
                    report.AppendLine("BAD MATERIAL " + AssetDatabase.GetAssetPath(m));
                foreach (var m in materials.Where(m => m.shader != null && !m.shader.name.Contains("Universal") && !m.shader.name.StartsWith("Hidden/") && !m.shader.name.StartsWith("Sprites/")))
                    report.AppendLine("REVIEW SHADER " + AssetDatabase.GetAssetPath(m) + " : " + m.shader.name);
                var lights = components.OfType<Light>().Where(l => l.enabled).ToArray();
                report.AppendLine($"Renderers={renderers.Length}; materials={materials.Length}; lights={lights.Length}; shadow lights={lights.Count(l=>l.shadows!=LightShadows.None)}; colliders={components.OfType<Collider>().Count()}");
                foreach (var group in components.OfType<MonoBehaviour>().GroupBy(c => (c.gameObject, c.GetType())).Where(g => g.Count() > 1))
                    report.AppendLine("DUPLICATE SCRIPT " + PathOf(group.Key.gameObject.transform) + " " + group.Key.Item2.Name);
                foreach (var a in components.OfType<Animator>())
                    report.AppendLine($"ANIMATOR {PathOf(a.transform)} avatarValid={a.avatar!=null && a.avatar.isValid} humanoid={a.isHuman} rootMotion={a.applyRootMotion} controller={AssetDatabase.GetAssetPath(a.runtimeAnimatorController)}");
                foreach (var point in components.OfType<MansionSpawnPoint>().GroupBy(p => p.room)) report.AppendLine("SPAWNS " + point.Key + "=" + point.Count());
            }
            finally { if (opened) EditorSceneManager.CloseScene(scene, true); }
        }
        SceneManager.SetActiveScene(original);
        report.AppendLine("\nAUDIO ASSETS");
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets"})) report.AppendLine(AssetDatabase.GUIDToAssetPath(guid));
        File.WriteAllText("Logs/ProjectQualityAudit.txt", report.ToString());
        Debug.Log("Read-only quality audit written to Logs/ProjectQualityAudit.txt");
    }
    [MenuItem("Tools/Quality Review/2 Run Integration Regression Suites")]
    public static void RunAll()
    {
        Guard(); Directory.CreateDirectory("Logs");
        SessionState.SetString(Key+".Scene",SceneManager.GetActiveScene().path);
        SessionState.SetInt(Key+".Index",-1); SessionState.SetBool(Key,true);
        File.WriteAllText("Logs/QualityRegression.txt", "Unity Play Mode regression run " + DateTime.Now.ToString("s") + "\nNot manual gameplay or visual validation.\n");
        Next();
    }
    private static void Next()
    {
        if (!SessionState.GetBool(Key,false)) return;
        int index=SessionState.GetInt(Key+".Index",-1);
        if(index>=0)
        {
            string path="Logs/"+Reports[index]+".txt";
            string text=File.Exists(path)?File.ReadAllText(path):"MISSING";
            int pass=text.Split('\n').Count(l=>l.StartsWith("PASS "));
            bool ok=pass>0 && !text.Contains("FAIL ") && !text.Contains("EXCEPTION") && File.GetLastWriteTimeUtc(path).Ticks>=long.Parse(SessionState.GetString(Key+".Started","0"));
            File.AppendAllText("Logs/QualityRegression.txt",$"{Reports[index]}: {pass} PASS; {(ok?"completed":"FAILED OR INCOMPLETE")}\n");
            if(!ok){SessionState.SetBool(Key,false); Debug.LogError("Quality regression stopped at "+Reports[index]);return;}
        }
        index++; SessionState.SetInt(Key+".Index",index);
        if(index>=Menus.Length)
        {
            SessionState.SetBool(Key,false);
            EditorSceneManager.OpenScene(SessionState.GetString(Key+".Scene",MansionEscapeSetup.ScenePath));
            File.AppendAllText("Logs/QualityRegression.txt","All suites completed.\n"); return;
        }
        string reportPath="Logs/"+Reports[index]+".txt";
        if(File.Exists(reportPath))File.Copy(reportPath,"Logs/"+Reports[index]+"-before-quality-review.txt",true);
        SessionState.SetString(Key+".Started",DateTime.UtcNow.Ticks.ToString());
        if(!EditorApplication.ExecuteMenuItem(Menus[index])){SessionState.SetBool(Key,false);throw new InvalidOperationException("Missing test menu "+Menus[index]);}
    }
    [MenuItem("Tools/Quality Review/3 Repair Mirrored Wall Collision")]
    public static void RepairCollision()
    {
        Guard();
        var original = SceneManager.GetActiveScene().path;
        var report = new StringBuilder("Targeted static box repair; same collider, no renderer changes.\n");
        foreach(string path in new[]{"Assets/Scenes/MansionScene.unity", "Assets/Scenes/MonsterTestScene.unity", MansionEscapeSetup.ScenePath})
        {
            var scene = EditorSceneManager.OpenScene(path);
            var box = scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<BoxCollider>(true)).SingleOrDefault(b=>
                PathOf(b.transform).EndsWith("Existing shell gaps - repaired/dfk_wall_01a (5)/Wall collision"));
            if(box==null){report.AppendLine(path+": already repaired or target absent; no edit");continue;}
            var t=box.transform; var oldParent=t.parent; int sibling=t.GetSiblingIndex();
            var localPosition=t.localPosition; var localRotation=t.localRotation; var localScale=t.localScale;
            var oldSize=box.size; var oldCenter=box.center;
            if(t.childCount!=0 || t.GetComponents<Component>().Length!=2 || box.attachedRigidbody!=null)
                throw new InvalidOperationException("Target is not an isolated static collider; leave for review.");
            var root=t.root; bool active=root.gameObject.activeSelf; root.gameObject.SetActive(true); Physics.SyncTransforms();
            var before=box.bounds; var center=t.TransformPoint(box.center); var rotation=t.rotation;
            var scale=t.lossyScale; var size=Vector3.Scale(box.size,new Vector3(Mathf.Abs(scale.x),Mathf.Abs(scale.y),Mathf.Abs(scale.z)));
            var probes=Enumerable.Range(0,26).Select(i=>center+new Vector3(i%3-1,i/3%3-1,i/9-1)*8).ToArray();
            var closest=probes.Select(box.ClosestPoint).ToArray();
            var holder=new GameObject("Validated wall collision - positive scale");
            SceneManager.MoveGameObjectToScene(holder,scene);
            // Keep the proxy inside the round template so cloning/reset owns it.
            if(!active) holder.transform.SetParent(root,true);
            bool ok=false;
            try
            {
                t.SetParent(holder.transform,false);t.SetPositionAndRotation(center,rotation);t.localScale=Vector3.one;
                box.center=Vector3.zero;box.size=size;Physics.SyncTransforms();
                float error=probes.Select((p,i)=>Vector3.Distance(box.ClosestPoint(p),closest[i])).Max();
                ok=Vector3.Distance(before.center,box.bounds.center)<.001f && Vector3.Distance(before.size,box.bounds.size)<.001f && error<.001f;
                report.AppendLine($"{path}: world scale {scale} -> {t.lossyScale}; bounds {before}; max closest-point delta={error}; {(ok?"PASS":"FAIL - restored")}");
                if(!ok)throw new InvalidOperationException("Physics volume changed; refusing repair");
            }
            finally
            {
                if(!ok){t.SetParent(oldParent,false);t.localPosition=localPosition;t.localRotation=localRotation;t.localScale=localScale;t.SetSiblingIndex(sibling);box.center=oldCenter;box.size=oldSize;UnityEngine.Object.DestroyImmediate(holder);}
                root.gameObject.SetActive(active);Physics.SyncTransforms();
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        EditorSceneManager.OpenScene(original);
        File.WriteAllText("Logs/QualityCollisionRepair.txt",report.ToString());
    }
    [MenuItem("Tools/Quality Review/4 Configure Existing Keypad Audio")]
    public static void ConfigureAudio()
    {
        Guard(); var scene=EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        string folder="Assets/Puzzles/Keypad/Sounds/";
        var click=AssetDatabase.LoadAssetAtPath<AudioClip>(folder+"sfx_keypadClick.wav");
        var accepted=AssetDatabase.LoadAssetAtPath<AudioClip>(folder+"sfx_keypadGranted.wav");
        var denied=AssetDatabase.LoadAssetAtPath<AudioClip>(folder+"sfx_keypadDeniedd.wav");
        if(click==null || accepted==null || denied==null)throw new InvalidOperationException("Missing existing keypad sounds");
        foreach(var target in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.CodeLock))
        {
            var audio=target.GetComponent<MansionKeypadAudio>();
            if(audio==null)audio=target.gameObject.AddComponent<MansionKeypadAudio>();
            audio.click=click;audio.accepted=accepted;audio.denied=denied;
            var source=target.GetComponent<AudioSource>();source.playOnAwake=false;source.loop=false;
            source.spatialBlend=1;source.volume=.25f;source.minDistance=1;source.maxDistance=8;
            source.rolloffMode=AudioRolloffMode.Linear;source.dopplerLevel=0;
            EditorUtility.SetDirty(audio);EditorUtility.SetDirty(source);
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    [MenuItem("Tools/Quality Review/5 Render Existing Rooms For Review")]
    public static void RenderRooms() => RenderRoomsTo("Logs/QualityViews");

    internal static void RenderRoomsTo(string folder, bool thirdPerson = false)
    {
        Guard();var scene=EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);
        var world=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
        var root=world.transform.root.gameObject;bool active=root.activeSelf;
        var cameraObject=new GameObject("Temporary quality render camera");var camera=cameraObject.AddComponent<Camera>();
        var source=root.GetComponentsInChildren<Camera>(true).First();camera.CopyFrom(source);camera.enabled=false;
        var texture=new RenderTexture(960,540,24);var image=new Texture2D(960,540,TextureFormat.RGB24,false);
        var avatarTransform=world.player.transform; var avatarPosition=avatarTransform.position; var avatarRotation=avatarTransform.rotation; var previous=RenderTexture.active;Directory.CreateDirectory(folder);
        var report=new StringBuilder("Rendered from existing spawn approaches, not a manual traversal.\n");
        try
        {
            root.SetActive(true);Physics.SyncTransforms();camera.targetTexture=texture;
            int index=0;
            foreach(var group in world.points.GroupBy(p=>p.room))
            {
                var point=group.First();var other=group.Last();
                camera.transform.position=point.approach.position+Vector3.up*1.65f;
                camera.transform.LookAt(other.transform.position+Vector3.up*.3f);
                if (thirdPerson)
                {
                    var avatar = world.player.transform;
                    avatar.position = point.approach.position + Vector3.up;
                    avatar.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up));
                    Physics.SyncTransforms();
                    var pivot = camera.transform.position + camera.transform.forward * .8f;
                    float distance = Physics.SphereCastAll(pivot, .24f, -camera.transform.forward, 3.5f,
                        Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(h => !h.transform.IsChildOf(avatar)).Select(h => Mathf.Max(.1f, h.distance - .08f)).DefaultIfEmpty(3.5f).Min();
                    camera.transform.position = pivot - camera.transform.forward * distance;
                }
                camera.Render();RenderTexture.active=texture;image.ReadPixels(new Rect(0,0,960,540),0,0);image.Apply();
                string path=folder+"/"+(index++).ToString("D2")+".png";File.WriteAllBytes(path,image.EncodeToPNG());
                report.AppendLine(path+" "+group.Key+" from "+camera.transform.position);
            }
        }
        finally
        {
            avatarTransform.SetPositionAndRotation(avatarPosition,avatarRotation);root.SetActive(active);RenderTexture.active=previous;camera.targetTexture=null;
            UnityEngine.Object.DestroyImmediate(cameraObject);UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(image);
        }
        File.WriteAllText(folder+"/Index.txt",report.ToString());
    }
}
