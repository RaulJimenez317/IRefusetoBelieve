using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GameplayPolishSetup
{
    [MenuItem("Tools/Gameplay Polish/1 Audit Existing Safes")]
    public static void Audit()
    {
        if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene edits before audit");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        var root=(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue;
        bool active=root.activeSelf;var log=new StringBuilder();
        try
        {
            root.SetActive(true);Physics.SyncTransforms();
            var world=root.GetComponentInChildren<MansionPuzzleWorld>();
            foreach(var safe in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Safe))
            {
                log.AppendLine($"SAFE {safe.name} world={safe.transform.position:F3} scale={safe.transform.lossyScale:F3} approach={safe.approach.position:F3} interaction={safe.Point:F3}");
                foreach(var t in safe.GetComponentsInChildren<Transform>(true))log.AppendLine($"  {t.name}: local={t.localPosition:F3} scale={t.localScale:F3} rotation={t.localEulerAngles:F3}");
                foreach(var c in safe.GetComponentsInChildren<Collider>(true))log.AppendLine($"  COLLIDER {c.name} enabled={c.enabled} bounds={c.bounds}");
                safe.content.SetActive(true);Physics.SyncTransforms();
                var key=safe.content.GetComponent<MansionPuzzleTarget>();
                foreach(var r in key.GetComponentsInChildren<Renderer>())log.AppendLine("  KEY BOUNDS "+r.bounds);
                foreach(var offset in new[]{Vector3.zero,Vector3.left*.4f,Vector3.right*.4f,Vector3.forward*.4f,Vector3.back*.4f})
                {
                    Vector3 origin=safe.approach.position+Vector3.up*1.3f+offset;
                    var hits=Physics.RaycastAll(origin,(key.Point-origin).normalized,Vector3.Distance(origin,key.Point),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!MansionWalkability.Actor(h.collider)&&!h.transform.IsChildOf(key.transform));
                    log.AppendLine($"  KEY LOS {offset}: "+string.Join(",",hits.Select(h=>h.collider.name+"@"+h.point.ToString("F3"))));
                }
                safe.content.SetActive(false);
            }
            log.AppendLine("POINTS "+world.points.Length+" MECHANISMS "+world.mechanisms.Length);
            var note=world.itemVisuals[(int)MansionPuzzleState.Item.CodeNote];log.AppendLine("NOTE VISUAL "+AssetDatabase.GetAssetPath(note));
            foreach(var r in note.GetComponentsInChildren<Renderer>(true))log.AppendLine("NOTE MATERIAL "+r.name+" "+string.Join(",",r.sharedMaterials.Select(AssetDatabase.GetAssetPath)));
        }
        finally{root.SetActive(active);}
        File.WriteAllText("Logs/GameplayPolishAudit.txt",log.ToString());Debug.Log("Gameplay polish audit complete");
    }
    private struct Part
    {
        public string name;public Vector3 center,size;
        public Part(string name,Vector3 center,Vector3 size){this.name=name;this.center=center;this.size=size;}
    }
    private static readonly Part[] Shell={
        new("Back",new(0,0,.45f),new(1,1,.1f)),
        new("Left",new(-.46f,0,0),new(.08f,1,1)),new("Right",new(.46f,0,0),new(.08f,1,1)),
        new("Top",new(0,.46f,0),new(.84f,.08f,1)),new("Bottom",new(0,-.46f,0),new(.84f,.08f,1)),
        new("Front lower frame",new(0,-.41346f,-.45f),new(.84f,.17308f,.1f)),
        new("Front upper frame",new(0,.45192f,-.45f),new(.84f,.09616f,.1f)),
        new("Front left frame",new(-.44792f,0,-.45f),new(.10416f,1,.1f)),
        new("Front right frame",new(.44792f,0,-.45f),new(.10416f,1,.1f)),
        new("Reward shelf",new(0,-.06923f,0),new(.79f,.04615f,.75f))};
    [MenuItem("Tools/Gameplay Polish/2 Apply Approved Changes")]
    public static void Apply()
    {
        var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.isDirty || scene.path!="Assets/Scenes/MansionEscapeScene.unity")throw new InvalidOperationException("Open saved MansionEscapeScene before authoring");
        Directory.CreateDirectory("Assets/ModelsHome/Escape");
        const string meshPath="Assets/ModelsHome/Escape/Hollow safe housing.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(mesh==null)
        {
            var cube=GameObject.CreatePrimitive(PrimitiveType.Cube);var source=cube.GetComponent<MeshFilter>().sharedMesh;
            mesh=new Mesh{name="Hollow safe housing"};
            mesh.CombineMeshes(Shell.Select(p=>new CombineInstance{mesh=source,transform=Matrix4x4.TRS(p.center,Quaternion.identity,p.size)}).ToArray());
            UnityEngine.Object.DestroyImmediate(cube);AssetDatabase.CreateAsset(mesh,meshPath);
        }
        var authority=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        var root=(GameObject)new SerializedObject(authority).FindProperty("roundTemplate").objectReferenceValue;
        bool active=root.activeSelf;var report=new StringBuilder();
        try
        {
            root.SetActive(true);var world=root.GetComponentInChildren<MansionPuzzleWorld>();
            var safes=world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Safe).ToArray();
            var unchanged=scene.GetRootGameObjects().SelectMany(o=>o.GetComponentsInChildren<Transform>(true))
                .Where(t=>!safes.Any(safe=>t!=safe.transform && t.IsChildOf(safe.transform)))
                .ToDictionary(t=>t,t=>(t.localPosition,t.localRotation,t.localScale,t.parent));
            foreach(var safe in safes)
            {
                if(safe.GetComponent<MansionSafePresentation>()!=null){BindDoorParts(safe,report);continue;}
                var housing=safe.transform.Find("Housing");var panel=safe.transform.Find("Front panel");
                housing.GetComponent<MeshFilter>().sharedMesh=mesh;
                var back=housing.GetComponent<BoxCollider>();back.center=Shell[0].center;back.size=Shell[0].size;
                Collider shelf=null;
                foreach(var part in Shell.Skip(1))
                {
                    var node=new GameObject(part.name).transform;node.SetParent(housing,false);
                    var collider=node.gameObject.AddComponent<BoxCollider>();collider.center=part.center;collider.size=part.size;collider.sharedMaterial=back.sharedMaterial;
                    if(part.name=="Reward shelf")shelf=collider;
                }
                bool right=safe.transform.InverseTransformPoint(safe.approach.position).x<-.15f;
                var hinge=new GameObject("Safe door hinge").transform;hinge.SetParent(safe.transform,false);
                hinge.position=panel.TransformPoint(new Vector3(right?.5f:-.5f,0,0));

                var presentation=safe.gameObject.AddComponent<MansionSafePresentation>();presentation.hinge=hinge;presentation.openAngle=right?-110:110;presentation.rewardShelf=shelf;presentation.reward=safe.content;
                safe.content.SetActive(true);Physics.SyncTransforms();
                var bounds=safe.content.GetComponentsInChildren<Renderer>()[0].bounds;
                Vector3 surface=housing.TransformPoint(new Vector3(0,Shell.Last().center.y+Shell.Last().size.y*.5f,-.18f));
                safe.content.transform.position=surface+Vector3.up*(safe.content.transform.position.y-bounds.min.y+.02f);Physics.SyncTransforms();
                bounds=safe.content.GetComponentsInChildren<Renderer>()[0].bounds;
                var point=new GameObject("Visible key interaction").transform;point.SetParent(safe.content.transform,true);point.position=bounds.center;
                safe.content.GetComponent<MansionPuzzleTarget>().interactionPoint=point;
                safe.content.SetActive(false);Physics.SyncTransforms();
                BindDoorParts(safe,report);
                PrefabUtility.RecordPrefabInstancePropertyModifications(housing.GetComponent<MeshFilter>());
                PrefabUtility.RecordPrefabInstancePropertyModifications(back);
                report.AppendLine($"{safe.name}: hollow shell with matching colliders; hinge {(right?"right":"left")}; loot on interior shelf at {safe.content.transform.position:F3}");
            }
            var note=world.itemVisuals[(int)MansionPuzzleState.Item.CodeNote];
            const string notePath="Assets/ModelsHome/Escape/Code note - muted crimson.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(notePath);
            if(material==null)
            {
                material=new Material(note.GetComponentInChildren<Renderer>(true).sharedMaterial){name="Code note - muted crimson"};
                material.SetColor("_BaseColor",new Color(.72f,.38f,.34f));AssetDatabase.CreateAsset(material,notePath);
            }
            foreach(var renderer in note.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=material;
            Physics.SyncTransforms();var walk=new MansionWalkability(world.player.GetComponent<Rigidbody>().position-Vector3.up,world.navigationBounds);
            int points=world.points.Count(p=>p.IsValid()&&walk.CanReach(p.approach.position));int mechanisms=world.mechanisms.Count(t=>walk.CanReach(t.approach.position));
            report.AppendLine($"Validated {points}/{world.points.Length} spawns; {mechanisms}/{world.mechanisms.Length} mechanisms");
            if(points!=world.points.Length || mechanisms!=world.mechanisms.Length)throw new InvalidOperationException("Scene access validation failed");
            foreach(var entry in unchanged)if(entry.Key.localPosition!=entry.Value.Item1 || Quaternion.Angle(entry.Key.localRotation,entry.Value.Item2)>.001f || entry.Key.localScale!=entry.Value.Item3 || entry.Key.parent!=entry.Value.Item4)throw new InvalidOperationException("Unrelated transform changed: "+entry.Key.name);
            report.AppendLine("All unrelated transforms and both safe root transforms preserved");
        }
        finally{root.SetActive(active);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        var monster=PrefabUtility.LoadPrefabContents(MonsterSetup.Prefab);
        try{var data=new SerializedObject(monster.GetComponent<MonsterAttack>());data.FindProperty("movementLockNormalizedTime").floatValue=.28f;data.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.SaveAsPrefabAsset(monster,MonsterSetup.Prefab);}
        finally{PrefabUtility.UnloadPrefabContents(monster);}
        ConfigurePistolLoops(report);AssetDatabase.SaveAssets();
        File.WriteAllText("Logs/GameplayPolishAuthoring.txt",report.ToString());Debug.Log("Gameplay polish authoring complete");
    }
    private static void BindDoorParts(MansionPuzzleTarget safe,StringBuilder report)
    {
        var presentation=safe.GetComponent<MansionSafePresentation>();
        presentation.doorParts=safe.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Front panel"||t.name=="Rivet"||t.name=="Handle").ToArray();
        var original=presentation.doorParts.ToDictionary(t=>t,t=>(t.localPosition,t.localRotation));
        var panel=presentation.doorParts.Single(t=>t.name=="Front panel");var box=panel.GetComponent<BoxCollider>();
        try
        {
            for(int step=0;step<=12;step++)
            {
                var rotation=Quaternion.Euler(0,presentation.openAngle*step/12f,0);
                foreach(var part in original){part.Key.localPosition=presentation.hinge.localPosition+rotation*(part.Value.Item1-presentation.hinge.localPosition);part.Key.localRotation=rotation*part.Value.Item2;}
                Physics.SyncTransforms();
                var contacts=Physics.OverlapBox(panel.TransformPoint(box.center),Vector3.Scale(box.size*.49f,panel.lossyScale),panel.rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Where(c=>!c.transform.IsChildOf(safe.transform)&&!MansionWalkability.Actor(c)).ToArray();
                if(contacts.Length>0 || step==12 && !MansionWalkability.Clear(safe.approach.position))throw new InvalidOperationException("Safe door sweep blocked: "+safe.name+" step="+step+" "+string.Join(",",contacts.Select(c=>c.name)));
            }
        }
        finally{foreach(var part in original){part.Key.localPosition=part.Value.Item1;part.Key.localRotation=part.Value.Item2;}Physics.SyncTransforms();}
        EditorUtility.SetDirty(presentation);report.AppendLine(safe.name+": "+presentation.doorParts.Length+" door parts bound for runtime; real panel sweep clear, approach preserved");
    }
    private static void ConfigurePistolLoops(StringBuilder report)
    {
        foreach(string name in new[]{"Pistol Idle","Pistol Run"})
        {
            string path="Assets/Characters/Survivors/police/Animations/"+name+".fbx";
            var importer=(ModelImporter)AssetImporter.GetAtPath(path);var avatar=importer.sourceAvatar;var rig=importer.animationType;var human=JsonUtility.ToJson(importer.humanDescription);
            var clips=importer.clipAnimations.Length>0?importer.clipAnimations:importer.defaultClipAnimations;
            foreach(var clip in clips){clip.loopTime=true;clip.loopPose=true;}importer.clipAnimations=clips;importer.SaveAndReimport();
            if(importer.sourceAvatar!=avatar || importer.animationType!=rig || JsonUtility.ToJson(importer.humanDescription)!=human)throw new InvalidOperationException("Rig changed unexpectedly: "+name);
            var imported=AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            report.AppendLine(name+" loop="+imported.isLooping+" length="+imported.length+" Avatar/rig preserved");
        }
    }

    [MenuItem("Tools/Gameplay Polish/4 Review Safe Visuals")]
    public static void PreviewSafe()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first");
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        var root=(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue;
        var source=root.GetComponentInChildren<MansionPuzzleWorld>(true).mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.Safe&&t.index==0);
        Directory.CreateDirectory("Logs/GameplayPolishViews");
        foreach(bool opened in new[]{false,true})
        {
            var clone=UnityEngine.Object.Instantiate(source.gameObject);clone.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);clone.SetActive(true);
            var preview=new PreviewRenderUtility();
            try
            {
                var safe=clone.GetComponent<MansionSafePresentation>();foreach(var part in safe.doorParts)part.SetParent(safe.hinge,true);
                safe.hinge.localRotation=Quaternion.Euler(0,opened?safe.openAngle:0,0);safe.reward.SetActive(opened);
                preview.AddSingleGO(clone);preview.camera.orthographic=true;preview.camera.orthographicSize=1.05f;
                var center=new Vector3(0,.65f,0);preview.camera.transform.position=center+new Vector3(1,.65f,-2.6f);preview.camera.transform.LookAt(center);
                preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=20;preview.camera.backgroundColor=new Color(.08f,.08f,.1f);preview.camera.clearFlags=CameraClearFlags.SolidColor;
                preview.lights[0].intensity=2;preview.lights[0].transform.rotation=Quaternion.Euler(35,-30,0);
                preview.lights[1].intensity=1;
                preview.BeginStaticPreview(new Rect(0,0,700,700));preview.Render(true);var image=preview.EndStaticPreview();
                File.WriteAllBytes("Logs/GameplayPolishViews/Safe-"+(opened?"open":"closed")+".png",image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
            }
            finally{preview.Cleanup();if(clone!=null)UnityEngine.Object.DestroyImmediate(clone);}
        }
    }

}
