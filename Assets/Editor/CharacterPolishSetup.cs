using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class CharacterPolishSetup
{
    public static Bounds BoundsOf(GameObject root)
    {
        var bounds=new Bounds();bool first=true;
        foreach(var renderer in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var mesh=new Mesh();renderer.BakeMesh(mesh);
            foreach(var vertex in mesh.vertices){var p=renderer.transform.TransformPoint(vertex);if(first){bounds=new Bounds(p,Vector3.zero);first=false;}else bounds.Encapsulate(p);}
            UnityEngine.Object.DestroyImmediate(mesh);
        }
        if(first)foreach(var renderer in root.GetComponentsInChildren<Renderer>()){if(first){bounds=renderer.bounds;first=false;}else bounds.Encapsulate(renderer.bounds);}
        return bounds;
    }
    [MenuItem("Tools/Character Polish/1 Inspect Faces And Dimensions")]
    public static void Audit()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
        Directory.CreateDirectory("Logs/CharacterPolish");var report=new StringBuilder();
        foreach(string profile in new[]{"Duelista","YoungBoy","police"})
        {
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));
            var root=UnityEngine.Object.Instantiate(set.model);
            try
            {
                foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>set.bodyMaterial).ToArray();
                var animator=root.GetComponent<Animator>();var bounds=BoundsOf(root);root.transform.localScale*=1.9f/bounds.size.y;
                var head=animator.GetBoneTransform(HumanBodyBones.Head);
                report.AppendLine(profile+" source="+AssetDatabase.GetAssetPath(set.model)+" original height="+bounds.size.y);
                report.AppendLine("LeftEye="+animator.GetBoneTransform(HumanBodyBones.LeftEye)+" RightEye="+animator.GetBoneTransform(HumanBodyBones.RightEye)+" head="+head.position);
                foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())report.AppendLine("mesh "+r.name+" vertices="+r.sharedMesh.vertexCount+" submeshes="+r.sharedMesh.subMeshCount+" bones="+string.Join(",",r.bones.Where(b=>b!=null&&b.name.ToLowerInvariant().Contains("eye")).Select(b=>b.name)));
                foreach(var b in root.GetComponentsInChildren<Transform>().Where(b=>b.name.ToLowerInvariant().Contains("eye")))report.AppendLine("eye transform="+b.name+" position="+b.position);
                Preview(root,head.position+Vector3.up*.07f,"Logs/CharacterPolish/"+profile+"-face-bind.png");
                SurvivorCharacterSetup.Clip(profile,"Idle").SampleAnimation(root,.25f);head=animator.GetBoneTransform(HumanBodyBones.Head);
                Preview(root,head.position+Vector3.up*.07f,"Logs/CharacterPolish/"+profile+"-face-idle.png");
                var originalPath=Directory.GetFiles(SurvivorCharacterSetup.Root+profile+"/Model","*.fbx").Single();
                var original=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(originalPath));
                try
                {
                    foreach(var r in original.GetComponentsInChildren<Renderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>set.bodyMaterial).ToArray();
                    var originalMesh=original.GetComponentInChildren<MeshFilter>()?.sharedMesh??original.GetComponentInChildren<SkinnedMeshRenderer>()?.sharedMesh;
                    var rigMesh=root.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
                    report.AppendLine("original mesh="+originalMesh.name+" vertices="+originalMesh.vertexCount+" uv="+originalMesh.uv.Length+" rig uv="+rigMesh.uv.Length);
                    if(originalMesh.uv.Length==rigMesh.uv.Length)report.AppendLine("same indexed UV="+originalMesh.uv.Zip(rigMesh.uv,(a,b)=>Vector2.Distance(a,b)<.0001f).Count(v=>v)+" / "+rigMesh.vertexCount);
                    var ob=BoundsOf(original);original.transform.localScale*=1.9f/ob.size.y;ob=BoundsOf(original);
                    Preview(original,new Vector3(ob.center.x,ob.min.y+ob.size.y*.88f,ob.center.z),"Logs/CharacterPolish/"+profile+"-face-original.png");
                }
                finally{UnityEngine.Object.DestroyImmediate(original);}
                report.AppendLine("material="+AssetDatabase.GetAssetPath(set.bodyMaterial)+" texture="+AssetDatabase.GetAssetPath(set.bodyMaterial.mainTexture)+" offset="+set.bodyMaterial.mainTextureOffset+" scale="+set.bodyMaterial.mainTextureScale);
            }
            finally{UnityEngine.Object.DestroyImmediate(root);}
        }
        var monster=PrefabUtility.LoadPrefabContents(MonsterSetup.Prefab);
        try{report.AppendLine("Monster baked="+LocalSeriesSetup.BoundsOf(monster)+" capsule height="+monster.GetComponent<CapsuleCollider>().height+" radius="+monster.GetComponent<CapsuleCollider>().radius+" animator scale="+monster.GetComponentInChildren<Animator>().transform.localScale);}
        finally{PrefabUtility.UnloadPrefabContents(monster);}
        File.WriteAllText("Logs/CharacterPolish/Audit.txt",report.ToString());
    }
    [MenuItem("Tools/Character Polish/2 Validate And Enlarge Monster")]
    public static void EnlargeMonster()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene work first");
        var scene=UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");
        var world=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();var round=world.transform.root.gameObject;bool active=round.activeSelf;
        var candidate=PrefabUtility.LoadPrefabContents(MonsterSetup.Prefab);var report=new StringBuilder();bool approved=true;
        try
        {
            var before=LocalSeriesSetup.BoundsOf(candidate);var animator=candidate.GetComponentInChildren<Animator>();var capsule=candidate.GetComponent<CapsuleCollider>();float bottom=capsule.center.y-capsule.height*.5f;
            float factor=2.144495f/before.size.y;animator.transform.localScale*=factor;
            var after=LocalSeriesSetup.BoundsOf(candidate);animator.transform.position+=Vector3.up*(candidate.transform.position.y+bottom-after.min.y);
            capsule.height+=(after.size.y-before.size.y);capsule.center=new Vector3(capsule.center.x,bottom+capsule.height*.5f,capsule.center.z);
            candidate.transform.Find("Camera pivot").localPosition+=Vector3.up*(after.size.y-before.size.y);
            report.AppendLine("Before="+before.size+" After="+after.size+" factor="+factor+" capsule="+capsule.height+" radius unchanged="+capsule.radius);
            round.SetActive(true);Physics.SyncTransforms();
            var existing=round.GetComponentInChildren<MonsterMotor>(true);var old=existing.GetComponent<CapsuleCollider>();
            var start=existing.transform.position+old.center-Vector3.up*(old.height*.5f);
            var baseline=new MansionWalkability(start,world.navigationBounds,old);
            foreach(var room in world.points.Where(p=>p.room.StartsWith("Basement")).GroupBy(p=>p.room))report.AppendLine("BASELINE "+room.Key+" old capsule reachable="+room.Any(p=>p.approach!=null&&baseline.CanReach(p.approach.position)));
            var walk=new MansionWalkability(start,world.navigationBounds,capsule);
            report.AppendLine("Reachable standing nodes="+walk.Count);
            foreach(var room in world.points.GroupBy(p=>p.room))
            {
                bool reachable=room.Any(p=>p.approach!=null&&walk.CanReach(p.approach.position));approved&=reachable;
                report.AppendLine((reachable?"PASS ":"FAIL ")+room.Key+" reached with enlarged capsule");
            }
            if(!approved){report.AppendLine("No prefab saved: at least one sector has no verified connection.");return;}
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator.transform);
            PrefabUtility.SaveAsPrefabAsset(candidate,MonsterSetup.Prefab);AssetDatabase.SaveAssets();report.AppendLine("SAVED only monster prefab. Speeds, attack range, Avatar and controller unchanged.");
        }
        finally
        {
            round.SetActive(active);PrefabUtility.UnloadPrefabContents(candidate);File.WriteAllText("Logs/CharacterPolish/MonsterScale.txt",report.ToString());
            // Validation activated the inactive template only temporarily; its original serialized state is retained.
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");
        }
    }
    static void Preview(GameObject root,Vector3 focus,string path)
    {
        var preview=new PreviewRenderUtility();
        try
        {
            preview.AddSingleGO(UnityEngine.Object.Instantiate(root));preview.camera.transform.SetPositionAndRotation(focus+Vector3.forward*.75f,Quaternion.LookRotation(Vector3.back));preview.camera.orthographic=true;preview.camera.orthographicSize=.23f;preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=10;preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.08f,.08f,.09f);preview.lights[0].intensity=1.5f;preview.lights[0].transform.rotation=Quaternion.Euler(20,180,0);preview.lights[1].intensity=.8f;
            preview.BeginStaticPreview(new Rect(0,0,700,700));preview.Render(true);var image=preview.EndStaticPreview();File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
        }
        finally{preview.Cleanup();}
    }
}
