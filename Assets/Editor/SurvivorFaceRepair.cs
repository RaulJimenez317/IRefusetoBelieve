using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Non-destructive local UV reprojection trials. No source FBX, image or scene is written.</summary>
public static class SurvivorFaceRepair
{
    public const string Output="Assets/Characters/Survivors/Shared/FaceRepair";
    const int Resolution=768;
    [Serializable] public sealed class TrialReferences {public string mesh,material,lookup;}
    [MenuItem("Tools/Face Repair/1 Trial Duelista")]
    public static void TrialDuelista()=>Build("Duelista");
    [MenuItem("Tools/Face Repair/2 Trial YoungBoy")]
    public static void TrialYoungBoy()=>Build("YoungBoy");
    [MenuItem("Tools/Face Repair/3 Trial Police")]
    public static void TrialPolice()=>Build("police");
    [MenuItem("Tools/Face Repair/7 Generate Final Trials")]
    public static void BuildAll(){TrialDuelista();TrialYoungBoy();TrialPolice();}
    static void Build(string profile)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
        Directory.CreateDirectory(Output);Directory.CreateDirectory("Logs/FaceRepair");AssetDatabase.Refresh();
        var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));
        var original=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Directory.GetFiles(SurvivorCharacterSetup.Root+profile+"/Model","*.fbx").Single()));
        var rig=UnityEngine.Object.Instantiate(set.model);
        try
        {
            var filter=original.GetComponentInChildren<MeshFilter>();var source=filter.sharedMesh;var sourceUV=source.uv;
            var renderer=rig.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=UnityEngine.Object.Instantiate(renderer.sharedMesh);
            if(mesh.uv.Length!=sourceUV.Length||!mesh.uv.Zip(sourceUV,(a,b)=>(a-b).sqrMagnitude<.000001f).All(v=>v))throw new InvalidOperationException("Source UV correspondence changed");
            var positions=source.vertices.Select(v=>filter.transform.TransformPoint(v)).ToArray();var bounds=new Bounds(positions[0],Vector3.zero);foreach(var v in positions)bounds.Encapsulate(v);
            float height=bounds.size.y;positions=positions.Select(v=>new Vector3((v.x-bounds.center.x)/height,(v.y-bounds.min.y)/height,(v.z-bounds.center.z)/height)).ToArray();
            var data=new Color[Resolution*Resolution];for(int i=0;i<data.Length;i++)data[i]=new Color(0,0,-100,0);
            var indices=source.triangles;
            for(int i=0;i<indices.Length;i+=3)
            {
                int ai=indices[i],bi=indices[i+1],ci=indices[i+2];Vector3 p=positions[ai],q=positions[bi],r=positions[ci];
                if(Mathf.Max(p.y,q.y,r.y)<.75f)continue;
                Vector2 a=new((p.x+.12f)/.24f,(p.y-.75f)/.25f),b=new((q.x+.12f)/.24f,(q.y-.75f)/.25f),c=new((r.x+.12f)/.24f,(r.y-.75f)/.25f);
                var ab=b-a;var ac=c-a;float denominator=ab.x*ac.y-ab.y*ac.x;if(Mathf.Abs(denominator)<1e-9f)continue;
                int x0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x,b.x,c.x)*Resolution),0,Resolution-1),x1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x,b.x,c.x)*Resolution),0,Resolution-1);
                int y0=Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y,b.y,c.y)*Resolution),0,Resolution-1),y1=Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y,b.y,c.y)*Resolution),0,Resolution-1);
                for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++)
                {
                    Vector2 d=new Vector2((x+.5f)/Resolution,(y+.5f)/Resolution)-a;float v=(d.x*ac.y-d.y*ac.x)/denominator,w=(ab.x*d.y-ab.y*d.x)/denominator,u=1-v-w;
                    if(u<0||v<0||w<0)continue;float z=u*p.z+v*q.z+w*r.z;int index=y*Resolution+x;if(z<=data[index].b)continue;
                    Vector2 uv=u*sourceUV[ai]+v*sourceUV[bi]+w*sourceUV[ci];uv=Vector2.Lerp(uv,(sourceUV[ai]+sourceUV[bi]+sourceUV[ci])/3,.035f);data[index]=new Color(uv.x,uv.y,z,1);
                }
            }
            var lookup=new Texture2D(Resolution,Resolution,TextureFormat.RGBAFloat,false,true){name=profile+" original surface UV correspondence",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Point};lookup.SetPixels(data);lookup.Apply(false,false);
            // Original bind-space coordinates are interpolated, then corrected per fragment; no coarse UV warping.
            var coordinates=positions.Select(p=>new Vector4(p.x,p.y,p.z,1)).ToList();
            int changed=positions.Count(p=>p.y>.75f);
            mesh.name=profile+" face projection geometry";mesh.SetUVs(2,coordinates);
            var shader=AssetDatabase.LoadAssetAtPath<Shader>(Output+"/SurvivorFaceLit.shader");if(shader==null||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Face shader failed compilation");
            var material=new Material(set.bodyMaterial){name=profile+" aligned face",shader=shader};material.SetTexture("_EyeMapping",lookup);material.EnableKeyword(profile=="Duelista"?"_FACE_DUELIST":profile=="YoungBoy"?"_FACE_YOUNG":"_FACE_POLICE");
            string meshPath=AssetDatabase.GenerateUniqueAssetPath(Output+"/"+profile+"FaceGeometry.asset"),lookupPath=AssetDatabase.GenerateUniqueAssetPath(Output+"/"+profile+"FaceLookup.asset"),matPath=AssetDatabase.GenerateUniqueAssetPath(Output+"/"+profile+"FaceURP.mat");
            AssetDatabase.CreateAsset(mesh,meshPath);AssetDatabase.CreateAsset(lookup,lookupPath);AssetDatabase.CreateAsset(material,matPath);AssetDatabase.SaveAssets();
            File.WriteAllText("Logs/FaceRepair/"+profile+"-assets.json",JsonUtility.ToJson(new TrialReferences{mesh=meshPath,material=matPath,lookup=lookupPath},true));
            foreach(var r in rig.GetComponentsInChildren<SkinnedMeshRenderer>())r.sharedMaterials=r.sharedMaterials.Select(_=>set.bodyMaterial).ToArray();
            var actor=rig.GetComponent<Animator>();rig.transform.localScale*=1.9f/CharacterPolishSetup.BoundsOf(rig).size.y;SurvivorCharacterSetup.Clip(profile,"Idle").SampleAnimation(rig,.25f);var focus=actor.GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.07f;
            Render(rig,focus,"Logs/FaceRepair/"+profile+"-before.png",0);
            renderer.sharedMesh=mesh;renderer.sharedMaterials=new[]{material};
            renderer.sharedMaterials=new[]{set.bodyMaterial};Render(rig,focus,"Logs/FaceRepair/"+profile+"-native.png",0);renderer.sharedMaterials=new[]{material};
            File.WriteAllText("Logs/FaceRepair/"+profile+"-preview-data.txt", "scale="+rig.transform.localScale+" focus="+focus+" bounds="+renderer.bounds+" meshBounds="+renderer.sharedMesh.bounds+" shader="+material.shader.name);
            Render(rig,focus,"Logs/FaceRepair/"+profile+"-trial.png",0);Render(rig,focus,"Logs/FaceRepair/"+profile+"-trial-quarter.png",25);
            File.WriteAllText("Logs/FaceRepair/"+profile+"-trial.txt","profile="+profile+" controlled vertices="+changed+" mesh="+meshPath+" material="+matPath+" lookup="+lookupPath+" geometry/skin/UV0/source albedo unchanged");
        }
        finally{UnityEngine.Object.DestroyImmediate(original);UnityEngine.Object.DestroyImmediate(rig);}
    }
    [MenuItem("Tools/Face Repair/4 Preview Last Trial")]
    public static void PreviewLast()=>PreviewProfile("Duelista");
    [MenuItem("Tools/Face Repair/8 Preview YoungBoy")]
    public static void PreviewBoy()=>PreviewProfile("YoungBoy");
    [MenuItem("Tools/Face Repair/10 Preview Police")]
    public static void PreviewPolice()=>PreviewProfile("police");
    [MenuItem("Tools/Face Repair/11 Preview All")]
    public static void PreviewAll(){foreach(var profile in new[]{"Duelista","YoungBoy","police"})PreviewProfile(profile);}
    static void PreviewProfile(string profile)
    {
        AssetDatabase.ImportAsset(Output+"/SurvivorFaceLit.shader",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));var rig=UnityEngine.Object.Instantiate(set.model);
        try
        {
            rig.transform.localScale*=1.9f/CharacterPolishSetup.BoundsOf(rig).size.y;SurvivorCharacterSetup.Clip(profile,"Idle").SampleAnimation(rig,.25f);var focus=rig.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.07f;
            var references=File.Exists("Logs/FaceRepair/"+profile+"-assets.json")?JsonUtility.FromJson<TrialReferences>(File.ReadAllText("Logs/FaceRepair/"+profile+"-assets.json")):new TrialReferences{mesh=Output+"/DuelistaFaceGeometry.asset",material=Output+"/DuelistaFaceURP.mat"};
            var renderer=rig.GetComponentInChildren<SkinnedMeshRenderer>();renderer.sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(references.mesh);var material=AssetDatabase.LoadAssetAtPath<Material>(references.material);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();renderer.sharedMaterials=new[]{material};
            renderer.sharedMaterials=new[]{set.bodyMaterial};Render(rig,focus,"Logs/FaceRepair/"+profile+"-native.png",0);renderer.sharedMaterials=new[]{material};
            File.WriteAllText("Logs/FaceRepair/"+profile+"-preview-data.txt", "scale="+rig.transform.localScale+" focus="+focus+" bounds="+renderer.bounds+" meshBounds="+renderer.sharedMesh.bounds+" shader="+material.shader.name);
            Render(rig,focus,"Logs/FaceRepair/"+profile+"-trial.png",0);Render(rig,focus,"Logs/FaceRepair/"+profile+"-trial-quarter.png",25);
        }
        finally{UnityEngine.Object.DestroyImmediate(rig);}
    }
    [MenuItem("Tools/Face Repair/5 Integrate Reviewed Faces")]
    public static void Integrate()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve user scene edits first");
        var profiles=new[]{"Duelista","YoungBoy","police"};var references=new Dictionary<string,TrialReferences>();
        foreach(var profile in profiles)
        {
            var reference=JsonUtility.FromJson<TrialReferences>(File.ReadAllText("Logs/FaceRepair/"+profile+"-assets.json"));references.Add(profile,reference);
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(reference.mesh);var material=AssetDatabase.LoadAssetAtPath<Material>(reference.material);var source=set.model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;
            if(mesh==null||material==null||ShaderUtil.ShaderHasError(material.shader)||!source.vertices.SequenceEqual(mesh.vertices)||!source.uv.SequenceEqual(mesh.uv)||!source.bindposes.SequenceEqual(mesh.bindposes)||!source.boneWeights.SequenceEqual(mesh.boneWeights)||material.mainTexture!=set.bodyMaterial.mainTexture)throw new InvalidOperationException("Unsafe face resource: "+profile);
        }
        foreach(var profile in profiles)
        {
            var reference=references[profile];var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));
            string directory=Output+"/"+profile;Directory.CreateDirectory(directory);AssetDatabase.Refresh();
            void Move(ref string path,string name)
            {
                string target=directory+"/"+name;if(path==target)return;
                string error=AssetDatabase.MoveAsset(path,target);if(error!="")throw new InvalidOperationException(error);path=target;
            }
            Move(ref reference.mesh,"FaceGeometry.asset");Move(ref reference.material,"FaceMaterial.mat");Move(ref reference.lookup,"SurfaceUVLookup.asset");
            set.faceMesh=AssetDatabase.LoadAssetAtPath<Mesh>(reference.mesh);set.faceMaterial=AssetDatabase.LoadAssetAtPath<Material>(reference.material);EditorUtility.SetDirty(set);
            File.WriteAllText("Logs/FaceRepair/"+profile+"-assets.json",JsonUtility.ToJson(reference,true));
            string prefabPath=LocalSeriesSetup.SurvivorPath(profile);var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var animator=prefab.GetComponentInChildren<Animator>();set.ApplyFace(animator);
                foreach(var renderer in animator.GetComponentsInChildren<SkinnedMeshRenderer>())PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
                PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);
            }
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }
        AssetDatabase.SaveAssets();
        // Only unreferenced trials created by this tool in its own new root are discarded.
        foreach(var guid in AssetDatabase.FindAssets("",new[]{Output}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);if(AssetDatabase.IsValidFolder(path)||path.EndsWith(".shader")||references.Values.Any(r=>r.mesh==path||r.material==path||r.lookup==path))continue;
            if(System.IO.Path.GetDirectoryName(path).Replace('\\','/')==Output)AssetDatabase.DeleteAsset(path);
        }
        AssetDatabase.SaveAssets();Debug.Log("Reviewed face projection resources integrated in three sets/prefabs; original models, albedos, scenes and gameplay unchanged.");
    }
    [MenuItem("Tools/Face Repair/6 Inspect Projected Landmarks")]
    public static void Landmarks()
    {
        var report=new StringBuilder();
        foreach(var profile in new[]{"Duelista","YoungBoy","police"})
        {
            var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>(SurvivorCharacterSetup.SetPath(profile));var root=UnityEngine.Object.Instantiate(set.model);var original=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Directory.GetFiles(SurvivorCharacterSetup.Root+profile+"/Model","*.fbx").Single()));
            try
            {
                root.transform.localScale*=1.9f/CharacterPolishSetup.BoundsOf(root).size.y;SurvivorCharacterSetup.Clip(profile,"Idle").SampleAnimation(root,.25f);
                var renderer=root.GetComponentInChildren<SkinnedMeshRenderer>();var mesh=renderer.sharedMesh;var vertices=mesh.vertices;var bind=mesh.bindposes;var bones=renderer.bones;var weights=mesh.boneWeights;var world=new Vector3[vertices.Length];
                for(int i=0;i<vertices.Length;i++){var w=weights[i];Vector3 Transform(int index)=>(bones[index].localToWorldMatrix*bind[index]).MultiplyPoint3x4(vertices[i]);world[i]=Transform(w.boneIndex0)*w.weight0+Transform(w.boneIndex1)*w.weight1+Transform(w.boneIndex2)*w.weight2+Transform(w.boneIndex3)*w.weight3;}
                report.AppendLine(profile+" original root rotation="+original.transform.eulerAngles+" scale="+original.transform.lossyScale);
                var filter=original.GetComponentInChildren<MeshFilter>();var source=filter.sharedMesh.vertices.Select(v=>filter.transform.TransformPoint(v)).ToArray();var bounds=new Bounds(source[0],Vector3.zero);foreach(var v in source)bounds.Encapsulate(v);source=source.Select(v=>new Vector3((v.x-bounds.center.x)/bounds.size.y,(v.y-bounds.min.y)/bounds.size.y,(v.z-bounds.center.z)/bounds.size.y)).ToArray();
                var focus=root.GetComponent<Animator>().GetBoneTransform(HumanBodyBones.Head).position+Vector3.up*.07f;var screen=world.Select(v=>new Vector3(350-(v.x-focus.x)/.46f*700,350-(v.y-focus.y)/.46f*700,v.z)).ToArray();
                TrialReferences refs=File.Exists("Logs/FaceRepair/"+profile+"-assets.json")?JsonUtility.FromJson<TrialReferences>(File.ReadAllText("Logs/FaceRepair/"+profile+"-assets.json")):null;
                var lookup=refs!=null?AssetDatabase.LoadAssetAtPath<Texture2D>(refs.lookup):null;
                var faceTriangles=mesh.triangles;var points=profile=="YoungBoy"?new[]{new Vector2(244,235),new Vector2(244,310),new Vector2(244,167),new Vector2(350,175),new Vector2(400,170)}:profile=="Duelista"?new[]{new Vector2(420,355),new Vector2(420,410),new Vector2(420,316)}:new[]{new Vector2(320,330),new Vector2(320,375),new Vector2(410,325),new Vector2(410,375)};
                foreach(var point in points)
                {
                    float depth=-100;Vector3 found=default;Vector2 originalUV=default;
                    for(int i=0;i<faceTriangles.Length;i+=3)
                    {
                        int ai=faceTriangles[i],bi=faceTriangles[i+1],ci=faceTriangles[i+2];Vector2 a=screen[ai],b=screen[bi],c=screen[ci],ab=b-a,ac=c-a,d=point-a;float det=ab.x*ac.y-ab.y*ac.x;if(Mathf.Abs(det)<1e-9f)continue;float v=(d.x*ac.y-d.y*ac.x)/det,w=(ab.x*d.y-ab.y*d.x)/det,u=1-v-w;if(u<0||v<0||w<0)continue;float z=u*screen[ai].z+v*screen[bi].z+w*screen[ci].z;if(z>depth){depth=z;found=source[ai]*u+source[bi]*v+source[ci]*w;originalUV=mesh.uv[ai]*u+mesh.uv[bi]*v+mesh.uv[ci]*w;}
                    }
                    var uvMapping=lookup!=null?lookup.GetPixel(Mathf.Clamp((int)((found.x+.12f)/.24f*Resolution),0,Resolution-1),Mathf.Clamp((int)((found.y-.75f)/.25f*Resolution),0,Resolution-1)):default;
                    report.AppendLine(profile+" pixel="+point+" source="+found.ToString("F5")+" actualUV="+originalUV.ToString("F5")+" mappedUV="+uvMapping.ToString("F5"));
                }
            }
            finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(original);}
        }
        File.WriteAllText("Logs/FaceRepair/Landmarks.txt",report.ToString());
    }
    public static void Render(GameObject root,Vector3 focus,string path,float yaw)
    {
        bool asynchronous=ShaderUtil.allowAsyncCompilation;ShaderUtil.allowAsyncCompilation=false;
        var preview=new PreviewRenderUtility();
        try
        {
            preview.AddSingleGO(UnityEngine.Object.Instantiate(root));Vector3 offset=Quaternion.Euler(0,yaw,0)*Vector3.forward*.8f;
            preview.camera.transform.SetPositionAndRotation(focus+offset,Quaternion.LookRotation(-offset));preview.camera.orthographic=true;preview.camera.orthographicSize=.23f;preview.camera.nearClipPlane=.01f;preview.camera.farClipPlane=10;preview.camera.clearFlags=CameraClearFlags.SolidColor;preview.camera.backgroundColor=new Color(.08f,.08f,.09f);preview.lights[0].intensity=1.5f;preview.lights[0].transform.rotation=Quaternion.Euler(20,180,0);preview.lights[1].intensity=.8f;
            preview.BeginStaticPreview(new Rect(0,0,700,700));preview.Render(true);var image=preview.EndStaticPreview();File.WriteAllBytes(path,image.EncodeToPNG());UnityEngine.Object.DestroyImmediate(image);
        }
        finally{preview.Cleanup();ShaderUtil.allowAsyncCompilation=asynchronous;}
    }
}
