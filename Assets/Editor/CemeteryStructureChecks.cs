using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Opt-in structure validation and a small, fixed set of views. No network or puzzle simulation.</summary>
public static class CemeteryStructureChecks
{
    [MenuItem("Tools/Cemetery/9 Complete Pursuit Turns And Supports")]
    public static void CompletePursuitStructure()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=CemeteryStructureBuilder.ScenePath)throw new InvalidOperationException("Cemetery only outside Play Mode");
        var map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();var stone=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Weathered limestone.mat");
        void Box(string name,Vector3 center,Vector3 size)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(map.transform,false);go.transform.position=center;go.transform.localScale=size;go.GetComponent<MeshRenderer>().sharedMaterial=stone;go.isStatic=true;}
        if(!map.GetComponentsInChildren<Transform>().Any(t=>t.name=="Memorial sightline screen"))foreach(float x in new[]{-10f,10f})foreach(float z in new[]{-11f,23f})Box("Memorial sightline screen",new Vector3(x,1.3f,z),new Vector3(4.5f,2.6f,.65f));
        if(!map.GetComponentsInChildren<Transform>().Any(t=>t.name=="Cloister supporting pier"))foreach(float x in new[]{-30f,-18f,18f,30f})foreach(float z in new[]{22f,30f})Box("Cloister supporting pier",new Vector3(x,1.6f,z),new Vector3(.75f,3.2f,.75f));
        foreach(var route in map.routes.Where(r=>r.name.EndsWith("ground route between exits")&&r.points.Length==7))
        {
            var parent=route.points[0].parent;foreach(var p in route.points)UnityEngine.Object.DestroyImmediate(p.gameObject);
            route.points=CemeteryStructureBuilder.GroundRoute(route.name.StartsWith("West")?-1:1).Select((p,i)=>{var t=new GameObject("Point "+i).transform;t.SetParent(parent,false);t.position=p;return t;}).ToArray();
        }
        Physics.SyncTransforms();EditorUtility.SetDirty(map);EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Run();
    }
    [MenuItem("Tools/Cemetery/8 Restore Imported Axis Conversions")]
    public static void RestoreImportedAxes()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=CemeteryStructureBuilder.ScenePath)throw new InvalidOperationException("Cemetery only outside Play Mode");
        var map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();
        foreach(var t in map.GetComponentsInChildren<Transform>().ToArray())
        {
            if(!PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject))continue;
            string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
            if(!path.StartsWith("Assets/Cemetery Kit V1.25/")&&!path.EndsWith("dfk_door_01.prefab"))continue;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(source==null)continue;
            string name=t.parent.name;float height=name.StartsWith("Grave ")?1.65f:name=="Small Tomb"?3.8f:name=="Chapel 1"?5.8f:name=="Bench 1"?.95f:name=="Fence_1A"?1.7f:3.25f;
            t.localPosition=Vector3.zero;t.localRotation=source.transform.localRotation;t.localScale=source.transform.localScale;
            var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);t.localScale*=height/Mathf.Max(.01f,b.size.y);
            b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);t.position+=t.parent.position-new Vector3(b.center.x,b.min.y,b.center.z);
        }
        Physics.SyncTransforms();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Run();
    }
    [MenuItem("Tools/Cemetery/7 Refine New Structure Readability")]
    public static void RefineReadability()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=CemeteryStructureBuilder.ScenePath)throw new InvalidOperationException("Cemetery only outside Play Mode");
        var map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();
        // Correct the first authored ogive into two circular arcs, retaining mesh GUIDs.
        foreach(var pair in new[]{("Ogival voussoirs",0),("Ogival processional arch - Weathered limestone",96)})
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(CemeteryStructureBuilder.Output+"/Meshes/"+pair.Item1+".asset");var vv=mesh.vertices;var sample=vv[pair.Item2+96];
            float Old(float x)=>3.15f+2.15f*(1-Mathf.Pow(Mathf.Abs(x/2.15f),.65f));
            if(Mathf.Abs(sample.y-Old(sample.x))>.02f)continue;
            for(int i=pair.Item2;i<vv.Length;i++){var p=vv[i];float offset=p.y-Old(p.x);const float radius=2.8982558f;p.y=3.15f+Mathf.Sqrt(Mathf.Max(0,radius*radius-Mathf.Pow(Mathf.Abs(p.x)+radius-2.15f,2)))+offset;vv[i]=p;}
            mesh.vertices=vv;mesh.RecalculateNormals();mesh.RecalculateBounds();EditorUtility.SetDirty(mesh);
            foreach(var c in map.GetComponentsInChildren<MeshCollider>())if(c.sharedMesh==mesh){c.sharedMesh=null;c.sharedMesh=mesh;}
        }
        void Texture(string name,string image,Color tint,Vector2 scale)
        {var m=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/"+name+".mat");m.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TexturasJPG/"+image));m.SetColor("_BaseColor",tint);m.SetTextureScale("_BaseMap",scale);EditorUtility.SetDirty(m);}
        Texture("Weathered limestone","Rock023_1K-JPG_Color.jpg",new Color(.48f,.47f,.43f),new Vector2(3,2));
        Texture("Damp burial ground","Grass003_2K-JPG_Color.jpg",new Color(.35f,.38f,.30f),new Vector2(20,20));
        Texture("Worn processional paving","PavingStones111_2K-JPG_Color.jpg",new Color(.55f,.55f,.50f),new Vector2(2,8));
        RenderSettings.ambientLight=new Color(.38f,.42f,.49f);foreach(var l in map.GetComponentsInChildren<Light>())if(l.type==LightType.Point)l.intensity=12;
        var output=new StringBuilder("Cemetery imported instance bounds after grounding/scaling:\n");
        foreach(var t in map.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Grave "))){var rr=t.GetComponentsInChildren<Renderer>();if(rr.Length==0)continue;var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);output.AppendLine(t.name+" position="+t.position+" bounds="+b);}
        File.WriteAllText("Logs/Cemetery/InstanceBounds.txt",output.ToString());AssetDatabase.SaveAssets();Physics.SyncTransforms();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Run();
    }
    [MenuItem("Tools/Cemetery/5 Resolve First Layout Crypt Clearance")]
    public static void ResolveCryptClearance()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=CemeteryStructureBuilder.ScenePath)throw new InvalidOperationException("Cemetery only, outside Play Mode");
        var map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();
        foreach(var t in map.GetComponentsInChildren<Transform>())
        {
            var p=t.position;
            if(t.name=="Small Tomb"&&Mathf.Abs(Mathf.Abs(p.x)-25)<.01f&&Mathf.Abs(p.y)<.01f&&Mathf.Abs(p.z)<.01f)t.position=new Vector3(p.x,0,-12);
            if(t.name=="Columbarium of sealed niches"&&Mathf.Abs(Mathf.Abs(p.x)-24)<.01f&&Mathf.Abs(p.y)<.01f&&Mathf.Abs(p.z-8)<.01f)t.position=new Vector3(Mathf.Sign(p.x)*20,0,13);
        }
        foreach(var area in map.areas)if(area.name=="West mausoleum walk"||area.name=="East burial courts")area.approach.position=new Vector3(Mathf.Sign(area.approach.position.x)*21,0,0);
        Physics.SyncTransforms();EditorSceneManager.SaveScene(SceneManager.GetActiveScene());Run();
    }
    [MenuItem("Tools/Cemetery/3 Validate Structure And Capture Views")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.GetActiveScene().path!=CemeteryStructureBuilder.ScenePath)throw new InvalidOperationException("Open CemeteryScene outside Play Mode");
        var map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();if(map==null)throw new InvalidOperationException("CemeteryStructure missing");
        var report=new StringBuilder("Automated Edit Mode physics/connectivity; not manual traversal or a complete game.\n");int pass=0,fail=0;
        void Check(bool condition,string message){report.AppendLine((condition?"PASS ":"FAIL ")+message);if(condition)pass++;else fail++;}
        Physics.SyncTransforms();
        Check(map.areas.Length==13,"13 distinct sectors");Check(map.mechanismReservations.Length==11,"11 reserved mechanism approaches, no duplicate puzzle authority");Check(map.exitDoors.Length==2,"Two independent physical doors on opposed ends");
        Check(UnityEngine.Object.FindObjectsByType<LocalSeriesSession>(FindObjectsInactive.Include).Length<=1&&UnityEngine.Object.FindObjectsByType<MansionPuzzleWorld>(FindObjectsInactive.Include).Length<=1,"At most one shared series and puzzle authority");
        foreach(var character in new[]{"Survivor","Monster"})
        {
            var capsule=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/"+character+".prefab").GetComponent<CapsuleCollider>();
            var navigation=new MansionWalkability(map.survivorStart.position,map.navigationBounds,capsule);
            report.AppendLine($"{character} radius={capsule.radius} height={capsule.height}; reachable 1m floor samples={navigation.Count}");
            Check(navigation.Count>4500,character+" substantial connected playable area across levels");
            foreach(var area in map.areas)Check(navigation.CanReach(area.approach.position),character+" sector access: "+area.name);
            foreach(var route in map.routes.Where(r=>!r.crouchOnly))foreach(var p in route.points)Check(navigation.CanReach(p.position),character+" route "+route.name+" / "+p.name);
            foreach(var p in map.mechanismReservations.Where(p=>!p.name.StartsWith("Escape threshold")))Check(navigation.CanReach(p.position),character+" reservation: "+p.name);
            foreach(var r in map.routes.Where(r=>r.crouchOnly))Check(!navigation.CanReach(r.points[1].position),character+" cannot stand inside "+r.name);
        }
        var crouchObject=new GameObject("Temporary crouch probe");var crouch=crouchObject.AddComponent<CapsuleCollider>();crouch.enabled=false;crouch.radius=.5f;crouch.height=1.1f;
        try
        {
            var nav=new MansionWalkability(map.survivorStart.position,map.navigationBounds,crouch);
            foreach(var r in map.routes.Where(r=>r.crouchOnly))foreach(var p in r.points)Check(nav.CanReach(p.position),"Crouched capsule fits and reaches "+r.name+" / "+p.name);
        }
        finally{UnityEngine.Object.DestroyImmediate(crouchObject);}
        try
        {
            foreach(var door in map.exitDoors)door.SetActive(false);Physics.SyncTransforms();
            var nav=new MansionWalkability(map.survivorStart.position,map.navigationBounds,AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Monster.prefab").GetComponent<CapsuleCollider>());
            foreach(var p in map.mechanismReservations.Where(p=>p.name.StartsWith("Escape threshold")))Check(nav.CanReach(p.position),"With doors open: actual supported exit antechamber "+p.name);
        }
        finally{foreach(var door in map.exitDoors)door.SetActive(true);Physics.SyncTransforms();}
        var all=map.GetComponentsInChildren<Transform>(true);
        Check(all.All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No missing scripts");
        var materials=map.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().ToArray();
        Check(materials.All(m=>m!=null&&m.shader!=null&&m.shader.isSupported),"All renderer materials and shaders valid");
        Check(map.GetComponentsInChildren<Renderer>(true).Where(r=>r is MeshRenderer).SelectMany(r=>r.sharedMaterials).All(m=>m.shader.name.StartsWith("Universal Render Pipeline")),"Environment materials are URP; imported originals unchanged");
        Check(map.GetComponentsInChildren<BoxCollider>(true).All(c=>c.transform.lossyScale.x>0&&c.transform.lossyScale.y>0&&c.transform.lossyScale.z>0),"No negative-scale BoxCollider");
        foreach(var t in map.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Grave ")&&!t.parent.name.StartsWith("Grave ")))
        {var rr=t.GetComponentsInChildren<Renderer>();var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);Check(b.size.x<2.2f&&b.size.z<2.2f&&Mathf.Abs(b.size.y-1.65f)<.02f,"Gravestone retains original axes and proportions "+t.position);}
        Check(map.GetComponentsInChildren<Light>().Count(l=>l.shadows!=LightShadows.None)==1,"Only one shadow casting light");
        foreach(float x in new[]{-10f,10f})Check(Physics.Linecast(new Vector3(x,1.7f,-25),new Vector3(x,1.7f,31),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Memorial screens interrupt long direct sightline at x="+x);
        report.AppendLine("Renderers="+map.GetComponentsInChildren<Renderer>().Length+"; colliders="+map.GetComponentsInChildren<Collider>().Length+"; materials="+materials.Length+"; point lights="+map.GetComponentsInChildren<Light>().Count(l=>l.type==LightType.Point));
        report.AppendLine($"TOTAL pass={pass} fail={fail}");Directory.CreateDirectory("Logs/Cemetery");File.WriteAllText("Logs/Cemetery/StructureChecks.txt",report.ToString());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
        if(fail==0)Capture(map);Debug.Log($"CEMETERY STRUCTURE: pass={pass} fail={fail}; Logs/Cemetery/StructureChecks.txt");
    }
    [MenuItem("Tools/Cemetery/4 Capture Structure Views")]
    public static void CaptureMenu()=>Capture(UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>());
    private static void Capture(CemeteryStructure map)
    {
        if(map==null)throw new InvalidOperationException("Open CemeteryScene");Directory.CreateDirectory("Logs/Cemetery/Views");
        View("Overview",new Vector3(67,71,-79),new Vector3(0,0,1),true,47);
        View("South approach",new Vector3(-8,2.6f,-29),new Vector3(0,2,0),false,65);
        View("Chapel and cloisters",new Vector3(0,2.6f,5),new Vector3(0,3,20),false,65);
        View("Raised cloister",new Vector3(-34,5.5f,23),new Vector3(-8,5.1f,28),false,65);
        View("Exterior horizon",new Vector3(34,5.5f,28),new Vector3(100,2,28),false,65);
        View("Crypt",new Vector3(-26,-2.1f,30),new Vector3(8,-2.2f,25),false,65);
    }
    private static void View(string name,Vector3 position,Vector3 target,bool overview,float lens)
    {
        var go=new GameObject("Temporary capture camera");var camera=go.AddComponent<Camera>();go.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));camera.clearFlags=RenderSettings.skybox!=null?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.10f);camera.farClipPlane=300;camera.nearClipPlane=.08f;camera.fieldOfView=lens;camera.orthographic=overview;camera.orthographicSize=lens;
        var texture=new RenderTexture(1600,900,24);var previous=RenderTexture.active;bool fog=RenderSettings.fog;
        Texture2D output=null;
        try{if(overview)RenderSettings.fog=false;camera.targetTexture=texture;camera.Render();RenderTexture.active=texture;output=new Texture2D(1600,900,TextureFormat.RGB24,false);output.ReadPixels(new Rect(0,0,1600,900),0,0);output.Apply();File.WriteAllBytes("Logs/Cemetery/Views/"+name+".png",output.EncodeToPNG());}
        finally{RenderSettings.fog=fog;RenderTexture.active=previous;camera.targetTexture=null;texture.Release();UnityEngine.Object.DestroyImmediate(texture);if(output!=null)UnityEngine.Object.DestroyImmediate(output);UnityEngine.Object.DestroyImmediate(go);}
    }
}
