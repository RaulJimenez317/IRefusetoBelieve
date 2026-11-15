using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

public static class MechanismRevisionSetup
{
    static string Folder="Logs/MechanismRevision";
    static Bounds Geometry(GameObject go)
    {var rr=go.GetComponentsInChildren<Renderer>(true);var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);return b;}
    static Transform Marker(Transform parent,string name,Vector3 position)
    {var t=new GameObject(name).transform;t.SetParent(parent,true);t.position=position;return t;}
    static void Guard()
    {if(EditorApplication.isPlayingOrWillChangePlaymode||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save work and exit Play Mode first");}
    static GameObject Part(Transform parent,string name,Vector3 position,Vector3 size,Material material)
    {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,true);go.transform.position=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;return go;}
    static float Extent(Bounds b,Vector3 direction)=>Mathf.Abs(direction.x)*b.extents.x+Mathf.Abs(direction.z)*b.extents.z;
    static Vector3 FloorAt(Vector3 hint)
    {
        var hits=Physics.RaycastAll(hint+Vector3.up*.8f,Vector3.down,1.8f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!MansionWalkability.Actor(h.collider)&&h.normal.y>.95f).OrderBy(h=>Mathf.Abs(h.point.y-hint.y)).ToArray();
        if(hits.Length==0)throw new InvalidOperationException("Missing real floor "+hint);return hits[0].point;
    }
    [MenuItem("Tools/Map Revision/4 Check Keypad Facing And Wall Mounts")]
    public static void MountVisibleFaces()
    {
        Guard();var report=new StringBuilder();
        foreach(int map in new[]{0,1})
        {
            var scene=EditorSceneManager.OpenScene(GameMaps.Path(map));var round=Object.FindAnyObjectByType<LocalSeriesSession>().RoundTemplate;round.SetActive(true);var world=round.GetComponentInChildren<MansionPuzzleWorld>();Physics.SyncTransforms();
            foreach(var code in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.CodeLock))
            {
                var model=code.transform.Find("URP keypad - shared puzzle presentation");var before=Geometry(model.gameObject).center;
                var inward=Vector3.ProjectOnPlane(code.approach.position-code.Point,Vector3.up).normalized;
                // The existing asset faces local -Z (as does its world-space text Canvas).
                model.rotation=Quaternion.LookRotation(-inward);model.position+=before-Geometry(model.gameObject).center;Physics.SyncTransforms();
                var hit=Physics.RaycastAll(before+inward*2,-inward,4,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    .Where(h=>!MansionWalkability.Actor(h.collider)&&!h.transform.IsChildOf(code.transform)).OrderBy(h=>h.distance).ToArray();
                if(hit.Length>0)
                {
                    var surface=hit[0].point;var delta=surface+inward*.35f-before;code.transform.position+=delta;
                    report.AppendLine("Mounted "+map+"/"+code.index+" ahead of "+hit[0].collider.name+" by "+delta);
                }
                var b=Geometry(model.gameObject);code.interactionPoint.position=b.center+inward*(Extent(b,inward)+.03f);
                code.approach.position=FloorAt(new Vector3(b.center.x,code.approach.position.y,b.center.z)+inward*1.1f);
            }
            Physics.SyncTransforms();round.SetActive(false);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        File.WriteAllText(Folder+"/VisibleMounts.txt",report.ToString());
    }
    [MenuItem("Tools/Map Revision/3 Validate And Capture Corrected Mechanisms")]
    public static void Validate()
    {
        Guard();Directory.CreateDirectory(Folder+"/Views");var report=new StringBuilder();int checks=0;
        void Check(bool ok,string message){report.AppendLine((ok?"PASS ":"FAIL ")+message);File.WriteAllText(Folder+"/Validation.txt",report.ToString());if(!ok)throw new InvalidOperationException(message);checks++;}
        foreach(int map in new[]{0,1})
        {
            var scene=EditorSceneManager.OpenScene(GameMaps.Path(map));var session=Object.FindAnyObjectByType<LocalSeriesSession>();var root=session.RoundTemplate;Check(!root.activeSelf,"Inactive round template "+map);root.SetActive(true);Physics.SyncTransforms();
            try
            {
                var world=root.GetComponentInChildren<MansionPuzzleWorld>();var monster=root.GetComponentInChildren<MonsterMotor>();
                var walk=new MansionWalkability(monster.transform.position-Vector3.up,world.navigationBounds);
                Check(world.points.Length==(map==0?52:26)&&world.mechanisms.Length==11,"Original point/mechanism counts "+map);
                foreach(var p in world.points){Check(p.IsValid(),"Real support and volume "+map+" "+p.room+"/"+p.name);Check(walk.CanReach(p.approach.position),"Connected pickup approach "+map+" "+p.room+"/"+p.name);}
                foreach(var t in world.mechanisms)
                {
                    Check(walk.CanReach(t.approach.position),"Connected mechanism "+map+" "+t.label);
                    Check((t.Point-(t.approach.position+Vector3.up*1.31f)).sqrMagnitude<2.2f*2.2f,"Interaction marker within real standing reach "+map+" "+t.label);
                    if(t.kind==MansionPuzzleTarget.Kind.CodeLock)
                    {
                        var view=t.GetComponent<PuzzleKeypadPresentation>();Check(view!=null&&view.world==world&&view.target==t&&view.display!=null,"Shared state/display binding "+map+" "+t.index);
                        var imported=t.GetComponentsInChildren<Transform>(true).FirstOrDefault(c=>c.name=="URP keypad - shared puzzle presentation");
                        Check(imported!=null&&PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(imported.gameObject)=="Assets/Puzzles/Keypad/Prefabs/Keypad.prefab","Real existing URP keypad prefab "+map+" "+t.index);
                        Check(imported.GetComponentsInChildren<MonoBehaviour>(true).Where(c=>c!=null&&c.GetType().Namespace=="NavKeypad").All(c=>!c.enabled),"No parallel imported code authority "+map+" "+t.index);
                    }
                    if(t.kind is MansionPuzzleTarget.Kind.CodeLock or MansionPuzzleTarget.Kind.Generator)
                    {
                        var previous=world.player.transform.position;var capsule=world.player.GetComponent<CapsuleCollider>();
                        try{world.player.transform.position=t.approach.position+Vector3.up*(capsule.height*.5f+.06f)-capsule.center;Physics.SyncTransforms();Check(world.Reach(t),"Real unobstructed use from standing approach "+map+" "+t.label);}
                        finally{world.player.transform.position=previous;Physics.SyncTransforms();}
                    }
                }
                if(map==1)
                {
                    foreach(var door in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Door))
                    {
                        var db=Geometry(door.blockers[0]);var boards=world.mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.Boards&&t.index==door.index);var bb=Geometry(boards.blockers[0]);
                        foreach(var collider in door.blockers[0].GetComponentsInChildren<Collider>())if(collider.enabled&&!collider.isTrigger)
                            Check(Vector3.ProjectOnPlane(collider.bounds.center-db.center,Vector3.up).magnitude<.65f,"Physical door collider follows actual moved leaf "+door.index+" "+collider.name);
                        Check(Vector3.ProjectOnPlane(bb.center-db.center,Vector3.up).magnitude<.6f,"Boards beside actual leaf, not the old pivot "+door.index);
                        Check(door.blockers.Skip(1).All(g=>Vector3.ProjectOnPlane(Geometry(g).center-db.center,Vector3.up).magnitude<.6f),"Padlock attached to real leaf "+door.index);
                        Check(door.transform.parent.name.StartsWith("Exit assembly")&&boards.transform.parent==door.transform.parent,"Whole exit can be moved as one assembly "+door.index);
                        var normal=Vector3.ProjectOnPlane(door.approach.position-db.center,Vector3.up).normalized;
                        Capture("Cemetery gate "+door.index,new Vector3(db.center.x,door.approach.position.y,db.center.z)+normal*5.5f+Vector3.up*2,db.center);
                    }
                    var gen=world.mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.Generator);var panel=gen.GetComponentsInChildren<Renderer>().First(r=>r.name=="Front panel");
                    Check(Vector3.Distance(panel.bounds.ClosestPoint(gen.Point),gen.Point)<.12f,"Fuse interaction socket is on the actual generator panel");
                    var inward=Vector3.ProjectOnPlane(gen.approach.position-gen.Point,Vector3.up).normalized;
                    Capture("Generator front",gen.approach.position+inward*2+Vector3.up*1.7f,gen.Point);
                }
                else
                {
                    var code=world.mechanisms.First(t=>t.kind==MansionPuzzleTarget.Kind.CodeLock);var away=Vector3.ProjectOnPlane(code.approach.position-code.Point,Vector3.up).normalized;
                    Capture("Mansion keypad",code.approach.position+away*.8f+Vector3.up*1.65f,code.Point);
                }
                Check(root.GetComponentsInChildren<Transform>().All(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)==0),"No missing scripts "+map);
            }
            finally{root.SetActive(false);EditorSceneManager.SaveScene(scene);}
        }
        report.AppendLine("TOTAL "+checks+" PASS");File.WriteAllText(Folder+"/Validation.txt",report.ToString());
    }
    static void Capture(string name,Vector3 position,Vector3 target)
    {
        var go=new GameObject("Temporary mechanism view");var camera=go.AddComponent<Camera>();go.transform.SetPositionAndRotation(position,Quaternion.LookRotation(target-position));camera.fieldOfView=65;camera.nearClipPlane=.05f;camera.farClipPlane=250;camera.clearFlags=RenderSettings.skybox!=null?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.04f,.05f,.07f);
        var previous=RenderTexture.active;var rt=RenderTexture.GetTemporary(1280,720,24);camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;
        var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes(Folder+"/Views/"+name+".png",image.EncodeToPNG());
        RenderTexture.active=previous;camera.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(image);Object.DestroyImmediate(go);
    }
    [MenuItem("Tools/Map Revision/2 Apply Physical Mechanism Corrections")]
    public static void Apply()
    {
        Guard();Directory.CreateDirectory(Folder);var report=new StringBuilder();
        foreach(int map in new[]{0,1})
        {
            var scene=EditorSceneManager.OpenScene(GameMaps.Path(map));var session=Object.FindAnyObjectByType<LocalSeriesSession>();var round=session.RoundTemplate;round.SetActive(true);Physics.SyncTransforms();
            var world=round.GetComponentInChildren<MansionPuzzleWorld>();
            var stone=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Weathered limestone.mat");
            var metal=AssetDatabase.LoadAssetAtPath<Material>("Assets/Puzzles/Keypad/Materials/keypad_panelmaterial_urp.mat")??stone;
            try
            {
                foreach(var door in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Door))
                {
                    var bounds=Geometry(door.blockers[0]);var center=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
                    Vector3 inward=bounds.size.x>bounds.size.z?Vector3.forward:Vector3.right;
                    if(map==0)inward=Vector3.back;
                    else if(Vector3.Dot(world.navigationBounds.center-center,inward)<0)inward=-inward;
                    center=FloorAt(center+inward*1.5f)-inward*1.5f;
                    var side=Vector3.Cross(Vector3.up,inward);
                    Transform parent=world.transform;
                    if(map==1)
                    {
                        string name="Exit assembly "+door.index+" - move this whole group";
                        parent=world.transform.Find(name)??Marker(world.transform,name,center);
                        door.transform.SetParent(parent,true);
                        foreach(var hardware in door.blockers.Skip(1))
                        {hardware.transform.SetParent(parent,true);var hb=Geometry(hardware);hardware.transform.position+=center+Vector3.up*1.3f+inward*(Extent(bounds,inward)+.09f)-hb.center;}
                        var boards=world.mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.Boards&&t.index==door.index);
                        foreach(var r in boards.GetComponentsInChildren<MeshRenderer>(true))if(r.name=="Breakable plank")
                        {var scale=r.transform.localScale;scale.x=Extent(bounds,side)*2+.12f;r.transform.localScale=scale;}
                        var bb=Geometry(boards.blockers[0]);boards.transform.position+=center+Vector3.up*bb.center.y+inward*(Extent(bounds,inward)+.16f)-bb.center;
                        boards.transform.SetParent(parent,true);
                        // Keep all three planks close to the actual leaf, including the manually extended south gate.
                        boards.approach.SetParent(parent,true);boards.approach.position=FloorAt(center+inward*1.5f);
                        boards.interactionPoint.SetParent(parent,true);boards.interactionPoint.position=center+Vector3.up*1.2f+inward*(Extent(bounds,inward)+.24f);
                        door.approach.SetParent(parent,true);door.approach.position=FloorAt(center+inward*1.55f);
                        door.interactionPoint.SetParent(parent,true);door.interactionPoint.position=center+Vector3.up*1.25f+inward*(Extent(bounds,inward)+.2f);
                        var exit=world.mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.Exit&&t.index==door.index);
                        exit.transform.SetParent(parent,true);exit.approach.SetParent(parent,true);exit.interactionPoint.SetParent(parent,true);
                        exit.approach.position=FloorAt(center+inward*1.5f);exit.interactionPoint.position=center+Vector3.up-inward*.22f;
                        report.AppendLine("Cemetery exit "+door.index+" real leaf="+bounds+" approach="+door.approach.position);
                    }
                    var code=world.mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.CodeLock&&t.index==door.index);
                    MountKeypad(world,code,parent,center,inward,side,Extent(bounds,side)+.45f,metal,report);
                }
                if(map==1)PlaceGenerator(world,report);
                Physics.SyncTransforms();
                var walk=new MansionWalkability(round.GetComponentInChildren<MonsterMotor>().transform.position-Vector3.up,world.navigationBounds);
                foreach(var target in world.mechanisms)if(!walk.CanReach(target.approach.position))throw new InvalidOperationException("Corrected mechanism approach is not connected: "+target.label+" "+target.approach.position);
                round.SetActive(false);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
                report.AppendLine("Saved "+GameMaps.Name(map));
            }
            catch(Exception e){report.AppendLine("EXCEPTION "+e);round.SetActive(false);File.WriteAllText(Folder+"/Corrections.txt",report.ToString());EditorSceneManager.OpenScene(GameMaps.Path(map));throw;}
        }
        File.WriteAllText(Folder+"/Corrections.txt",report.ToString());
    }
    static void MountKeypad(MansionPuzzleWorld world,MansionPuzzleTarget code,Transform parent,Vector3 center,Vector3 inward,Vector3 side,float offset,Material metal,StringBuilder report)
    {
        if(code.GetComponent<PuzzleKeypadPresentation>()!=null){report.AppendLine("Retained mounted keypad "+code.label);return;}
        // Preserve the previous primitive presentation, but make it inactive. Never edit the imported prefab.
        var backup=new GameObject("Previous keypad presentation - inactive");backup.transform.SetParent(code.transform,true);
        foreach(var renderer in code.GetComponentsInChildren<Renderer>(true))if(renderer.transform!=code.transform)renderer.transform.SetParent(backup.transform,true);else renderer.enabled=false;
        foreach(var col in code.GetComponentsInChildren<Collider>(true))col.enabled=false;
        backup.SetActive(false);code.transform.localScale=Vector3.one;
        var front=center+side*offset+inward*.28f;
        var floor=FloorAt(front+inward*1.3f);
        code.transform.SetParent(parent,true);code.transform.SetPositionAndRotation(new Vector3(front.x,floor.y,front.z),Quaternion.identity);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Puzzles/Keypad/Prefabs/Keypad.prefab");
        var model=(GameObject)PrefabUtility.InstantiatePrefab(prefab);model.name="URP keypad - shared puzzle presentation";
        model.transform.rotation=Quaternion.LookRotation(-inward);var mb=Geometry(model);model.transform.localScale*=.5f/mb.size.y;mb=Geometry(model);
        model.transform.position+=new Vector3(front.x,floor.y+1.3f,front.z)-mb.center;model.transform.SetParent(code.transform,true);
        foreach(var behaviour in model.GetComponentsInChildren<MonoBehaviour>(true))if(behaviour!=null&&behaviour.GetType().Namespace=="NavKeypad")behaviour.enabled=false;
        foreach(var col in model.GetComponentsInChildren<Collider>(true))col.enabled=false;
        Part(code.transform,"Keypad mounting post",new Vector3(front.x,floor.y+.6f,front.z)-inward*.08f,new Vector3(.1f,1.2f,.1f),metal);
        // Mansion legacy approach transforms are shared with doors/boards: never move those references.
        code.approach=Marker(parent,"Keypad approach "+code.index,floor);
        code.interactionPoint=Marker(parent,"Keypad face "+code.index,new Vector3(front.x,floor.y+1.3f,front.z)+inward*.07f);
        var view=code.gameObject.AddComponent<PuzzleKeypadPresentation>();view.world=world;view.target=code;view.display=model.GetComponentInChildren<TMPro.TMP_Text>(true);
        if(view.display!=null){view.display.text="----";view.display.enableAutoSizing=true;view.display.fontSizeMin=8;view.display.fontSizeMax=view.display.fontSize;}
        report.AppendLine("Real keypad "+GameMaps.Name(GameMaps.Cemetery?1:0)+" route "+code.index+" "+Geometry(model)+" approach="+floor);
    }
    static void PlaceGenerator(MansionPuzzleWorld world,StringBuilder report)
    {
        var generator=world.mechanisms.Single(t=>t.kind==MansionPuzzleTarget.Kind.Generator);
        var oldPosition=generator.transform.position;var oldRotation=generator.transform.rotation;
        var walls=Object.FindObjectsByType<Collider>().Where(c=>!c.transform.IsChildOf(world.transform)&&!MansionWalkability.Actor(c)&&c.bounds.size.y>1.9f&&(c.bounds.size.x<.8f&&c.bounds.size.z>6||c.bounds.size.z<.8f&&c.bounds.size.x>6))
            .OrderBy(c=>(c.ClosestPoint(oldPosition+Vector3.up)-oldPosition-Vector3.up).sqrMagnitude).ToArray();
        foreach(var wall in walls)
        {
            var wb=wall.bounds;bool xwall=wb.size.x<wb.size.z;Vector3 inward=xwall?Vector3.right:Vector3.forward;
            if(Vector3.Dot(world.navigationBounds.center-wb.center,inward)<0)inward=-inward;
            generator.transform.SetPositionAndRotation(oldPosition,Quaternion.LookRotation(-inward));var gb=Geometry(generator.gameObject);float along=xwall?gb.extents.z:gb.extents.x;
            if((xwall?wb.size.z:wb.size.x)<along*2+.5f)continue;
            var plane=oldPosition;
            if(xwall){plane.x=inward.x>0?wb.max.x:wb.min.x;plane.z=Mathf.Clamp(plane.z,wb.min.z+along+.25f,wb.max.z-along-.25f);}else{plane.z=inward.z>0?wb.max.z:wb.min.z;plane.x=Mathf.Clamp(plane.x,wb.min.x+along+.25f,wb.max.x-along-.25f);}
            var desired=plane+inward*(Extent(gb,inward)+.12f);
            generator.transform.position+=new Vector3(desired.x,oldPosition.y,desired.z)-new Vector3(gb.center.x,gb.min.y,gb.center.z);
            Physics.SyncTransforms();gb=Geometry(generator.gameObject);
            bool collision=Physics.OverlapBox(gb.center,gb.extents*.97f,Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!c.transform.IsChildOf(generator.transform)&&!MansionWalkability.Actor(c));
            if(collision)continue;
            Vector3 approach;
            try{approach=FloorAt(new Vector3(gb.center.x,gb.min.y,gb.center.z)+inward*(Extent(gb,inward)+1));}catch{continue;}
            if(!MansionWalkability.Clear(approach))continue;
            var panel=generator.GetComponentsInChildren<Renderer>().First(r=>r.name=="Front panel");
            generator.approach.position=approach;generator.approach.SetParent(generator.transform,true);
            generator.interactionPoint.position=panel.bounds.center+inward*(Extent(panel.bounds,inward)+.07f);generator.interactionPoint.SetParent(generator.transform,true);
            report.AppendLine("Generator backed against "+wall.name+" "+wb+" housing="+gb+" socket="+generator.Point+" approach="+approach);return;
        }
        generator.transform.SetPositionAndRotation(oldPosition,oldRotation);throw new InvalidOperationException("No verified wall-backed generator location");
    }
    [MenuItem("Tools/Map Revision/1 Audit Actual Mechanisms")]
    public static void Audit()
    {
        Directory.CreateDirectory(Folder);var report=new StringBuilder();
        foreach(int map in new[]{0,1})
        {
            var scene=EditorSceneManager.OpenPreviewScene(GameMaps.Path(map));
            try
            {
                var world=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
                report.AppendLine("MAP "+map+" template active="+world.transform.root.name);
                foreach(var t in world.mechanisms)
                {
                    report.AppendLine(t.kind+" "+t.index+" root="+t.transform.position+" rotation="+t.transform.eulerAngles+" point="+t.Point+" approach="+t.approach.position);
                    if(t.blockers!=null)foreach(var b in t.blockers)report.AppendLine("  blocker "+b.name+" root="+b.transform.position+" geometry="+(b.GetComponentInChildren<Renderer>(true)!=null?Geometry(b).ToString():"none"));
                    if(t.kind==MansionPuzzleTarget.Kind.Generator)foreach(var r in t.GetComponentsInChildren<Renderer>(true))report.AppendLine("  generator "+r.name+" "+r.bounds);
                }
                if(map==1){var structure=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CemeteryStructure>(true)).Single();foreach(var d in structure.exitDoors)report.AppendLine("STRUCTURE DOOR "+d.name+" "+d.transform.position+" "+Geometry(d));}
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
        }
        foreach(string name in new[]{"Keypad","KeypadStandard"})
        {
            var prefab=PrefabUtility.LoadPrefabContents("Assets/Puzzles/Keypad/Prefabs/"+name+".prefab");
            try{report.AppendLine(name+" bounds="+Geometry(prefab)+" components="+string.Join(",",prefab.GetComponentsInChildren<MonoBehaviour>(true).Select(c=>c==null?"MISSING":c.GetType().FullName))+" materials="+string.Join(",",prefab.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Distinct().Select(m=>m==null?"MISSING":m.name+" "+m.shader.name)));}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
        }
        File.WriteAllText(Folder+"/Audit.txt",report.ToString());Debug.Log("Mechanism audit saved");
    }
}
