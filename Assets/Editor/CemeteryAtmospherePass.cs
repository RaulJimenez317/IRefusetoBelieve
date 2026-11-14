using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>Additive scenery only; never rebuilds, moves or rescales authored furniture/architecture.</summary>
public static class CemeteryAtmospherePass
{
    private const string AddedRoot="06 Cemetery atmosphere - additive perimeter scenery";
    [MenuItem("Tools/Cemetery/14 Refine Shared Tree Silhouette")]
    public static void RefineTrees()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Exit Play Mode first");
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(CemeteryStructureBuilder.Output+"/Meshes/Cypress silhouette.asset");if(existing==null)throw new InvalidOperationException("Apply the additive pass first");
        var mesh=TreeMesh();existing.Clear();existing.vertices=mesh.vertices;existing.triangles=mesh.triangles;existing.uv=mesh.uv;existing.RecalculateNormals();existing.RecalculateBounds();UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);AssetDatabase.SaveAssets();Review();
    }
    [MenuItem("Tools/Cemetery/13 Review Saved Atmosphere")]
    public static void Review()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Preserve unsaved scene work before review");
        var scene=EditorSceneManager.OpenScene(CemeteryStructureBuilder.ScenePath);var root=scene.GetRootGameObjects().First(g=>g.name==AddedRoot);
        var bounds=EnvironmentBounds(scene);float outer=220,west=bounds.min.x-.2f,east=bounds.max.x+.2f,south=bounds.min.z-.2f,north=bounds.max.z+.2f;
        foreach(Transform t in root.transform)
        {
            if(t.name=="Beyond-wall earth west"||t.name=="Beyond-wall earth east"){t.position=new Vector3(t.name.EndsWith("west")?west-outer/2:east+outer/2,-.65f,bounds.center.z);t.localScale=new Vector3(outer,.45f,north-south+outer*2);}
            if(t.name=="Beyond-wall earth north"||t.name=="Beyond-wall earth south"){t.position=new Vector3(bounds.center.x,-.65f,t.name.EndsWith("south")?south-outer/2:north+outer/2);t.localScale=new Vector3(east-west,.45f,outer);}
            if(t.name=="Continuous distant earth below all playable levels")t.localScale=new Vector3(east-west+outer*2,.4f,north-south+outer*2);
        }
        foreach(Transform t in root.transform)if(t.name=="Withered cypress"&&Mathf.Abs(t.position.y)<.001f)t.position+=Vector3.down*.425f;
        EditorSceneManager.SaveScene(scene);CemeteryStructureChecks.Run();
        File.Copy("Logs/Cemetery/Views/Overview.png","Logs/CemeteryPolish/AfterOverview.png",true);File.Copy("Logs/Cemetery/Views/Exterior horizon.png","Logs/CemeteryPolish/AfterHorizon.png",true);
    }
    [MenuItem("Tools/Cemetery/11 Inspect Current Extension")]
    public static void Inspect()
    {
        Directory.CreateDirectory("Logs/CemeteryPolish");var active=SceneManager.GetActiveScene();bool preview=active.path!=CemeteryStructureBuilder.ScenePath;
        var scene=preview?EditorSceneManager.OpenPreviewScene(CemeteryStructureBuilder.ScenePath):active;
        try
        {
            var r=new StringBuilder($"Active scene={active.path}; unsaved={active.isDirty}; inspected saved preview={preview}\n");
            r.AppendLine("Environment bounds="+EnvironmentBounds(scene));
            foreach(var root in scene.GetRootGameObjects()){r.AppendLine(root.name+" position="+root.transform.position+" scale="+root.transform.localScale);foreach(Transform t in root.transform)r.AppendLine("  "+t.name+" position="+t.position+" scale="+t.lossyScale);}
            File.WriteAllText("Logs/CemeteryPolish/Inspection.txt",r.ToString());
        }
        finally{if(preview)EditorSceneManager.ClosePreviewScene(scene);}
    }
    private static Bounds EnvironmentBounds(Scene scene)
    {
        var renderers=scene.GetRootGameObjects().Where(g=>g.name!=AddedRoot).SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).Where(r=>r.GetComponentInParent<LocalPlayerMovement>()==null&&r.GetComponentInParent<MonsterMotor>()==null).ToArray();
        if(renderers.Length==0)throw new InvalidOperationException("No cemetery geometry found");var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b;
    }
    [MenuItem("Tools/Cemetery/12 Apply Additive Atmosphere")]
    public static void Apply()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode||scene.path!=CemeteryStructureBuilder.ScenePath||scene.isDirty)throw new InvalidOperationException("Open your saved CemeteryScene outside Play Mode; preserve manual edits first.");
        if(scene.GetRootGameObjects().Any(g=>g.name==AddedRoot))throw new InvalidOperationException("Atmosphere already exists; do not duplicate it.");
        var before=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).ToDictionary(t=>t,t=>(t.position,t.rotation,t.localScale));
        var bounds=EnvironmentBounds(scene);var root=new GameObject(AddedRoot).transform;var center=new Vector3(bounds.center.x,0,bounds.center.z);
        var stone=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Weathered limestone.mat");
        var earth=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Damp burial ground.mat");
        var bark=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Undertaker timber.mat");
        var iron=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Oxidized iron.mat");
        float west=bounds.min.x-.2f,east=bounds.max.x+.2f,south=bounds.min.z-.2f,north=bounds.max.z+.2f,outer=220;
        Box("Continuous distant earth below all playable levels",new Vector3(center.x,Mathf.Min(-7,bounds.min.y-2),center.z),new Vector3(east-west+outer*2,.4f,north-south+outer*2),earth,root);
        // An apron beyond all current authored bounds prevents exposed map edges from above.
        Box("Beyond-wall earth west",new Vector3(west-outer/2,-.65f,center.z),new Vector3(outer,.45f,north-south+outer*2),earth,root);
        Box("Beyond-wall earth east",new Vector3(east+outer/2,-.65f,center.z),new Vector3(outer,.45f,north-south+outer*2),earth,root);
        Box("Beyond-wall earth south",new Vector3(center.x,-.65f,south-outer/2),new Vector3(east-west,.45f,outer),earth,root);
        Box("Beyond-wall earth north",new Vector3(center.x,-.65f,north+outer/2),new Vector3(east-west,.45f,outer),earth,root);
        var random=new System.Random(14112026);
        for(int i=0;i<36;i++)
        {
            float angle=i*Mathf.PI*2/36;float radius=Mathf.Max(bounds.extents.x,bounds.extents.z)+14+(float)random.NextDouble()*15;
            Vector3 p=center+new Vector3(Mathf.Cos(angle)*radius,0,Mathf.Sin(angle)*radius);
            if(p.x>west-4&&p.x<east+4&&p.z>south-4&&p.z<north+4)continue;
            float h=8+(float)random.NextDouble()*8;Tree(p,h,bark,root);
            if(i%3==0){var hill=GameObject.CreatePrimitive(PrimitiveType.Sphere);hill.name="Distant low ridge";hill.transform.SetParent(root,false);hill.transform.position=p+Vector3.down*3;hill.transform.localScale=new Vector3(18,7,17);hill.GetComponent<MeshRenderer>().sharedMaterial=earth;UnityEngine.Object.DestroyImmediate(hill.GetComponent<Collider>());hill.isStatic=true;}
        }
        // Small tomb-side additions only where the existing floor and free space allow them.
        var map=UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>();int details=0;
        foreach(var grave in map.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Grave ")&&!t.parent.name.StartsWith("Grave ")).ToArray())
        {
            Vector3 candidate=grave.position+Vector3.right*1.4f;
            if(!Physics.Raycast(candidate+Vector3.up*.5f,Vector3.down,out var hit,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||Mathf.Abs(hit.point.y-grave.position.y)>.1f)continue;
            if(Physics.OverlapBox(hit.point+Vector3.up*.3f,new Vector3(.22f,.28f,.22f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Length>0)continue;
            Box("Memorial votive base",hit.point+Vector3.up*.07f,new Vector3(.32f,.14f,.32f),stone,root);Box("Unlit votive vessel",hit.point+Vector3.up*.22f,new Vector3(.17f,.18f,.17f),iron,root);details++;
        }
        string skyPath=CemeteryStructureBuilder.Output+"/Materials/Cemetery night sky.mat";
        var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
        if(sky==null){sky=new Material(Shader.Find("Skybox/Procedural"));sky.name="Cemetery night sky";sky.SetColor("_SkyTint",new Color(.18f,.22f,.30f));sky.SetColor("_GroundColor",new Color(.08f,.10f,.13f));sky.SetFloat("_Exposure",.32f);sky.SetFloat("_AtmosphereThickness",.6f);sky.SetFloat("_SunDisk",0);AssetDatabase.CreateAsset(sky,skyPath);}
        sky.DisableKeyword("_SUNDISK_SIMPLE");sky.DisableKeyword("_SUNDISK_HIGH_QUALITY");sky.EnableKeyword("_SUNDISK_NONE");
        RenderSettings.skybox=sky;RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogStartDistance=Mathf.Max(45,Mathf.Max(bounds.extents.x,bounds.extents.z));RenderSettings.fogEndDistance=RenderSettings.fogStartDistance+90;RenderSettings.fogColor=new Color(.075f,.09f,.12f);
        map.navigationBounds=new Bounds(new Vector3(bounds.center.x,2,bounds.center.z),new Vector3(bounds.size.x+4,22,bounds.size.z+4));EditorUtility.SetDirty(map);
        foreach(var camera in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Camera>())){camera.clearFlags=CameraClearFlags.Skybox;camera.farClipPlane=Mathf.Max(camera.farClipPlane,260);}
        foreach(var original in before)if(original.Key.position!=original.Value.Item1||original.Key.rotation!=original.Value.Item2||original.Key.localScale!=original.Value.Item3)throw new InvalidOperationException("An authored transform changed unexpectedly");
        // Every addition is outside the playable bounds or a tiny non-colliding detail.
        if(root.GetComponentsInChildren<Collider>().Length!=0)throw new InvalidOperationException("Atmosphere must not add gameplay collisions");
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Logs/CemeteryPolish/Applied.txt",$"Preserved original transforms={before.Count}; bounds={bounds}; exterior trees={root.GetComponentsInChildren<Transform>().Count(t=>t.name=="Withered cypress")}; votive groups={details}; added colliders=0\n");
        CemeteryStructureChecks.Run();
    }
    private static void Box(string name,Vector3 position,Vector3 size,Material m,Transform root)
    {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(root,false);go.transform.position=position;go.transform.localScale=size;go.GetComponent<MeshRenderer>().sharedMaterial=m;UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;}
    private static void Tree(Vector3 p,float h,Material material,Transform parent)
    {
        var root=new GameObject("Withered cypress").transform;root.SetParent(parent,false);root.position=p;
        string path=CemeteryStructureBuilder.Output+"/Meshes/Cypress silhouette.asset";var shared=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(shared==null){shared=TreeMesh();AssetDatabase.CreateAsset(shared,path);}
        root.gameObject.AddComponent<MeshFilter>().sharedMesh=shared;root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;root.localScale=Vector3.one*(h/10);root.gameObject.isStatic=true;
    }
    private static Mesh TreeMesh()
    {
        var vertices=new System.Collections.Generic.List<Vector3>();var triangles=new System.Collections.Generic.List<int>();var uv=new System.Collections.Generic.List<Vector2>();
        void Limb(Vector3 a,Vector3 b,float bottom,float top)
        {
            Vector3 direction=(b-a).normalized,axis=Vector3.Cross(direction,Mathf.Abs(direction.y)>.9f?Vector3.right:Vector3.up).normalized,other=Vector3.Cross(direction,axis);int first=vertices.Count;
            for(int ring=0;ring<2;ring++)for(int i=0;i<8;i++){float angle=i*Mathf.PI/4;vertices.Add((ring==0?a:b)+(axis*Mathf.Cos(angle)+other*Mathf.Sin(angle))*(ring==0?bottom:top));uv.Add(new Vector2(i/8f,ring*Vector3.Distance(a,b)*.5f));}
            for(int i=0;i<8;i++){int next=(i+1)%8;triangles.AddRange(new[]{first+i,first+8+next,first+8+i,first+i,first+next,first+8+next});}
        }
        Limb(Vector3.zero,new Vector3(.15f,10,0),.3f,.035f);
        for(int i=0;i<7;i++)
        {float y=2.8f+i*.85f,angle=i*2.4f,length=2.65f-i*.19f;var a=new Vector3(y*.015f,y,0);var b=a+new Vector3(Mathf.Cos(angle)*length,1.45f,Mathf.Sin(angle)*length);Limb(a,b,.14f-i*.012f,.025f);Limb(Vector3.Lerp(a,b,.62f),b+new Vector3(-Mathf.Sin(angle)*.8f,.8f,Mathf.Cos(angle)*.8f),.047f,.009f);}
        var mesh=new Mesh{name="Cemetery connected tapered tree"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
}
