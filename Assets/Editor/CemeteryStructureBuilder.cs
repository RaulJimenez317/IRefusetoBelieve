using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using TMPro;
using UnityEngine.UI;

/// <summary>Explicit, one-time authoring of a new scene. Never rebuilds or saves an existing map.</summary>
public static class CemeteryStructureBuilder
{
    public const string ScenePath="Assets/Scenes/CemeteryScene.unity";
    public const string Output="Assets/Environments/Cemetery";
    private const string Kit="Assets/Cemetery Kit V1.25/Prefabs/";
    private static Material stone,dark,iron,gold,soil,path,wood,light;
    private static readonly Dictionary<Material,Material> converted=new();
    private static readonly Dictionary<string,GameObject> models=new();
    private static readonly List<CemeteryStructure.Area> areas=new();
    private static readonly List<CemeteryStructure.Route> routes=new();
    private static readonly List<GameObject> exits=new();
    private static Transform root,land,details,markers;
    private static CemeteryStructure layout;
    [MenuItem("Tools/Cemetery/2 Build Independent Cemetery Structure")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save your current scene work and exit Play Mode first.");
        if(File.Exists(ScenePath))throw new InvalidOperationException("CemeteryScene already exists. Its manual edits are protected; do not rebuild it.");
        foreach(string folder in new[]{Output,Output+"/Materials",Output+"/Meshes",Output+"/Prefabs"})Directory.CreateDirectory(folder);
        AssetDatabase.Refresh();converted.Clear();models.Clear();areas.Clear();routes.Clear();exits.Clear();
        stone=Material("Weathered limestone",new Color(.33f,.34f,.33f),"Assets/Scenes/Mansion/StoneWall.mat");
        dark=Material("Ossuary recess",new Color(.075f,.085f,.09f));
        iron=Material("Oxidized iron",new Color(.11f,.14f,.14f));iron.SetFloat("_Metallic",.55f);
        gold=Material("Ceremonial brass",new Color(.42f,.29f,.13f));gold.SetFloat("_Metallic",.6f);
        wood=Material("Undertaker timber",new Color(.16f,.12f,.09f),"Assets/Scenes/Mansion/GardenBark.mat");
        soil=Material("Damp burial ground",new Color(.22f,.25f,.20f),"Assets/TexturasJPG/Materials/Grass003.mat");
        path=Material("Worn processional paving",new Color(.43f,.43f,.39f),"Assets/Scenes/MansionPrototype/Threshold_PavingStones111.mat");
        light=Material("Lantern ember",new Color(.68f,.4f,.13f));light.EnableKeyword("_EMISSION");light.SetColor("_EmissionColor",new Color(1.1f,.44f,.10f));
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        root=new GameObject("Cemetery of the Threshold - structure v1").transform;layout=root.gameObject.AddComponent<CemeteryStructure>();
        land=Group("01 Ground and circulation",root);details=Group("02 Architecture and kit instances",root);markers=Group("04 Future gameplay reservations - no puzzle logic",root);
        CreateModels();Ground();Perimeter();Terraces();Crypt();Districts();Shortcuts();Reservations();Walkthrough();Lighting();
        layout.areas=areas.ToArray();layout.routes=routes.ToArray();layout.exitDoors=exits.ToArray();
        AssetDatabase.SaveAssets();Physics.SyncTransforms();EditorSceneManager.SaveScene(scene,ScenePath);
        Selection.activeGameObject=root.gameObject;SceneView.lastActiveSceneView?.LookAt(new Vector3(0,0,0),Quaternion.Euler(58,35,0),75);
        Debug.Log("Independent CemeteryScene created. Puzzle sockets are reservations only; online/menu flow unchanged.");
    }
    private static Material Material(string name,Color color,string source=null)
    {
        string target=Output+"/Materials/"+name+".mat";var found=AssetDatabase.LoadAssetAtPath<Material>(target);if(found!=null)return found;
        var original=source!=null?AssetDatabase.LoadAssetAtPath<Material>(source):null;
        var m=original!=null?new Material(original):new Material(Shader.Find("Universal Render Pipeline/Lit"));m.name=name;m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.16f);m.enableInstancing=true;AssetDatabase.CreateAsset(m,target);return m;
    }
    private static Transform Group(string name,Transform parent){var t=new GameObject(name).transform;t.SetParent(parent,false);return t;}
    private static GameObject Box(string name,Vector3 p,Vector3 size,Material material,Transform parent,bool collide=true)
    {
        var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,false);go.transform.localPosition=p;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
        if(!collide)UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());go.isStatic=true;return go;
    }
    private static void Beam(string name,Vector3 a,Vector3 b,float width,Material m,Transform parent,bool collide=true)
    {var go=Box(name,(a+b)*.5f,new Vector3(width,width,Vector3.Distance(a,b)),m,parent,collide);go.transform.localRotation=Quaternion.LookRotation(b-a);}
    private static Mesh SaveMesh(string name,List<Vector3> vertices,List<int> indices,List<Vector2> uv=null)
    {
        var mesh=new Mesh{name=name};mesh.SetVertices(vertices);mesh.SetTriangles(indices,0);if(uv!=null)mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Output+"/Meshes/"+name+".asset");return mesh;
    }
    private static GameObject MeshPart(string name,Mesh mesh,Material m,Transform parent,bool collide)
    {var go=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(parent,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=m;if(collide)go.AddComponent<MeshCollider>().sharedMesh=mesh;go.isStatic=true;return go;}
    private static void SaveModel(string name,Transform model,bool meshCollision=false)
    {
        foreach(var set in model.GetComponentsInChildren<MeshRenderer>().GroupBy(r=>r.sharedMaterial).ToArray())
        {
            var inputs=set.Select(r=>new CombineInstance{mesh=r.GetComponent<MeshFilter>().sharedMesh,transform=model.worldToLocalMatrix*r.transform.localToWorldMatrix}).ToArray();
            var mesh=new Mesh{name=name+" - "+set.Key.name};mesh.CombineMeshes(inputs,true,true);mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Output+"/Meshes/"+mesh.name+".asset");
            MeshPart(set.Key.name,mesh,set.Key,model,meshCollision);
            foreach(var r in set)UnityEngine.Object.DestroyImmediate(r.gameObject);
        }
        var saved=PrefabUtility.SaveAsPrefabAsset(model.gameObject,Output+"/Prefabs/"+name+".prefab");models[name]=saved;UnityEngine.Object.DestroyImmediate(model.gameObject);
    }
    private static GameObject Model(string name,Vector3 p,float yaw,Transform parent=null)
    {var go=(GameObject)PrefabUtility.InstantiatePrefab(models[name]);go.transform.SetParent(parent??details,false);go.transform.localPosition=p;go.transform.localRotation=Quaternion.Euler(0,yaw,0);return go;}
    private static void CreateModels()
    {
        var model=Group("Ogival processional arch",root);
        foreach(float x in new[]{-2.15f,2.15f}){Box("Pier",new Vector3(x,1.65f,0),new Vector3(.55f,3.3f,.7f),stone,model,false);Box("Capital",new Vector3(x,3.1f,0),new Vector3(.85f,.25f,1),stone,model,false);}
        var vv=new List<Vector3>();var ii=new List<int>();
        for(int i=0;i<24;i++)
        {
            float a=-2.15f+i*4.3f/24,b=-2.15f+(i+1)*4.3f/24;
            float Y(float x){const float radius=2.8982558f;return 3.15f+Mathf.Sqrt(Mathf.Max(0,radius*radius-Mathf.Pow(Mathf.Abs(x)+radius-2.15f,2)));}
            Quad(vv,ii,new Vector3(a,Y(a),-.35f),new Vector3(b,Y(b),-.35f),new Vector3(b,Y(b)+.38f,-.35f),new Vector3(a,Y(a)+.38f,-.35f));
            Quad(vv,ii,new Vector3(b,Y(b),.35f),new Vector3(a,Y(a),.35f),new Vector3(a,Y(a)+.38f,.35f),new Vector3(b,Y(b)+.38f,.35f));
            Quad(vv,ii,new Vector3(a,Y(a),.35f),new Vector3(b,Y(b),.35f),new Vector3(b,Y(b),-.35f),new Vector3(a,Y(a),-.35f));
            Quad(vv,ii,new Vector3(a,Y(a)+.38f,-.35f),new Vector3(b,Y(b)+.38f,-.35f),new Vector3(b,Y(b)+.38f,.35f),new Vector3(a,Y(a)+.38f,.35f));
        }
        MeshPart("Cut voussoirs",SaveMesh("Ogival voussoirs",vv,ii),stone,model,false);SaveModel("Ogival processional arch",model,true);
        model=Group("Columbarium of sealed niches",root);
        Box("Back wall",new Vector3(0,1.6f,0),new Vector3(7,3.2f,.55f),stone,model,false);
        Box("Plinth",new Vector3(0,.2f,.1f),new Vector3(7.5f,.4f,1),stone,model,false);
        for(int x=0;x<5;x++)for(int y=0;y<3;y++)
        {float px=-2.7f+x*1.35f,py=.7f+y*.85f;Box("Recess",new Vector3(px,py,.285f),new Vector3(1.05f,.6f,.04f),dark,model,false);Box("Niche shelf",new Vector3(px,py-.32f,.4f),new Vector3(1.2f,.09f,.42f),stone,model,false);Box("Inscription tablet",new Vector3(px,py,.32f),new Vector3(.6f,.28f,.04f),iron,model,false);}
        Box("Cornice",new Vector3(0,3.28f,0),new Vector3(7.5f,.22f,.85f),stone,model,false);var collision=model.gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,1.7f,.1f);collision.size=new Vector3(7.5f,3.4f,1);SaveModel("Columbarium of sealed niches",model);
        model=Group("Three leaf memorial",root);
        Box("Lower plinth",new Vector3(0,.15f,0),new Vector3(2.5f,.3f,2.5f),stone,model,false);Box("Upper plinth",new Vector3(0,.45f,0),new Vector3(1.9f,.3f,1.9f),stone,model,false);
        Box("Stela",new Vector3(0,2,0),new Vector3(.75f,2.9f,.7f),stone,model,false);Box("Crown",new Vector3(0,3.45f,0),new Vector3(1.05f,.2f,1.05f),gold,model,false);
        for(int i=0;i<3;i++){var leaf=Box("Fictional ceremonial leaf",new Vector3(Mathf.Sin(i*2.094f)*.36f,3.95f+Mathf.Cos(i*2.094f)*.36f,0),new Vector3(.25f,.85f,.16f),gold,model,false);leaf.transform.localRotation=Quaternion.Euler(0,0,-i*120);}
        collision=model.gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,1.8f,0);collision.size=new Vector3(1.9f,3.6f,1.9f);SaveModel("Three leaf memorial",model);
        model=Group("Drainage crouch culvert",root);
        Box("Vault lintel",new Vector3(0,1.48f,0),new Vector3(3.2f,.36f,4.4f),stone,model,false);
        foreach(float x in new[]{-1.4f,1.4f}){Box("Masonry cheek",new Vector3(x,.65f,0),new Vector3(.4f,1.3f,4.4f),stone,model,false);var c=model.gameObject.AddComponent<BoxCollider>();c.center=new Vector3(x,.65f,0);c.size=new Vector3(.4f,1.3f,4.4f);}
        collision=model.gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,1.48f,0);collision.size=new Vector3(3.2f,.36f,4.4f);SaveModel("Drainage crouch culvert",model);
        model=Group("Votive lantern",root);
        Box("Base",new Vector3(0,.1f,0),new Vector3(.5f,.2f,.5f),iron,model,false);Box("Glass ember",new Vector3(0,.45f,0),new Vector3(.22f,.45f,.22f),light,model,false);
        foreach(float x in new[]{-.19f,.19f})foreach(float z in new[]{-.19f,.19f})Box("Iron rail",new Vector3(x,.45f,z),new Vector3(.045f,.65f,.045f),iron,model,false);
        Box("Cap",new Vector3(0,.82f,0),new Vector3(.56f,.15f,.56f),iron,model,false);SaveModel("Votive lantern",model);
        model=Group("Undertaker covered bench",root);
        Box("Worktop",new Vector3(0,.95f,0),new Vector3(3.2f,.18f,1.25f),wood,model,false);
        foreach(float x in new[]{-1.3f,1.3f})foreach(float z in new[]{-.45f,.45f})Box("Leg",new Vector3(x,.45f,z),new Vector3(.18f,.9f,.18f),wood,model,false);
        foreach(float x in new[]{-1.8f,1.8f})Box("Canopy post",new Vector3(x,1.55f,.7f),new Vector3(.2f,3.1f,.2f),wood,model,false);
        var canopy=Box("Weather cover",new Vector3(0,3,.1f),new Vector3(4.4f,.18f,2.5f),wood,model,false);canopy.transform.localRotation=Quaternion.Euler(8,0,0);
        collision=model.gameObject.AddComponent<BoxCollider>();collision.center=new Vector3(0,.5f,0);collision.size=new Vector3(3.2f,1.1f,1.25f);SaveModel("Undertaker covered bench",model);
    }
    private static void Quad(List<Vector3> v,List<int> t,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
    {int n=v.Count;v.AddRange(new[]{a,b,c,d});t.AddRange(new[]{n,n+1,n+2,n,n+2,n+3});}
    private static void Deck(string name,float x0,float x1,float z0,float z1,float y,Material m,Transform parent)
    {Box(name,new Vector3((x0+x1)/2,y-.2f,(z0+z1)/2),new Vector3(x1-x0,.4f,z1-z0),m,parent);}
    private static void Ground()
    {
        // Full support except the two deliberately open descents; no invisible floor over stairs.
        float[] xs={-40,-28.3f,-23.7f,23.7f,28.3f,40},zs={-35,2,18,35};
        for(int x=0;x<xs.Length-1;x++)for(int z=0;z<zs.Length-1;z++)if(!(z==1&&(x==1||x==3)))Deck("Ground deck",xs[x],xs[x+1],zs[z],zs[z+1],0,soil,land);
        foreach(float x in new[]{-10f,10f})Box("Processional path",new Vector3(x,.012f,0),new Vector3(4,.024f,67),path,land,false);
        foreach(float z in new[]{-25f,0f,31f})Box("Cross path",new Vector3(0,.014f,z),new Vector3(72,.028f,4),path,land,false);
        Box("Central court paving",new Vector3(0,.01f,0),new Vector3(17,.02f,16),path,land,false);
    }
    private static void Perimeter()
    {
        var boundary=Group("Enclosure and opposed escape doors",details);
        foreach(float x in new[]{-40f,40f}){Box("Boundary wall",new Vector3(x,1.8f,0),new Vector3(.65f,3.6f,70),stone,boundary);for(int z=-32;z<=32;z+=8)Box("Wall buttress",new Vector3(x,2,z),new Vector3(1.1f,4,1.2f),stone,boundary);}
        foreach(float z in new[]{-35f,35f})
        {
            foreach(float x in new[]{-21.1f,21.1f})Box("Gate flanking enclosure",new Vector3(x,1.8f,z),new Vector3(37.8f,3.6f,.65f),stone,boundary);
            Model("Ogival processional arch",new Vector3(0,0,z),0,boundary);
            var door=Imported("Assets/Room02/DarkFantasyKit [Free]/Prefabs/Doors and Gates/dfk_door_01.prefab",new Vector3(0,0,z),0,3.25f,boundary);door.name=z<0?"South exit - same mansion door model (not yet connected)":"North exit - same mansion door model (not yet connected)";
            exits.Add(door);
            // Opaque courtyard and real floor beyond each exit, never a door onto a void.
            Deck("Exit antechamber floor",-3.8f,3.8f,z<0?-41:35,z<0?-35:41,0,path,boundary);
            foreach(float x in new[]{-3.8f,3.8f})Box("Antechamber return",new Vector3(x,2,z+(z<0?-3:3)),new Vector3(.4f,4,6),stone,boundary);
            Box("Antechamber back",new Vector3(0,2,z+(z<0?-6:6)),new Vector3(8,4,.4f),dark,boundary);
        }
    }
    private static void Rail(Vector3 a,Vector3 b,Transform parent)
    {Beam("Stone balustrade collision",a+Vector3.up*.65f,b+Vector3.up*.65f,.22f,stone,parent);float n=Mathf.Ceil(Vector3.Distance(a,b)/1.6f);for(int i=0;i<=n;i++)Box("Baluster",Vector3.Lerp(a,b,i/n)+Vector3.up*.55f,new Vector3(.18f,1.1f,.18f),stone,parent);}
    private static void Ramp(string name,Vector3 from,Vector3 to,float width,Transform parent)
    {
        var g=Group(name,parent);float length=Mathf.Abs(to.z-from.z),baseY=Mathf.Min(from.y,to.y)-.4f;float half=width/2;
        var v=new List<Vector3>();var t=new List<int>();
        Vector3 a=new(from.x-half,from.y,from.z),b=new(from.x+half,from.y,from.z),c=new(to.x+half,to.y,to.z),d=new(to.x-half,to.y,to.z);
        Quad(v,t,a,d,c,b);Quad(v,t,new Vector3(a.x,baseY,a.z),a,b,new Vector3(b.x,baseY,b.z));Quad(v,t,new Vector3(d.x,baseY,d.z),new Vector3(c.x,baseY,c.z),c,d);
        Quad(v,t,new Vector3(a.x,baseY,a.z),new Vector3(d.x,baseY,d.z),d,a);Quad(v,t,b,c,new Vector3(c.x,baseY,c.z),new Vector3(b.x,baseY,b.z));
        MeshPart("Solid collision ramp",SaveMesh(name+" ramp",v,t),stone,g,true);
        int steps=Mathf.CeilToInt(Mathf.Abs(to.y-from.y)/.16f);
        for(int i=0;i<steps;i++){float u=(i+.5f)/steps;var p=Vector3.Lerp(from,to,u);Box("Visual tread - smooth ramp collision",p-Vector3.up*.06f,new Vector3(width,.12f,length/steps+.02f),path,g,false);}
        foreach(float side in new[]{-1f,1f})Rail(from+Vector3.right*side*(half+.15f),to+Vector3.right*side*(half+.15f),g);
        Route(name,false,from-Vector3.forward*1.5f,Vector3.Lerp(from,to,.25f),Vector3.Lerp(from,to,.5f),Vector3.Lerp(from,to,.75f),to+Vector3.forward*1.5f);
    }
    private static void Terraces()
    {
        var g=Group("Two raised cloisters and north bridge",land);
        foreach(float sign in new[]{-1f,1f})
        {
            float x0=sign<0?-36:12,x1=sign<0?-12:36;
            Deck("Raised cloister",x0,x1,20,32,3.6f,path,g);
            foreach(float x in new[]{18f,30f})foreach(float z in new[]{22f,30f})Box("Cloister supporting pier",new Vector3(sign*x,1.6f,z),new Vector3(.75f,3.2f,.75f),stone,g);
            foreach(float z in new[]{20f,32f})if(z==32)Rail(new Vector3(x0,3.6f,z),new Vector3(x1,3.6f,z),g);else Rail(new Vector3(sign*31.6f,3.6f,z),new Vector3(sign*16.4f,3.6f,z),g);
            Rail(new Vector3(sign*36,3.6f,20),new Vector3(sign*36,3.6f,32),g);
            Rail(new Vector3(sign*12,3.6f,20),new Vector3(sign*12,3.6f,26),g);Rail(new Vector3(sign*12,3.6f,30),new Vector3(sign*12,3.6f,32),g);
            Ramp(sign<0?"West outer ascent":"East outer ascent",new Vector3(sign*34,0,-4),new Vector3(sign*34,3.6f,20),4,g);
            Ramp(sign<0?"West return ascent":"East return ascent",new Vector3(sign*14,0,6),new Vector3(sign*14,3.6f,20),4,g);
            for(int z=22;z<=30;z+=4){Model("Ogival processional arch",new Vector3(sign*30,3.6f,z),0);Model("Columbarium of sealed niches",new Vector3(sign*23,3.6f,z),0);}
        }
        Deck("North ritual bridge",-12,12,26,30,3.6f,path,g);foreach(float z in new[]{26f,30f})Rail(new Vector3(-12,3.6f,z),new Vector3(12,3.6f,z),g);
        Route("Raised east-west crossing",false,new Vector3(-30,3.6f,28),new Vector3(-18,3.6f,28),new Vector3(-9,3.6f,28),new Vector3(0,3.6f,28),new Vector3(9,3.6f,28),new Vector3(18,3.6f,28),new Vector3(30,3.6f,28));
    }
    private static void Crypt()
    {
        var g=Group("Crypt - two independent stairs and loop",land);Deck("Crypt floor",-30,30,18,32,-4,path,g);
        foreach(float sign in new[]{-1f,1f})
        {
            Ramp(sign<0?"West crypt descent":"East crypt descent",new Vector3(sign*26,0,2),new Vector3(sign*26,-4,18),4,g);
            foreach(float dx in new[]{-2.3f,2.3f})Box("Trench edge guard",new Vector3(sign*26+dx,.55f,10),new Vector3(.16f,1.1f,16),iron,g);
            Box("Crypt end wall",new Vector3(sign*30,-2.2f,25),new Vector3(.4f,3.6f,14),stone,g);
        }
        Box("Crypt north wall",new Vector3(0,-2.2f,32),new Vector3(60,3.6f,.4f),stone,g);
        Box("Crypt south wall",new Vector3(0,-2.2f,18),new Vector3(47.2f,3.6f,.4f),stone,g);
        foreach(float x in new[]{-29.2f,29.2f})Box("Crypt entrance return",new Vector3(x,-2.2f,18),new Vector3(1.6f,3.6f,.4f),stone,g);
        foreach(float x in new[]{-18f,-8f,8f,18f})Model("Columbarium of sealed niches",new Vector3(x,-4,25),90);
        Route("Underground circulation loop",false,new Vector3(-26,-4,20),new Vector3(-26,-4,30.25f),new Vector3(-12,-4,30.25f),new Vector3(0,-4,30.25f),new Vector3(12,-4,30.25f),new Vector3(26,-4,30.25f),new Vector3(26,-4,20),new Vector3(12,-4,20),new Vector3(0,-4,20),new Vector3(-12,-4,20),new Vector3(-26,-4,20));
    }
    private static void Districts()
    {
        Area("South gate forecourt",new Vector3(0,0,-29),new Vector3(26,4,10),new Vector3(0,0,-29));
        Area("West memorial garden",new Vector3(-23,0,-19),new Vector3(20,4,20),new Vector3(-23,0,-25));
        Area("Caretaker archive",new Vector3(24,0,-21),new Vector3(18,5,18),new Vector3(22,0,-25));
        Area("Central memorial court",Vector3.zero,new Vector3(20,5,16),new Vector3(0,0,-8));
        Area("West mausoleum walk",new Vector3(-21,0,0),new Vector3(18,5,12),new Vector3(-21,0,0));
        Area("East burial courts",new Vector3(21,0,0),new Vector3(18,5,12),new Vector3(21,0,0));
        Area("Processional chapel",new Vector3(0,0,17),new Vector3(14,8,16),new Vector3(0,0,12));
        Area("West upper cloister",new Vector3(-24,3.6f,26),new Vector3(24,4,12),new Vector3(-18,3.6f,28));
        Area("East upper cloister",new Vector3(24,3.6f,26),new Vector3(24,4,12),new Vector3(18,3.6f,28));
        Area("Western ossuary",new Vector3(-22,-4,25),new Vector3(16,3.6f,14),new Vector3(-26,-4,29));
        Area("Central crypt",new Vector3(0,-4,25),new Vector3(28,3.6f,14),new Vector3(0,-4,29));
        Area("Eastern ossuary",new Vector3(22,-4,25),new Vector3(16,3.6f,14),new Vector3(26,-4,29));
        Area("North postern approach",new Vector3(0,0,32),new Vector3(22,3,6),new Vector3(0,0,32.5f));
        Model("Three leaf memorial",Vector3.zero,0);
        // Graves are composed in compact courts with cross aisles, not a single empty field.
        foreach(float sign in new[]{-1f,1f})foreach(float z in new[]{-22f,-16f})foreach(float x in new[]{18f,24f,30f})
        {
            var p=new Vector3(x*sign,0,z);Box("Stone burial kerb",p+Vector3.up*.12f,new Vector3(2.2f,.24f,3.3f),stone,details);
            Box("Recessed grave earth",p+Vector3.up*.245f,new Vector3(1.8f,.02f,2.8f),soil,details,false);
            Imported(Kit+"Graves/Gravestones/Grave "+(x==18?1:x==24?7:10)+".prefab",p+Vector3.forward*1.3f,sign<0?15:-15,1.65f,details);
        }
        foreach(float x in new[]{-25f,-17f,17f,25f})Imported(Kit+"Buildings/Small Tomb.prefab",new Vector3(x,0,Mathf.Abs(x)>20?-12:0),x<0?90:-90,3.8f,details);
        Imported(Kit+"Buildings/Chapel 1.prefab",new Vector3(27,0,-27),180,5.8f,details);
        Model("Undertaker covered bench",new Vector3(-29,0,-28),0);Model("Undertaker covered bench",new Vector3(29,0,-9),90);
        foreach(float x in new[]{-20f,20f})Model("Columbarium of sealed niches",new Vector3(x,0,13),0);
        foreach(float x in new[]{-10f,10f})foreach(float z in new[]{-11f,23f})Box("Memorial sightline screen",new Vector3(x,1.3f,z),new Vector3(4.5f,2.6f,.65f),stone,details);
        Chapel();
        for(int i=0;i<10;i++)
        {float z=-30+i*6;Imported(Kit+"Gates, Fences/Fence_1A.prefab",new Vector3(-38,0,z),0,1.7f,details);Imported(Kit+"Gates, Fences/Fence_1A.prefab",new Vector3(38,0,z),0,1.7f,details);}
        foreach(float sign in new[]{-1f,1f})Route(sign<0?"West ground route between exits":"East ground route between exits",false,GroundRoute(sign));
        Route("Central court pursuit loop",false,new Vector3(-10,0,-10),new Vector3(10,0,-10),new Vector3(10,0,5),new Vector3(-10,0,5),new Vector3(-10,0,-10));
    }
    public static Vector3[] GroundRoute(float sign)=>new[]{new Vector3(0,0,-30),new Vector3(sign*10,0,-25),new Vector3(sign*14,0,-15),new Vector3(sign*14,0,-9),new Vector3(sign*10,0,-7),new Vector3(sign*10,0,14),new Vector3(sign*10,0,20),new Vector3(sign*14,0,21.5f),new Vector3(sign*14,0,25.5f),new Vector3(sign*10,0,28),new Vector3(sign*10,0,31),new Vector3(0,0,32.5f)};
    private static void Chapel()
    {
        var g=Group("New open processional chapel",details);
        Deck("Chapel dais",-7,7,9,25,.04f,path,g);
        foreach(float x in new[]{-7f,7f})foreach(var range in new[]{new Vector2(9,14),new Vector2(18,25)})Box("Chapel side wall",new Vector3(x,2.6f,(range.x+range.y)/2),new Vector3(.45f,5.2f,range.y-range.x),stone,g);
        foreach(float z in new[]{9f,25f})
        {Model("Ogival processional arch",new Vector3(0,.04f,z),0,g);foreach(float x in new[]{-4.75f,4.75f})Box("Facade wing",new Vector3(x,2.6f,z),new Vector3(4.5f,5.2f,.45f),stone,g);}
        var v=new List<Vector3>();var t=new List<int>();
        Quad(v,t,new Vector3(-7.5f,5.2f,8.5f),new Vector3(-7.5f,5.2f,25.5f),new Vector3(0,8.6f,25.5f),new Vector3(0,8.6f,8.5f));
        Quad(v,t,new Vector3(0,8.6f,8.5f),new Vector3(0,8.6f,25.5f),new Vector3(7.5f,5.2f,25.5f),new Vector3(7.5f,5.2f,8.5f));
        Quad(v,t,new Vector3(-7.5f,5.2f,8.5f),new Vector3(0,8.6f,8.5f),new Vector3(0,8.6f,25.5f),new Vector3(-7.5f,5.2f,25.5f));
        Quad(v,t,new Vector3(0,8.6f,8.5f),new Vector3(7.5f,5.2f,8.5f),new Vector3(7.5f,5.2f,25.5f),new Vector3(0,8.6f,25.5f));
        MeshPart("New pitched chapel roof",SaveMesh("Chapel roof",v,t),iron,g,true);
        foreach(float z in new[]{11f,15f,19f,23f})foreach(float x in new[]{-7.3f,7.3f})Box("Chapel buttress",new Vector3(x,2.8f,z),new Vector3(.9f,5.6f,.65f),stone,g);
        foreach(float x in new[]{-3.7f,3.7f})foreach(float z in new[]{12f,16f,20f})Imported(Kit+"Church Supplies/Bench 1.prefab",new Vector3(x,.04f,z),0,.95f,g);
        Box("Ceremonial altar",new Vector3(0,.65f,22),new Vector3(3.1f,1.2f,1.1f),stone,g);
        Model("Votive lantern",new Vector3(-1,.95f,22),0,g);Model("Votive lantern",new Vector3(1,.95f,22),0,g);
    }
    private static void Shortcuts()
    {
        foreach(var p in new[]{new Vector3(-22,0,-6),new Vector3(22,0,-6),new Vector3(0,0,-18),new Vector3(0,-4,23)})
        {
            Model("Drainage crouch culvert",p,0);
            foreach(float sign in new[]{-1f,1f})Box("Shortcut wall - standing detour around ends",p+new Vector3(sign*4.5f,.95f,0),new Vector3(5.8f,1.9f,.5f),stone,details);
            Route("Crouch shortcut "+p,true,p-Vector3.forward*3,p-Vector3.forward,p+Vector3.forward,p+Vector3.forward*3);
        }
    }
    private static void Area(string name,Vector3 center,Vector3 size,Vector3 approach)
    {areas.Add(new CemeteryStructure.Area{name=name,bounds=new Bounds(center+Vector3.up*size.y/2,size),approach=Marker(name+" approach",approach)});}
    private static Transform Marker(string name,Vector3 p){var t=Group(name,markers);t.position=p;return t;}
    private static void Route(string name,bool crouch,params Vector3[] points)
    {var g=Group("Route - "+name,markers);var pp=points.Select((p,i)=>{var t=Group("Point "+i,g);t.position=p;return t;}).ToArray();routes.Add(new CemeteryStructure.Route{name=name,crouchOnly=crouch,points=pp});}
    private static void Reservations()
    {
        layout.survivorStart=Marker("Survivor structural start",new Vector3(-10,0,-28));layout.monsterStart=Marker("Monster structural start",new Vector3(10,0,30));
        var points=new List<Transform>{Marker("Safe 1 - archive reservation",new Vector3(-26,0,-25)),Marker("Safe 2 - ossuary reservation",new Vector3(12,-4,29)),Marker("Shared generator reservation",new Vector3(34,0,-9))};
        foreach(float z in new[]{-35f,35f}){float approach=z<0?-32.5f:32.5f;points.Add(Marker("Independent keypad "+z,new Vector3(-2,0,approach)));points.Add(Marker("Boards "+z,new Vector3(2,0,approach)));points.Add(Marker("Key 3 lock "+z,new Vector3(0,0,approach)));points.Add(Marker("Escape threshold "+z,new Vector3(0,0,z+(z<0?-2:2))));}
        layout.mechanismReservations=points.ToArray();
    }
    private static GameObject Imported(string source,Vector3 position,float yaw,float height,Transform parent)
    {
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(source);if(prefab==null)throw new InvalidOperationException("Missing existing asset "+source);
        var wrapper=Group(Path.GetFileNameWithoutExtension(source),parent);wrapper.localPosition=position;wrapper.localRotation=Quaternion.Euler(0,yaw,0);
        // Keep the prefab's original axis conversion (many kit meshes use -90 degrees).
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(wrapper,false);go.transform.localPosition=Vector3.zero;
        var rr=go.GetComponentsInChildren<Renderer>();Bounds b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
        float scale=height/Mathf.Max(.01f,b.size.y);go.transform.localScale*=scale;b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
        go.transform.position+=wrapper.position-new Vector3(b.center.x,b.min.y,b.center.z);
        foreach(var r in rr)
        {
            r.sharedMaterials=r.sharedMaterials.Select(m=>
            {
                if(m==null)return stone;if(m.shader.name.Contains("Universal Render Pipeline"))return m;
                if(converted.TryGetValue(m,out var copy))return copy;
                copy=new Material(Shader.Find("Universal Render Pipeline/Lit")){name="Kit - "+m.name,enableInstancing=true};
                copy.SetTexture("_BaseMap",m.mainTexture);copy.SetColor("_BaseColor",m.HasProperty("_Color")?m.color:Color.white);copy.SetFloat("_Smoothness",.18f);
                if(m.HasProperty("_BumpMap")&&m.GetTexture("_BumpMap")!=null){copy.SetTexture("_BumpMap",m.GetTexture("_BumpMap"));copy.EnableKeyword("_NORMALMAP");}
                string id=AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(m));AssetDatabase.CreateAsset(copy,Output+"/Materials/Kit - "+m.name+" - "+id.Substring(0,8)+".mat");converted[m]=copy;return copy;
            }).ToArray();
            r.gameObject.isStatic=true;
        }
        return wrapper.gameObject;
    }
    private static void Set(UnityEngine.Object target,string property,UnityEngine.Object value){var s=new SerializedObject(target);s.FindProperty(property).objectReferenceValue=value;s.ApplyModifiedPropertiesWithoutUndo();}
    private static void Walkthrough()
    {
        var g=Group("05 Standalone walkthrough - no combat or online session",root);
        var cameraObject=new GameObject("Cemetery walkthrough camera",typeof(Camera),typeof(AudioListener),typeof(FollowCamera));cameraObject.transform.SetParent(g,false);cameraObject.tag="MainCamera";var camera=cameraObject.GetComponent<Camera>();camera.farClipPlane=180;camera.nearClipPlane=.1f;camera.fieldOfView=65;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.055f,.075f,.10f);
        var player=new GameObject("Cemetery walkthrough survivor",typeof(Rigidbody),typeof(CapsuleCollider));player.transform.SetParent(g,false);player.transform.position=layout.survivorStart.position+Vector3.up*1.02f;
        var body=player.GetComponent<Rigidbody>();body.constraints=RigidbodyConstraints.FreezeRotation;body.interpolation=RigidbodyInterpolation.Interpolate;body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        var capsule=player.GetComponent<CapsuleCollider>();capsule.radius=.5f;capsule.height=2;
        player.AddComponent<SurvivorInput>();var motor=player.AddComponent<LocalPlayerMovement>();Set(motor,"movementCamera",camera);
        var set=AssetDatabase.LoadAssetAtPath<SurvivorAnimationSet>("Assets/Characters/Survivors/Duelista/Animations/DuelistaAnimationSet.asset");
        var source=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Characters/Survivor.prefab").GetComponentInChildren<Animator>(true).transform.parent;
        var visual=UnityEngine.Object.Instantiate(source.gameObject,player.transform,false);visual.name="Existing Duelista visual - walkthrough only";var animator=visual.GetComponentInChildren<Animator>();animator.runtimeAnimatorController=set.locomotion;animator.applyRootMotion=false;set.ApplyFace(animator);
        var pivot=Group("Camera posture pivot",player.transform);pivot.localPosition=new Vector3(0,.7f,0);
        var crouch=player.AddComponent<LocalCrouch>();Set(crouch,"cameraPivot",pivot);Set(crouch,"visual",visual.transform);var serialized=new SerializedObject(crouch);serialized.FindProperty("scaleProvisionalVisual").boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();
        var presentation=player.AddComponent<SurvivorPresentation>();Set(presentation,"visual",visual.transform);var driver=player.AddComponent<SurvivorAnimationDriver>();Set(driver,"animator",animator);
        var follow=cameraObject.GetComponent<FollowCamera>();Set(follow,"target",player.transform);Set(follow,"posturePivot",pivot);serialized=new SerializedObject(follow);serialized.FindProperty("thirdPerson").boolValue=true;serialized.ApplyModifiedPropertiesWithoutUndo();
        cameraObject.transform.position=player.transform.position+new Vector3(0,2,-4);cameraObject.transform.LookAt(player.transform.position+Vector3.up*.5f);
        var canvasObject=new GameObject("Walkthrough label",typeof(Canvas),typeof(CanvasScaler));canvasObject.transform.SetParent(g,false);canvasObject.GetComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);
        var text=new GameObject("Structure disclaimer",typeof(RectTransform),typeof(TextMeshProUGUI));text.transform.SetParent(canvasObject.transform,false);var rect=text.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(0,1);rect.pivot=new Vector2(0,1);rect.anchoredPosition=new Vector2(26,-22);rect.sizeDelta=new Vector2(650,90);var label=text.GetComponent<TextMeshProUGUI>();label.text="CEMENTERIO DEL UMBRAL · ESTRUCTURA\nWASD · Shift correr · C agacharse · F1 cursor\nRecorrido independiente; acertijos aún sin conectar";label.fontSize=20;label.color=new Color(.85f,.8f,.68f);label.raycastTarget=false;
    }
    private static void Lighting()
    {
        var g=Group("03 Landmark lighting - capped shadowless locals",root);
        RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.38f,.42f,.49f);RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;RenderSettings.fogColor=new Color(.055f,.075f,.10f);RenderSettings.fogStartDistance=38;RenderSettings.fogEndDistance=120;
        var moon=new GameObject("Moon - single shadow casting light",typeof(Light));moon.transform.SetParent(g,false);moon.transform.rotation=Quaternion.Euler(38,-35,0);var l=moon.GetComponent<Light>();l.type=LightType.Directional;l.color=new Color(.65f,.76f,.9f);l.intensity=1.1f;l.shadows=LightShadows.Soft;
        foreach(var p in new[]{new Vector3(0,2.5f,-30),new Vector3(-24,2.5f,-20),new Vector3(24,2.5f,-20),new Vector3(-20,2.5f,0),new Vector3(20,2.5f,0),new Vector3(0,3,17),new Vector3(-25,6,28),new Vector3(25,6,28),new Vector3(-24,-1.5f,28),new Vector3(0,-1.5f,29),new Vector3(24,-1.5f,28),new Vector3(0,2.5f,33)})
        {var lamp=new GameObject("Warm orientation light",typeof(Light));lamp.transform.SetParent(g,false);lamp.transform.position=p;l=lamp.GetComponent<Light>();l.type=LightType.Point;l.intensity=12;l.range=12;l.color=new Color(1,.59f,.28f);l.shadows=LightShadows.None;Model("Votive lantern",p-Vector3.up*1.8f,0,g);}
    }
}
