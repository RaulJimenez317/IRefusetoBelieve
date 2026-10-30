using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class MansionSceneBuilder
{
    private const string RepairPath="Assets/ModelsHome/PlacementRepair";
    [MenuItem("Tools/I Refuse to Believe/Clear Basement Furniture Routes")]
    public static void ClearBasementFurnitureRoutes()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode first.");
        PreserveOpenScene();
        foreach(Transform room in GameObject.Find(DecorRoot).transform)
        {
            if(!room.name.StartsWith("Basement"))continue;
            foreach(Transform item in room)
            {
                if(item.position.y>-3.5f||Mathf.Abs(item.position.z-45)<4.5f||item.GetComponent<Renderer>()!=null)continue;
                if(item.name!="Supply crate"&&item.name!="Sideboard"&&item.name!="Covered furniture"&&item.name!="Storage jars"&&item.name!="Candelabrum")continue;
                var p=item.position;p.z=45+Mathf.Sign(p.z-45)*2;item.position=p;PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
        }
        var details=GameObject.Find(DecorRoot).transform.Find("Finishing details");
        foreach(Transform prop in details)if(prop.position.y<-2&&Mathf.Abs(prop.position.z-45)>4.5f)
        {var p=prop.position;p.z=45+Mathf.Sign(p.z-45)*2;prop.position=p;PrefabUtility.RecordPrefabInstancePropertyModifications(prop);}
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
    [MenuItem("Tools/I Refuse to Believe/Light Reworked Chapel")]
    public static void LightReworkedChapel()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Edit Mode only.");
        var root=GameObject.Find("Placement repair - fitted windows and chapel").transform.Find("Chapel - empty throne sanctuary");
        if(root.Find("Sanctuary candle light")!=null)return;
        var surfaces=GameObject.Find(DecorRoot).transform.Find("Existing furniture - domestic and archive details");
        foreach(Transform desk in GameObject.Find("Sect house furnishings").transform)
        {
            if(!PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(desk.gameObject).EndsWith("Writing desk.prefab"))continue;
            foreach(Transform prop in surfaces)
            {
                var d=prop.position-desk.position;
                if(Mathf.Abs(d.x)>.9f||Mathf.Abs(d.z)>.4f||Mathf.Abs(d.y-.89f)>.05f)continue;
                prop.position=desk.position+desk.rotation*d;prop.rotation=desk.rotation*prop.rotation;PrefabUtility.RecordPrefabInstancePropertyModifications(prop);
            }
        }
        LightAt("Sanctuary candle light",new Vector3(-19,1.7f,20.2f),root,4,6);
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
    }
    [MenuItem("Tools/I Refuse to Believe/Repair Windows And Room Dressing")]
    public static void RepairWindowsAndRoomDressing()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying||scene.path!=ScenePath||GameObject.Find("Placement repair - fitted windows and chapel")!=null)throw new InvalidOperationException("Open MansionScene in Edit Mode; repair must not exist yet.");
        PreserveOpenScene();Directory.CreateDirectory(RepairPath);AssetDatabase.Refresh();
        var root=new GameObject("Placement repair - fitted windows and chapel").transform;
        var report=new StringBuilder();
        var decor=GameObject.Find(DecorRoot).transform;
        int retired=0;
        foreach(Transform room in decor)
        foreach(Transform child in room)
        {
            string theme=room.name;
            bool remove=child.name=="Curtain" || child.name=="Wall clock" && !theme.Contains("hall") && !theme.StartsWith("Archive")
                || child.name=="Covered furniture" && !theme.Contains("store") && !theme.Contains("bedroom")
                || child.name=="Armchair" && (theme.Contains("library")||theme.Contains("study")||theme.Contains("kitchen"))
                || child.name=="Framed silhouette" && (theme.Contains("kitchen")||theme.Contains("greenhouse")||theme.Contains("store"));
            if(remove){child.gameObject.SetActive(false);retired++;}
        }
        var oldGlass=GameObject.Find("Finished envelope").transform.Find("Recessed window glazing - no new openings");
        oldGlass.gameObject.SetActive(false);
        var panes=Group("Fitted glazing - window material submeshes",root);
        var curtains=Group("Curtains fitted to actual frames",root);
        var glass=Load<Material>(Output+"/MansionWindowGlass.mat");
        var curtain=Load<GameObject>(DecorPath+"/Curtain.prefab");int count=0;
        var centres=new[]{new Vector3(-16,0,-16),new Vector3(-16,0,0),new Vector3(-16,0,16),new Vector3(0,0,-16),Vector3.zero,new Vector3(0,0,16),new Vector3(16,0,-16),new Vector3(16,0,0),new Vector3(16,0,16),new Vector3(-15,5.6f,-15),new Vector3(15,5.6f,-15),new Vector3(-15,5.6f,15),new Vector3(0,5.6f,15),new Vector3(15,5.6f,15),new Vector3(-15,5.6f,0),new Vector3(15,5.6f,0),new Vector3(-15,0,-30.5f),new Vector3(-15,5.6f,-30.5f)};
        foreach(var renderer in scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>()).ToArray())
        {
            var filter=renderer.GetComponent<MeshFilter>();if(filter==null||filter.sharedMesh==null)continue;
            var mesh=filter.sharedMesh;var materials=renderer.sharedMaterials;
            for(int sub=0;sub<Math.Min(mesh.subMeshCount,materials.Length);sub++)
            {
                if(materials[sub]==null||!materials[sub].name.StartsWith("dfk_window"))continue;
                var vertices=mesh.vertices;var indices=mesh.GetIndices(sub);if(indices.Length==0)continue;
                Bounds b=new Bounds(renderer.transform.TransformPoint(vertices[indices[0]]),Vector3.zero);
                foreach(int index in indices)b.Encapsulate(renderer.transform.TransformPoint(vertices[index]));
                bool alongX=b.size.x>b.size.z;float width=alongX?b.size.x:b.size.z;
                if(width<.15f||b.size.y<.2f){report.AppendLine("Skipped small frame "+HierarchyPath(renderer.transform));continue;}
                Vector3 room=centres.OrderBy(c=>Vector3.Distance(c+Vector3.up*1.8f,b.center)).First();
                Vector3 inward=alongX?new Vector3(0,0,Mathf.Sign(room.z-b.center.z)):new Vector3(Mathf.Sign(room.x-b.center.x),0,0);
                // Bounds belong to the window submesh, not its surrounding wall. Inset within the frame.
                float w=width*.73f,h=b.size.y*.80f;
                var pane=new GameObject("Fitted arched pane "+(++count));pane.transform.SetParent(panes);
                pane.transform.position=new Vector3(b.center.x,b.min.y+b.size.y*.1f,b.center.z);
                pane.transform.rotation=Quaternion.LookRotation(inward,Vector3.up);
                var fitted=new Mesh{name="Arched glazing "+count};var v=new List<Vector3>();
                v.Add(new Vector3(-w/2,0,0));v.Add(new Vector3(w/2,0,0));
                float cap=Mathf.Min(w/2,h*.32f),spring=h-cap;
                for(int i=0;i<=16;i++){float a=i*Mathf.PI/16;v.Add(new Vector3(Mathf.Cos(a)*w/2,spring+Mathf.Sin(a)*cap,0));}
                var triangles=new List<int>();for(int i=1;i<v.Count-1;i++){triangles.Add(0);triangles.Add(i);triangles.Add(i+1);triangles.Add(0);triangles.Add(i+1);triangles.Add(i);}
                fitted.SetVertices(v);fitted.SetTriangles(triangles,0);fitted.SetNormals(Enumerable.Repeat(Vector3.forward,v.Count).ToArray());fitted.RecalculateBounds();
                AssetDatabase.CreateAsset(fitted,RepairPath+"/WindowPane"+count+".asset");pane.AddComponent<MeshFilter>().sharedMesh=fitted;pane.AddComponent<MeshRenderer>().sharedMaterial=glass;
                // Textiles only in domestic rooms, and only where a nearby room centre is credible.
                float distance=Vector3.Distance(new Vector3(room.x,b.center.y,room.z),b.center);
                if(distance<8 && room.y>=0 && !(Mathf.Approximately(room.x,16)&&room.z>10))
                {
                    var drape=(GameObject)PrefabUtility.InstantiatePrefab(curtain);drape.transform.SetParent(curtains);
                    float sy=(b.size.y+.25f)/2.1f;drape.transform.localScale=new Vector3((width+.35f)/1.4f,sy,.65f);
                    drape.transform.rotation=Quaternion.LookRotation(-inward,Vector3.up);
                    drape.transform.position=new Vector3(b.center.x,b.max.y+.12f-1.1f*sy,b.center.z)+inward*(Mathf.Min(b.size.x,b.size.z)/2+.09f);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(drape.transform);
                }
                report.AppendLine(HierarchyPath(renderer.transform)+" window submesh bounds="+b+" pane="+w+" x "+h);
            }
        }
        // Cabinets and writing desks should face into their actual room, rather than all facing south.
        var home=GameObject.Find("Sect house furnishings").transform;
        foreach(Transform item in home)
        {
            string source=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(item.gameObject);
            if(!source.EndsWith("Archive cabinet.prefab")&&!source.EndsWith("Writing desk.prefab"))continue;
            Vector3 c=centres.OrderBy(p=>Vector3.Distance(p,item.position)).First();Vector3 delta=c-item.position;
            float yaw=Mathf.Abs(delta.x)>Mathf.Abs(delta.z)?(delta.x>0?-90:90):(delta.z>0?180:0);
            item.rotation=Quaternion.Euler(0,yaw,0);PrefabUtility.RecordPrefabInstancePropertyModifications(item);
        }
        BuildDistinctChapel(root,report);
        Physics.SyncTransforms();report.AppendLine("Retained inactive duplicate/misaligned ornaments="+retired+"; fitted windows="+count);
        report.AppendLine(ValidateCurrent());report.AppendLine(ValidateUpperFloor());
        EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();File.WriteAllText(RepairPath+"/Inspection.txt",report.ToString());
        Debug.Log("PLACEMENT REPAIR: "+report);
    }

    private static void BuildDistinctChapel(Transform parent,StringBuilder report)
    {
        var chapel=GameObject.Find("Rooms - provisional layout").transform.Find("Chapel");
        var furniture=chapel.Find("Furniture - keep central routes clear");
        foreach(Transform item in furniture)
            if(item.GetComponentInChildren<Renderer>()!=null && BoundsOf(item.gameObject).size.y<2.5f)item.gameObject.SetActive(false);
        var old=GameObject.Find(DecorRoot).transform.Find("Chapel - chapel");if(old!=null)old.gameObject.SetActive(false);
        foreach(string groupName in new[]{"Existing furniture - domestic and archive details","Finishing details"})
        {
            var group=GameObject.Find(DecorRoot).transform.Find(groupName);if(group==null)continue;
            foreach(Transform prop in group)if(prop.position.y<4&&Mathf.Abs(prop.position.x+16)<6&&Mathf.Abs(prop.position.z-16)<6)prop.gameObject.SetActive(false);
        }
        var home=GameObject.Find("Sect house furnishings").transform;
        foreach(Transform item in home)if(item.name.StartsWith("Chapel"))item.gameObject.SetActive(false);
        var root=Group("Chapel - empty throne sanctuary",parent);
        walnut=Load<Material>(DecorPath+"/Carved walnut.mat");wax=Load<Material>(DecorPath+"/Old ivory.mat");brass=Load<Material>(DecorPath+"/Tarnished brass.mat");
        foreach(float x in new[]{-19f,-13f})foreach(float z in new[]{13f,18f})
        {
            var pew=new GameObject("Chapel pew").transform;pew.SetParent(root);pew.position=new Vector3(x,0,z);
            DPart(pew,"Seat",new Vector3(0,.48f,0),new Vector3(2,.14f,.75f),walnut);
            DPart(pew,"High back",new Vector3(0,.9f,-.32f),new Vector3(2,1,.12f),walnut);
            foreach(float side in new[]{-.8f,.8f})DPart(pew,"Carved support",new Vector3(side,.27f,0),new Vector3(.14f,.54f,.7f),walnut);
            var box=pew.gameObject.AddComponent<BoxCollider>();box.center=new Vector3(0,.7f,0);box.size=new Vector3(2,1.4f,.82f);
        }
        var altar=new GameObject("White throne devotional table").transform;altar.SetParent(root);altar.position=new Vector3(-19,0,20.4f);
        DPart(altar,"Stone table",new Vector3(0,.95f,0),new Vector3(2,.18f,.85f),wax);
        foreach(float x in new[]{-.7f,.7f})DPart(altar,"Pedestal",new Vector3(x,.45f,0),new Vector3(.3f,.9f,.65f),wax);
        var ac=altar.gameObject.AddComponent<BoxCollider>();ac.center=new Vector3(0,.52f,0);ac.size=new Vector3(2,1.05f,.85f);
        var throne=new GameObject("Empty white throne - fictional cult").transform;throne.SetParent(root);throne.position=new Vector3(-19,0,21.5f);
        DPart(throne,"Seat",new Vector3(0,.6f,0),new Vector3(1.1f,.18f,.6f),wax);
        DPart(throne,"Tall back",new Vector3(0,1.55f,.24f),new Vector3(1.1f,2.3f,.15f),wax);
        foreach(float x in new[]{-.57f,.57f})DPart(throne,"Throne upright",new Vector3(x,1.4f,.2f),new Vector3(.1f,2.8f,.16f),brass);
        var tc=throne.gameObject.AddComponent<BoxCollider>();tc.center=new Vector3(0,1.4f,0);tc.size=new Vector3(1.25f,2.8f,.7f);
        DecorModels.Clear();foreach(string k in new[]{"Candelabrum","Rug","Reading papers","Sect relief"})DecorModels[k]=Load<GameObject>(DecorPath+"/"+k+".prefab");
        foreach(float x in new[]{-19.65f,-18.35f})DecorPlace("Candelabrum",new Vector3(x,1.05f,20.4f),0,root,.8f);
        DecorPlace("Reading papers",new Vector3(-19,1.05f,20.4f),0,root,.65f);
        DecorPlace("Rug",new Vector3(-19,.02f,19.8f),0,root,.65f);
        report.AppendLine("Chapel: four pews, devotional table and empty white throne; central axes x=-16 and z=16, basement approach and west stair retained clear. Original furniture retained inactive.");
    }
}
