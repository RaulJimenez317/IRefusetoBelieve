using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    private const string HomePath = "Assets/ModelsHome";
    private static Material homeWood, homeMetal, homePaper;
    private static readonly Dictionary<string, GameObject> HomePrefabs = new();

    [MenuItem("Tools/I Refuse to Believe/Furnish Sect House")]
    public static void FurnishSectHouse()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find("Sect house furnishings") != null)
            throw new InvalidOperationException("Open MansionScene in Edit Mode; furnishings must not exist yet.");
        PreserveOpenScene();
        Directory.CreateDirectory(HomePath); AssetDatabase.Refresh();
        homeWood = HomeMaterial("Aged timber", new Color(.34f,.25f,.16f), Shared + "Floor_Planks025C.mat");
        homeMetal = HomeMaterial("Dark iron", new Color(.14f,.16f,.17f));
        homePaper = HomeMaterial("Old paper and wax", new Color(.65f,.59f,.43f));
        HomePrefabs.Clear();
        foreach (string kind in new[] { "Archive cabinet", "Writing desk", "Meeting bench", "Safe", "Generator", "Bed", "Document stack" })
            HomePrefabs.Add(kind, MakeHomePrefab(kind));
        var root = new GameObject("Sect house furnishings").transform;
        // Perimeter compositions leave the central axes and door approaches free.
        HomeSet("Study records", new Vector3(-19,0,-18), "Writing desk", root);
        HomeSet("Library archive", new Vector3(-20,0,-3), "Archive cabinet", root);
        HomeSet("Library safe", new Vector3(-20,0,3), "Safe", root);
        HomeSet("Chapel meeting", new Vector3(-19,0,12), "Meeting bench", root);
        HomeSet("Chapel records", new Vector3(-12,0,12), "Archive cabinet", root);
        HomeSet("Kitchen supplies", new Vector3(3,0,-18), "Archive cabinet", root);
        HomeSet("Lounge correspondence", new Vector3(19,0,-18), "Writing desk", root);
        HomeSet("Dining meeting", new Vector3(19,0,-3), "Meeting bench", root);
        HomeSet("Rear hall records", new Vector3(3,0,18), "Archive cabinet", root);
        HomeSet("Greenhouse records", new Vector3(19,0,18), "Writing desk", root);
        HomeSet("Guest sleeping place", new Vector3(-18,5.6f,-18), "Bed", root);
        HomeSet("Private lounge bench", new Vector3(18,5.6f,-18), "Meeting bench", root);
        HomeSet("Private study safe", new Vector3(-18,5.6f,18), "Safe", root);
        HomeSet("Upper archive", new Vector3(3,5.6f,18), "Archive cabinet", root);
        HomeSet("Upper stores", new Vector3(18,5.6f,18), "Archive cabinet", root);
        HomeSet("West gallery records", new Vector3(-18,5.6f,3), "Writing desk", root);
        HomeSet("East gallery records", new Vector3(18,5.6f,3), "Archive cabinet", root);
        HomeSet("Front antechamber meeting", new Vector3(-18,0,-31), "Meeting bench", root);
        HomeSet("Front upper sleeping place", new Vector3(-18,5.6f,-31), "Bed", root);
        HomeSet("Basement power location", new Vector3(-19,-5.6f,45), "Generator", root);
        HomeSet("Basement archive", new Vector3(19,-5.6f,45), "Archive cabinet", root);
        foreach (var p in new[] { new Vector3(0,0,21), new Vector3(0,-5.6f,53) })
        {
            var exit = Group("Exit staging - key boards power code required", root);
            for (int i=0;i<3;i++)
            {
                var plank = HomePart(exit,"Removable board - visual only", new Vector3(0,.75f+i*.65f,0),new Vector3(2.8f,.17f,.12f),homeWood);
                plank.transform.localRotation=Quaternion.Euler(0,0,i%2==0?8:-8);
            }
            exit.position=p+Vector3.back*.3f;
            var socket=Group("Keypad placement - power and code pending",exit); socket.localPosition=new Vector3(1.8f,1.4f,0);
            var pad=Place("Assets/Puzzles/Keypad/Prefabs/Keypad.prefab",socket.position,180,new Vector3(0,.45f,0),socket);
            foreach(var behaviour in pad.GetComponentsInChildren<MonoBehaviour>(true)) { behaviour.enabled=false; PrefabUtility.RecordPrefabInstancePropertyModifications(behaviour); }
            var key=Group("Final lock placement",exit); key.localPosition=new Vector3(.9f,1.2f,0);
            Place("Assets/Puzzles/KeysLocks/key_lock/prefab/prf_lock_01.prefab",key.position,180,new Vector3(.18f,0,0),key);
        }
        Physics.SyncTransforms();
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText(HomePath+"/README.md", "# Mobiliario propio provisional\n\nPrefabs construidos con primitivas de Unity: armario de archivo, escritorio, banco, caja fuerte, generador visual, cama y documentos. Material de madera reutilizado desde MansionPrototype; sin modelos de Maps.\n\nPuntos vacíos identifican ubicaciones candidatas de llaves, martillo y pistas: no son ubicaciones aleatorias definitivas ni implementan recogida. Ambas puertas requieren llave final, tablas, energía y código según autorización del usuario. No hay interacción de puzzles nueva.\n\nLa escena existente conserva dependencias previas de Maps: no borrar Maps hasta migrarlas y comprobar referencias. Validación de disposición y recorrido pendiente.\n");
        Debug.Log("HOME FURNISHINGS: " + ValidateCurrent());
    }

    private static Material HomeMaterial(string name, Color tint, string source=null)
    {
        string path=HomePath+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(m!=null)return m;
        m=source==null?new Material(Shader.Find("Universal Render Pipeline/Lit")):new Material(Load<Material>(source));
        m.SetColor("_BaseColor",tint); m.SetFloat("_Smoothness",.12f); AssetDatabase.CreateAsset(m,path); return m;
    }
    private static GameObject HomePart(Transform parent,string name,Vector3 p,Vector3 scale,Material material)
    {
        var o=GameObject.CreatePrimitive(PrimitiveType.Cube); o.name=name; o.transform.SetParent(parent,false);
        o.transform.localPosition=p; o.transform.localScale=scale; o.GetComponent<Renderer>().sharedMaterial=material; return o;
    }
    private static GameObject MakeHomePrefab(string kind)
    {
        string path=HomePath+"/"+kind+".prefab";
        var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path); if(existing!=null)return existing;
        var o=new GameObject(kind); var t=o.transform;
        if(kind=="Archive cabinet")
        {
            foreach(float x in new[]{-.9f,.9f}) HomePart(t,"Carved side post",new Vector3(x,1.15f,0),new Vector3(.16f,2.3f,.55f),homeWood);
            HomePart(t,"Back",new Vector3(0,1.15f,.23f),new Vector3(1.8f,2.3f,.08f),homeWood);
            for(int y=0;y<4;y++) { HomePart(t,"Shelf",new Vector3(0,.15f+y*.68f,0),new Vector3(1.95f,.1f,.6f),homeWood);
                for(int b=0;b<6;b++)HomePart(t,"Bound records",new Vector3(-.7f+b*.25f,.4f+y*.68f,0),new Vector3(.16f,.37f,.32f),b%2==0?homePaper:homeWood); }
        }
        else if(kind=="Writing desk" || kind=="Meeting bench")
        {
            float height=kind=="Writing desk"?.82f:.48f;
            HomePart(t,"Top",new Vector3(0,height,0),new Vector3(2,.12f,.8f),homeWood);
            foreach(float x in new[]{-.8f,.8f})foreach(float z in new[]{-.27f,.27f})HomePart(t,"Leg",new Vector3(x,height/2,z),new Vector3(.12f,height,.12f),homeWood);
            if(kind=="Writing desk")HomePart(t,"Unwritten documents",new Vector3(.4f,.91f,0),new Vector3(.5f,.05f,.35f),homePaper);
        }
        else if(kind=="Safe" || kind=="Generator")
        {
            HomePart(t,"Housing",new Vector3(0,.65f,0),new Vector3(1.2f,1.3f,.8f),homeMetal);
            HomePart(t,"Front panel",new Vector3(0,.7f,-.43f),new Vector3(.95f,.95f,.08f),homeWood);
            for(int i=0;i<4;i++)HomePart(t,kind=="Safe"?"Rivet":"Vent",new Vector3(-.3f+i*.2f,.8f,-.49f),new Vector3(.06f,kind=="Safe"?.06f:.55f,.03f),homeMetal);
            HomePart(t,"Handle",new Vector3(.25f,.55f,-.55f),new Vector3(.08f,.3f,.12f),homeMetal);
        }
        else if(kind=="Bed")
        {
            HomePart(t,"Frame",new Vector3(0,.3f,0),new Vector3(1.5f,.4f,2.3f),homeWood);
            HomePart(t,"Mattress",new Vector3(0,.6f,0),new Vector3(1.35f,.25f,2.1f),homePaper);
            HomePart(t,"Headboard",new Vector3(0,.85f,.99f),new Vector3(1.55f,1.3f,.14f),homeWood);
        }
        else HomePart(t,"Documents",new Vector3(0,.04f,0),new Vector3(.4f,.08f,.3f),homePaper);
        var prefab=PrefabUtility.SaveAsPrefabAsset(o,path); UnityEngine.Object.DestroyImmediate(o); return prefab;
    }
    private static void HomeSet(string name,Vector3 p,string kind,Transform parent)
    {
        var o=(GameObject)PrefabUtility.InstantiatePrefab(HomePrefabs[kind]); o.name=name;
        o.transform.SetParent(parent); o.transform.position=p;
        var point=Group("Future object or clue candidate - no interaction",o.transform); point.localPosition=new Vector3(0,kind=="Safe"?.7f:1f,-.7f);
        PrefabUtility.RecordPrefabInstancePropertyModifications(o.transform);
    }
}
