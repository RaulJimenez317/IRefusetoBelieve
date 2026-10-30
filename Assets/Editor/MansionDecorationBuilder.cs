using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Explicit, additive scene authoring. Small ornaments deliberately have no colliders.
public static partial class MansionSceneBuilder
{
    private const string DecorPath = "Assets/ModelsHome/Decoration";
    private const string DecorRoot = "House decoration - room compositions";
    private static readonly Dictionary<string, GameObject> DecorModels = new();
    private static Material walnut, brass, linen, burgundy, greenCloth, wax, porcelain, ink, flame, soil;
    private static readonly StringBuilder DecorReport = new();
    private static int decorCount, furnitureCount;

    [MenuItem("Tools/I Refuse to Believe/Decorate Entire House")]
    public static void DecorateEntireHouse()
    {
        var scene = SceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || scene.path != ScenePath || GameObject.Find(DecorRoot) != null)
            throw new InvalidOperationException("Open MansionScene in Edit Mode; decoration must not already exist.");
        PreserveOpenScene();
        Directory.CreateDirectory(DecorPath); AssetDatabase.Refresh();
        walnut = DecorMaterial("Carved walnut", new Color(.35f,.24f,.16f), "Planks025C");
        brass = DecorMaterial("Tarnished brass", new Color(.43f,.30f,.13f), "Metal054C", .55f);
        linen = DecorMaterial("Dusty linen", new Color(.57f,.52f,.39f), "Fabric029");
        burgundy = DecorMaterial("Faded wine fabric", new Color(.27f,.075f,.065f), "Fabric029");
        greenCloth = DecorMaterial("Faded green fabric", new Color(.11f,.19f,.14f), "Fabric029");
        wax = DecorMaterial("Old ivory", new Color(.76f,.70f,.51f));
        porcelain = DecorMaterial("Cracked ceramic tone", new Color(.49f,.48f,.38f));
        ink = DecorMaterial("Charcoal", new Color(.035f,.043f,.046f));
        soil = DecorMaterial("Dry soil", new Color(.14f,.09f,.05f));
        flame = DecorMaterial("Candle glow", new Color(1,.54f,.16f));
        flame.EnableKeyword("_EMISSION"); flame.SetColor("_EmissionColor", new Color(2.5f,1.1f,.2f));
        DecorModels.Clear(); DecorReport.Clear(); decorCount = furnitureCount = 0;
        foreach (string kind in new[] { "Candelabrum", "Reading papers", "Book pile", "Tea service", "Kitchen utensils", "Storage jars", "Potted plant", "Framed silhouette", "Sect relief", "Curtain", "Rug", "Armchair", "Sideboard", "Supply crate", "Meeting lectern", "Coat stand", "Bedding", "Wall clock", "Vase", "Covered furniture" })
            DecorModels.Add(kind, CreateDecorPrefab(kind));
        var root = new GameObject(DecorRoot).transform;
        // Actual room centres and dimensions from the existing builders. Keep the 4 m central axes clear.
        DecorRoom("Study", new Vector3(-16,0,-16),10,10,"study",root);
        DecorRoom("Library", new Vector3(-16,0,0),12,12,"library",root);
        DecorRoom("Chapel", new Vector3(-16,0,16),12,12,"chapel",root);
        DecorRoom("Kitchen", new Vector3(0,0,-16),10,10,"kitchen",root);
        DecorRoom("Central hall", Vector3.zero,16,16,"hall",root);
        DecorRoom("Rear hall", new Vector3(0,0,16),10,10,"hall",root);
        DecorRoom("Lounge", new Vector3(16,0,-16),10,10,"lounge",root);
        DecorRoom("Dining room", new Vector3(16,0,0),12,12,"dining",root);
        DecorRoom("Greenhouse", new Vector3(16,0,16),10,10,"greenhouse",root);
        DecorRoom("Guest bedroom", new Vector3(-15,5.6f,-15),12,12,"bedroom",root);
        DecorRoom("Upper landing", new Vector3(0,5.6f,-15),12,12,"hall",root);
        DecorRoom("Private lounge", new Vector3(15,5.6f,-15),12,12,"lounge",root);
        DecorRoom("Private study", new Vector3(-15,5.6f,15),12,12,"study",root);
        DecorRoom("Archive", new Vector3(0,5.6f,15),12,12,"library",root);
        DecorRoom("Store room", new Vector3(15,5.6f,15),12,12,"store",root);
        DecorRoom("West gallery room", new Vector3(-15,5.6f,0),12,10,"study",root);
        DecorRoom("East gallery room", new Vector3(15,5.6f,0),12,10,"lounge",root);
        DecorRoom("Front antechamber", new Vector3(-15,0,-30.5f),12,15,"chapel",root);
        DecorRoom("Front upper bedroom", new Vector3(-15,5.6f,-30.5f),12,15,"bedroom",root);
        DecorRoom("Basement west storage", new Vector3(-11,-5.6f,45),20,16,"store",root);
        DecorRoom("Basement east storage", new Vector3(11,-5.6f,45),20,16,"store",root);
        DecorateExistingSurfaces(root);
        // Gallery walls: reliefs are above doors and do not narrow the walking space.
        var gallery = Group("Gallery portraits and candles", root);
        foreach(float x in new[]{-15f,0,15f}) foreach(float z in new[]{-9f,9f})
            DecorPlace(x==0?"Sect relief":"Framed silhouette",new Vector3(x,8.9f,z),z<0?0:180,gallery,.65f);
        Physics.SyncTransforms();
        DecorReport.AppendLine("Static ground routes: " + ValidateCurrent());
        DecorReport.AppendLine("Static upper routes: " + ValidateUpperFloor());
        DecorReport.AppendLine($"Placed compositions={decorCount}; collision-checked furniture={furnitureCount}.");
        DecorReport.AppendLine("No new Maps model dependencies. Ornaments have no colliders; furniture uses one fitted box. No puzzle interactions or final lore text added. Runtime and visual inspection follow separately.");
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
        File.WriteAllText(DecorPath+"/PlacementReport.txt",DecorReport.ToString());
        Debug.Log("HOUSE DECORATION: " + DecorReport);
        Selection.activeGameObject = root.gameObject;
    }

    private static Material DecorMaterial(string name, Color color, string texture=null, float metallic=0)
    {
        string path=DecorPath+"/"+name+".mat";
        var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m!=null)return m;
        m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.SetColor("_BaseColor",color);
        m.SetFloat("_Smoothness",.2f); m.SetFloat("_Metallic",metallic);
        if(texture!=null) m.SetTexture("_BaseMap",Load<Texture2D>("Assets/TexturasJPG/"+texture+"_2K-JPG_Color.jpg"));
        AssetDatabase.CreateAsset(m,path); return m;
    }
    private static GameObject DPart(Transform t,string name,Vector3 p,Vector3 size,Material m,PrimitiveType type=PrimitiveType.Cube)
    {
        var o=GameObject.CreatePrimitive(type); o.name=name; o.transform.SetParent(t,false);
        o.transform.localPosition=p; o.transform.localScale=size; o.GetComponent<Renderer>().sharedMaterial=m;
        UnityEngine.Object.DestroyImmediate(o.GetComponent<Collider>()); return o;
    }
    private static void Candle(Transform t,Vector3 p,float height)
    {
        DPart(t,"Brass drip tray",p+Vector3.up*.025f,new Vector3(.18f,.025f,.18f),brass,PrimitiveType.Cylinder);
        DPart(t,"Wax",p+Vector3.up*(height/2+.04f),new Vector3(.065f,height/2,.065f),wax,PrimitiveType.Cylinder);
        DPart(t,"Wick",p+Vector3.up*(height+.04f),new Vector3(.014f,.04f,.014f),ink);
        DPart(t,"Small flame",p+Vector3.up*(height+.09f),new Vector3(.038f,.095f,.038f),flame,PrimitiveType.Sphere);
    }
    private static void Book(Transform t,Vector3 p,float yaw,int index)
    {
        var g=new GameObject("Closed volume").transform;g.SetParent(t,false);g.localPosition=p;g.localRotation=Quaternion.Euler(0,yaw,0);
        DPart(g,"Pages",new Vector3(0,.04f,0),new Vector3(.29f,.065f,.4f),wax);
        foreach(float y in new[]{0f,.08f})DPart(g,"Cover",new Vector3(0,y,0),new Vector3(.32f,.015f,.43f),index%2==0?burgundy:greenCloth);
        DPart(g,"Spine",new Vector3(-.155f,.04f,0),new Vector3(.025f,.08f,.43f),walnut);
    }
    private static GameObject CreateDecorPrefab(string kind)
    {
        string path=DecorPath+"/"+kind+".prefab";
        var found=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(found!=null)return found;
        var o=new GameObject(kind);var t=o.transform;bool solid=false;
        switch(kind)
        {
            case "Candelabrum":
                DPart(t,"Weighted foot",new Vector3(0,.03f,0),new Vector3(.32f,.03f,.32f),brass,PrimitiveType.Cylinder);
                DPart(t,"Stem",new Vector3(0,.2f,0),new Vector3(.05f,.2f,.05f),brass,PrimitiveType.Cylinder);
                DPart(t,"Arms",new Vector3(0,.38f,0),new Vector3(.5f,.04f,.045f),brass);
                Candle(t,new Vector3(-.22f,.4f,0),.2f);Candle(t,new Vector3(.22f,.4f,0),.28f);Candle(t,new Vector3(0,.4f,0),.35f);break;
            case "Book pile":
                for(int i=0;i<4;i++)Book(t,new Vector3(i%2*.03f,i*.095f,0),i*13-15,i);break;
            case "Reading papers":
                Book(t,new Vector3(-.3f,0,.05f),-12,0);
                for(int i=0;i<3;i++) { var sheet=DPart(t,"Unwritten aged sheet",new Vector3(.15f+i*.07f,.005f+i*.007f,.1f),new Vector3(.22f,.003f,.3f),wax);sheet.transform.localRotation=Quaternion.Euler(0,i*18,0); }
                DPart(t,"Ink bottle",new Vector3(.4f,.055f,-.2f),new Vector3(.09f,.055f,.09f),ink,PrimitiveType.Cylinder);
                var pen=DPart(t,"Writing quill",new Vector3(.42f,.17f,-.2f),new Vector3(.018f,.23f,.018f),wax);pen.transform.localRotation=Quaternion.Euler(0,0,-24);break;
            case "Tea service": case "Kitchen utensils":
                DPart(t,"Serving tray",new Vector3(0,.025f,0),new Vector3(.85f,.025f,.5f),brass);
                foreach(float x in new[]{-.27f,.27f}) {
                    DPart(t,"Saucer",new Vector3(x,.055f,0),new Vector3(.24f,.012f,.24f),porcelain,PrimitiveType.Cylinder);
                    DPart(t,"Cup",new Vector3(x,.11f,0),new Vector3(.13f,.05f,.13f),porcelain,PrimitiveType.Cylinder);
                    DPart(t,"Dark cup interior",new Vector3(x,.162f,0),new Vector3(.1f,.003f,.1f),ink,PrimitiveType.Cylinder);
                }
                DPart(t,"Teapot",new Vector3(0,.13f,.15f),new Vector3(.25f,.22f,.25f),kind=="Tea service"?porcelain:brass,PrimitiveType.Sphere);
                DPart(t,"Lid",new Vector3(0,.24f,.15f),new Vector3(.17f,.015f,.17f),brass,PrimitiveType.Cylinder);break;
            case "Storage jars":
                for(int i=0;i<3;i++) { float h=.15f+i*.04f;DPart(t,"Ceramic jar",new Vector3(i*.25f-.25f,h,0),new Vector3(.2f,h,.2f),porcelain,PrimitiveType.Cylinder);DPart(t,"Lid",new Vector3(i*.25f-.25f,h*2+.01f,0),new Vector3(.22f,.015f,.22f),walnut,PrimitiveType.Cylinder); }break;
            case "Potted plant":
                DPart(t,"Terracotta vessel",new Vector3(0,.19f,0),new Vector3(.42f,.19f,.42f),walnut,PrimitiveType.Cylinder);
                DPart(t,"Dry soil",new Vector3(0,.385f,0),new Vector3(.37f,.01f,.37f),soil,PrimitiveType.Cylinder);
                for(int i=0;i<7;i++){float a=i*51*Mathf.Deg2Rad;var leaf=DPart(t,"Wilted leaf",new Vector3(Mathf.Sin(a)*.13f,.57f,Mathf.Cos(a)*.13f),new Vector3(.07f,.45f,.12f),greenCloth,PrimitiveType.Sphere);leaf.transform.localRotation=Quaternion.Euler(22,i*51,28); }break;
            case "Framed silhouette": case "Sect relief":
                DPart(t,"Backing",Vector3.zero,new Vector3(.9f,1.25f,.06f),kind=="Sect relief"?burgundy:greenCloth);
                foreach(float x in new[]{-.48f,.48f})DPart(t,"Frame side",new Vector3(x,0,-.025f),new Vector3(.08f,1.4f,.12f),brass);
                foreach(float y in new[]{-.66f,.66f})DPart(t,"Frame rail",new Vector3(0,y,-.025f),new Vector3(1.04f,.08f,.12f),brass);
                if(kind=="Framed silhouette") {DPart(t,"Anonymous silhouette head",new Vector3(0,.18f,-.06f),new Vector3(.25f,.33f,.025f),ink,PrimitiveType.Sphere);DPart(t,"Anonymous silhouette shoulders",new Vector3(0,-.22f,-.06f),new Vector3(.6f,.43f,.025f),ink,PrimitiveType.Sphere);}
                else { foreach(float x in new[]{-.18f,.18f})DPart(t,"Fictional white throne uprights",new Vector3(x,.06f,-.08f),new Vector3(.05f,.75f,.06f),wax);DPart(t,"Throne seat",new Vector3(0,-.16f,-.1f),new Vector3(.42f,.06f,.08f),wax);DPart(t,"Empty crown",new Vector3(0,.43f,-.08f),new Vector3(.5f,.07f,.06f),wax); }break;
            case "Curtain":
                DPart(t,"Rod",new Vector3(0,1.1f,0),new Vector3(1.4f,.055f,.055f),brass);
                foreach(float sign in new[]{-1f,1f})for(int i=0;i<5;i++)DPart(t,"Hanging fabric fold",new Vector3(sign*(.42f+i*.055f),0,i%2*.045f),new Vector3(.1f,2.1f,.09f),burgundy);break;
            case "Rug":
                DPart(t,"Woven border",new Vector3(0,.006f,0),new Vector3(2.4f,.012f,3.2f),brass);
                DPart(t,"Worn fabric",new Vector3(0,.014f,0),new Vector3(2.27f,.008f,3.07f),burgundy);
                foreach(float x in new[]{-.9f,.9f})DPart(t,"Woven stripe",new Vector3(x,.019f,0),new Vector3(.04f,.002f,2.85f),linen);break;
            case "Armchair":
                solid=true;
                DPart(t,"Seat frame",new Vector3(0,.4f,0),new Vector3(.9f,.13f,.85f),walnut);
                DPart(t,"Cushion",new Vector3(0,.51f,-.02f),new Vector3(.73f,.16f,.72f),burgundy);
                DPart(t,"Tall upholstered back",new Vector3(0,.95f,.33f),new Vector3(.85f,1,.18f),burgundy);
                foreach(float x in new[]{-.44f,.44f}) {DPart(t,"Armrest",new Vector3(x,.69f,0),new Vector3(.12f,.13f,.87f),walnut);foreach(float z in new[]{-.3f,.3f})DPart(t,"Foot",new Vector3(x,.2f,z),new Vector3(.09f,.4f,.09f),walnut);}
                DPart(t,"Carved crest",new Vector3(0,1.5f,.33f),new Vector3(.5f,.13f,.16f),brass);break;
            case "Sideboard":
                solid=true;DPart(t,"Cabinet body",new Vector3(0,.48f,0),new Vector3(1.6f,.9f,.65f),walnut);
                DPart(t,"Overhanging top",new Vector3(0,.98f,0),new Vector3(1.75f,.12f,.76f),walnut);
                foreach(float x in new[]{-.39f,.39f}) {DPart(t,"Inset door",new Vector3(x,.5f,-.34f),new Vector3(.7f,.69f,.04f),greenCloth);DPart(t,"Handle",new Vector3(x,.55f,-.39f),new Vector3(.12f,.035f,.04f),brass);}break;
            case "Supply crate":
                solid=true;DPart(t,"Timber crate",new Vector3(0,.4f,0),new Vector3(.9f,.8f,.8f),walnut);
                foreach(float x in new[]{-.32f,.32f})DPart(t,"Iron band",new Vector3(x,.4f,0),new Vector3(.055f,.82f,.82f),brass);break;
            case "Meeting lectern":
                solid=true;DPart(t,"Base",new Vector3(0,.1f,0),new Vector3(.85f,.2f,.65f),walnut);DPart(t,"Pedestal",new Vector3(0,.65f,0),new Vector3(.25f,1,.3f),walnut);
                var top=DPart(t,"Reading slope",new Vector3(0,1.25f,0),new Vector3(.85f,.1f,.65f),walnut);top.transform.localRotation=Quaternion.Euler(18,0,0);Book(t,new Vector3(0,1.32f,0),0,0);break;
            case "Coat stand":
                solid=true;DPart(t,"Foot",new Vector3(0,.04f,0),new Vector3(.65f,.08f,.65f),walnut);DPart(t,"Post",new Vector3(0,1,0),new Vector3(.08f,1,.08f),walnut,PrimitiveType.Cylinder);
                DPart(t,"Hooks",new Vector3(0,1.7f,0),new Vector3(.7f,.06f,.06f),brass);DPart(t,"Abandoned coat",new Vector3(-.24f,1.15f,0),new Vector3(.32f,1,.18f),greenCloth);break;
            case "Bedding":
                DPart(t,"Folded blanket",new Vector3(0,.04f,0),new Vector3(1.25f,.08f,.75f),greenCloth);
                DPart(t,"Pillow",new Vector3(0,.1f,.85f),new Vector3(.7f,.17f,.4f),linen,PrimitiveType.Sphere);break;
            case "Wall clock":
                DPart(t,"Case",Vector3.zero,new Vector3(.6f,.85f,.15f),walnut);
                DPart(t,"Clock face",new Vector3(0,.1f,-.09f),new Vector3(.48f,.48f,.03f),wax,PrimitiveType.Sphere);
                var hand=DPart(t,"Stopped hand",new Vector3(.06f,.17f,-.12f),new Vector3(.025f,.2f,.01f),ink);hand.transform.localRotation=Quaternion.Euler(0,0,-40);break;
            case "Vase":
                DPart(t,"Vase body",new Vector3(0,.24f,0),new Vector3(.35f,.45f,.35f),porcelain,PrimitiveType.Sphere);
                DPart(t,"Neck",new Vector3(0,.48f,0),new Vector3(.16f,.12f,.16f),porcelain,PrimitiveType.Cylinder);break;
            case "Covered furniture":
                solid=true;DPart(t,"Covered trunk",new Vector3(0,.47f,0),new Vector3(1.3f,.94f,.75f),linen);
                for(int i=0;i<5;i++)DPart(t,"Cloth fold",new Vector3(-.55f+i*.26f,.46f,-.38f),new Vector3(.1f,.92f,.045f),linen);break;
        }
        if(solid) {var bounds=BoundsOf(o);var col=o.AddComponent<BoxCollider>();col.center=bounds.center;col.size=bounds.size;}
        var prefab=PrefabUtility.SaveAsPrefabAsset(o,path); UnityEngine.Object.DestroyImmediate(o);return prefab;
    }

    private static GameObject DecorPlace(string kind,Vector3 p,float yaw,Transform parent,float scale=1)
    {
        var o=(GameObject)PrefabUtility.InstantiatePrefab(DecorModels[kind]);o.transform.SetParent(parent);o.transform.SetPositionAndRotation(p,Quaternion.Euler(0,yaw,0));o.transform.localScale=Vector3.one*scale;
        PrefabUtility.RecordPrefabInstancePropertyModifications(o.transform);decorCount++;return o;
    }
    private static void DecorRoom(string name,Vector3 c,float width,float depth,string theme,Transform parent)
    {
        var room=Group(name+" - "+theme,parent);
        // Wall dressing occupies corners, away from central door openings. Front face points into room.
        foreach(float sign in new[]{-1f,1f})
        {
            DecorPlace(theme=="chapel"?"Sect relief":"Framed silhouette",c+new Vector3(sign*(width/2-1.9f),2.05f,depth/2-.27f),0,room);
            DecorPlace("Curtain",c+new Vector3(sign*(width/2-2.2f),1.55f,-depth/2+.25f),180,room,.78f);
        }
        DecorPlace("Wall clock",c+new Vector3(width/2-.28f,2.3f,depth/2-2),90,room,.8f);
        if(theme!="store" && theme!="greenhouse")DecorPlace("Rug",c+new Vector3(2.7f,.02f,0),0,room,.85f);
        string[] furniture=theme=="store"?new[]{"Supply crate","Covered furniture","Sideboard"}:
            theme=="chapel"?new[]{"Meeting lectern","Sideboard","Armchair"}:
            theme=="kitchen"||theme=="greenhouse"?new[]{"Sideboard","Supply crate","Sideboard"}:
            theme=="hall"?new[]{"Coat stand","Sideboard","Armchair"}:new[]{"Armchair","Sideboard","Covered furniture"};
        int placed=0;
        foreach(string kind in furniture)
        {
            bool done=false;
            foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})foreach(float inset in new[]{1.5f,2.5f})
            {
                if(done)continue;
                Vector3 p=c+new Vector3(sx*(width/2-inset),0,sz*(depth/2-2.1f));
                // Preserve both central walking axes, including a half-metre player radius.
                if(Mathf.Abs(p.x-c.x)<2.2f||Mathf.Abs(p.z-c.z)<2.2f)continue;
                var box=DecorModels[kind].GetComponent<BoxCollider>();float yaw=sz>0?0:180;
                Vector3 center=p+Quaternion.Euler(0,yaw,0)*box.center;
                Physics.SyncTransforms();
                if(Physics.CheckBox(center,box.size/2+new Vector3(.18f,-.025f,.18f),Quaternion.Euler(0,yaw,0),~0,QueryTriggerInteraction.Ignore))continue;
                if(!Physics.Raycast(p+Vector3.up*.2f,Vector3.down,.5f,~0,QueryTriggerInteraction.Ignore))continue;
                var item=DecorPlace(kind,p,yaw,room);furnitureCount++;placed++;done=true;
                if(kind=="Sideboard")
                {
                    string detail=theme=="kitchen"?"Kitchen utensils":theme=="greenhouse"?"Potted plant":theme=="store"?"Storage jars":theme=="dining"||theme=="lounge"?"Tea service":"Reading papers";
                    DecorPlace(detail,p+Vector3.up*1.045f,yaw,room,.8f);
                    DecorPlace("Candelabrum",p+new Vector3(.55f,1.045f,0),yaw,room,.6f);
                }
                if(kind=="Supply crate")DecorPlace(theme=="greenhouse"?"Potted plant":"Storage jars",p+Vector3.up*.81f,yaw,room,.8f);
            }
            if(!done)DecorReport.AppendLine(name+": skipped "+kind+" because no free perimeter footprint was found; existing furniture preserved.");
        }
        DecorReport.AppendLine(name+": wall textiles, art and clock; "+placed+" new free-standing furniture pieces.");
    }
    private static void DecorateExistingSurfaces(Transform root)
    {
        var surfaces=Group("Existing furniture - domestic and archive details",root);
        var home=GameObject.Find("Sect house furnishings");
        if(home!=null)foreach(Transform child in home.transform)
        {
            Vector3 p=child.position;string n=child.name.ToLowerInvariant();
            if(n.Contains("records")||n.Contains("correspondence"))
            {
                // Existing archive cabinets differ in height from desks.
                bool cabinet=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject).Contains("Archive cabinet");
                if(cabinet)continue;
                DecorPlace("Candelabrum",p+new Vector3(-.65f,.89f,0),0,surfaces,.7f);
                DecorPlace("Reading papers",p+new Vector3(0,.89f,0),8,surfaces,.65f);
            }
            if(n.Contains("sleeping place"))DecorPlace("Bedding",p+new Vector3(0,.73f,-.45f),0,surfaces);
            if(n.Contains("safe"))DecorPlace("Book pile",p+new Vector3(0,1.31f,0),17,surfaces,.8f);
            if(n.Contains("meeting"))DecorPlace("Book pile",p+new Vector3(.6f,.55f,0),-20,surfaces,.65f);
        }
        var rooms=GameObject.Find("Rooms - provisional layout");
        if(rooms==null)return;
        foreach(Transform room in rooms.transform)
        foreach(var t in room.GetComponentsInChildren<Transform>())
        {
            if(!t.gameObject.activeInHierarchy)continue;
            if(!(t.name=="tabel"||t.name=="dfk_desk_02"||t.name=="Chapel table - no religious iconography"||t.name.StartsWith("Provisional planting bench")))continue;
            var b=BoundsOf(t.gameObject);if(b.size.x<.5f||b.size.y>1.6f)continue;
            string prop=room.name=="Kitchen"?"Kitchen utensils":room.name=="Greenhouse"?"Potted plant":room.name=="Lounge"||room.name=="Dining Room"?"Tea service":"Reading papers";
            DecorPlace(prop,new Vector3(b.center.x,b.max.y+.015f,b.center.z),0,surfaces,.85f);
            if(b.size.x>1.6f)DecorPlace("Candelabrum",new Vector3(b.min.x+.25f,b.max.y+.015f,b.center.z),0,surfaces,.6f);
        }
    }

    [MenuItem("Tools/I Refuse to Believe/Capture House Decoration")]
    public static void CaptureHouseDecoration()
    {
        if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=ScenePath)throw new InvalidOperationException("Open MansionScene in Edit Mode.");
        Directory.CreateDirectory("Library/DecorationReview");
        var cameraObject=new GameObject("Temporary decoration review camera");var camera=cameraObject.AddComponent<Camera>();camera.CopyFrom(Camera.main);camera.enabled=false;camera.fieldOfView=70;
        var views=new[]{("courtyard",new Vector3(47,3.5f,-13),new Vector3(32,2,13)),("cult",new Vector3(-16,1.8f,14),new Vector3(-19,1.5f,21)),("study",new Vector3(-15,1.8f,-15),new Vector3(-19,1.1f,-18)),("chapel",new Vector3(-16,1.8f,16),new Vector3(-19,1.2f,12)),("kitchen",new Vector3(0,1.8f,-16),new Vector3(3,1,-18)),("upper",new Vector3(15,7.4f,-15),new Vector3(18,6.6f,-18)),("front",new Vector3(-15,1.8f,-30),new Vector3(-19,1,-35)),("basement",new Vector3(-14,-3.8f,44),new Vector3(-19,-4.5f,45))};
        var rt=new RenderTexture(1280,720,24);var old=RenderTexture.active;
        try {foreach(var v in views){camera.transform.position=v.Item2;camera.transform.LookAt(v.Item3);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var texture=new Texture2D(1280,720,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,1280,720),0,0);texture.Apply();File.WriteAllBytes("Library/DecorationReview/"+v.Item1+".png",texture.EncodeToPNG());UnityEngine.Object.DestroyImmediate(texture);}}
        finally{RenderTexture.active=old;camera.targetTexture=null;rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(cameraObject);}
        Debug.Log("Decoration review images saved in Library/DecorationReview.");
    }

    [MenuItem("Tools/I Refuse to Believe/Finish Decoration Details")]
    public static void FinishDecorationDetails()
    {
        var scene=SceneManager.GetActiveScene();var root=GameObject.Find(DecorRoot);
        if(EditorApplication.isPlaying||scene.path!=ScenePath||root==null||root.transform.Find("Finishing details")!=null)throw new InvalidOperationException("Open decorated scene in Edit Mode; details must not already exist.");
        PreserveOpenScene();
        // Textured surfaces were too dark in the captured interiors. Adjust only our own materials.
        foreach(var entry in new[]{("Carved walnut",new Color(.75f,.62f,.48f)),("Faded wine fabric",new Color(.58f,.23f,.20f)),("Faded green fabric",new Color(.30f,.43f,.32f)),("Tarnished brass",new Color(.65f,.49f,.26f))})
        {var m=Load<Material>(DecorPath+"/"+entry.Item1+".mat");m.SetColor("_BaseColor",entry.Item2);EditorUtility.SetDirty(m);}
        var timber=Load<Material>(HomePath+"/Aged timber.mat");timber.SetColor("_BaseColor",new Color(.65f,.5f,.36f));EditorUtility.SetDirty(timber);
        DecorModels.Clear();foreach(string k in new[]{"Candelabrum","Vase","Book pile","Reading papers","Potted plant","Storage jars"})DecorModels[k]=Load<GameObject>(DecorPath+"/"+k+".prefab");
        var details=Group("Finishing details",root.transform);
        var candles=root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Candelabrum").ToArray();
        // Local light pools make actual candle furniture readable, without global lighting changes.
        foreach(var candle in candles)
        {
            var lamp=new GameObject("Candle pool - no shadows").AddComponent<Light>();lamp.transform.SetParent(details);
            lamp.transform.position=candle.position+Vector3.up*.65f;lamp.type=LightType.Point;lamp.color=new Color(1,.66f,.32f);lamp.intensity=1.4f;lamp.range=3.3f;lamp.shadows=LightShadows.None;
        }
        foreach(var cabinet in root.GetComponentsInChildren<Transform>().Where(t=>t.name=="Sideboard").ToArray())
            DecorPlace("Vase",cabinet.TransformPoint(new Vector3(-.55f,1.045f,0)),cabinet.eulerAngles.y,details,.65f);
        var existingRooms=GameObject.Find("Rooms - provisional layout");
        foreach(var shelf in existingRooms.GetComponentsInChildren<Transform>().Where(t=>t.name=="dfk_shelf_01"&&t.gameObject.activeInHierarchy))
        {
            var b=BoundsOf(shelf.gameObject);
            // Dress the top only; do not guess the imported shelf's internal shelf heights.
            DecorPlace("Book pile",new Vector3(b.center.x,b.max.y+.01f,b.center.z),shelf.eulerAngles.y,details,.65f);
        }
        var audit=new StringBuilder("Decoration verification\n");
        root.SetActive(false);Physics.SyncTransforms();
        try
        {
            audit.AppendLine("Without new decoration: "+ValidateUpperFloor());
            foreach(var edge in MansionUpperFloorChecks.UpperEdges())
            {
                var delta=edge.end-edge.start;
                foreach(var hit in Physics.CapsuleCastAll(edge.start+Vector3.up*.55f,edge.start+Vector3.up*1.55f,.5f,delta.normalized,delta.magnitude,~0,QueryTriggerInteraction.Ignore))
                    audit.AppendLine("Existing obstruction: "+edge.name+" -> "+HierarchyPath(hit.transform)+" bounds="+hit.collider.bounds);
            }
        }
        finally{root.SetActive(true);Physics.SyncTransforms();}
        audit.AppendLine("With decoration: "+ValidateUpperFloor());audit.AppendLine(ValidateCurrent());
        AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(scene);
        File.WriteAllText(DecorPath+"/Verification.txt",audit.ToString());Debug.Log(audit.ToString());
    }
}


