using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Author an independent copy only. No source geometry, prefab or importer is saved.</summary>
public static class MansionEscapeSetup
{
    public const string ScenePath="Assets/Scenes/MansionEscapeScene.unity";
    private const string Output="Assets/ModelsHome/Escape";
    private static Material iron, paper, wood;
    private static readonly List<GameObject> visuals=new();
    private static readonly List<MansionPuzzleTarget> targets=new();
    private static MansionPuzzleWorld world;
    private static MansionWalkability walk;
    private static StringBuilder report;
    [MenuItem("Tools/Mansion Escape/5 Fit Spawn Approaches To Character Capsule")]
    public static void FitApproaches()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!=ScenePath)throw new InvalidOperationException("Open independent escape scene outside Play Mode");
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        var root=(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue;
        bool active=root.activeSelf;var output=new StringBuilder("Approach marker changes only; furniture and architecture unchanged.\n");
        try
        {
            root.SetActive(true);var puzzles=root.GetComponentInChildren<MansionPuzzleWorld>();
            var navigation=new MansionWalkability(puzzles.player.GetComponent<Rigidbody>().position-Vector3.up,puzzles.navigationBounds);
            foreach(var point in puzzles.points)
            {
                point.reachable=navigation.CanReach(point.approach.position);
                if(point.IsValid())continue;
                Vector3 original=point.approach.position;bool found=false;
                foreach(float radius in new[]{1.1f,1.35f,1.6f})
                {
                    for(int angle=0;angle<24 && !found;angle++)
                    {
                        Vector3 candidate=point.transform.position+Quaternion.Euler(0,angle*15,0)*Vector3.forward*radius;
                        if(!Physics.Raycast(candidate+Vector3.up*.25f,Vector3.down,out var floor,1.3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                            || Mathf.Abs(floor.point.y-original.y)>.2f || !navigation.CanReach(floor.point))continue;
                        point.approach.position=floor.point;point.reachable=true;
                        if(point.IsValid())found=true;
                    }
                    if(found)break;
                }
                if(!found)throw new InvalidOperationException("Cannot fit pickup approach: "+point.room+"/"+point.name+"; no architecture changed");
                EditorUtility.SetDirty(point);output.AppendLine(point.room+"/"+point.name+": "+original+" -> "+point.approach.position);
            }
            foreach(var target in puzzles.mechanisms)
            {
                if(navigation.CanReach(target.approach.position))continue;
                var colliders=target.GetComponentsInChildren<Collider>().Where(c=>c.enabled && !c.isTrigger).ToArray();
                if(colliders.Length==0)throw new InvalidOperationException("Mechanism approach requires review: "+target.label);
                var bounds=colliders[0].bounds;foreach(var c in colliders)bounds.Encapsulate(c.bounds);
                var center=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);bool found=false;
                foreach(float radius in new[]{1.5f,1.75f,1.9f})
                {
                    for(int angle=0;angle<24 && !found;angle++)
                    {
                        Vector3 dir=Quaternion.Euler(0,angle*15,0)*Vector3.back;Vector3 candidate=center+dir*radius;
                        if(!Physics.Raycast(candidate+Vector3.up*.5f,Vector3.down,out var floor,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                            || Mathf.Abs(floor.point.y-center.y)>.3f || !navigation.CanReach(floor.point))continue;
                        var previous=target.approach.position;target.approach.position=floor.point;
                        target.interactionPoint.position=floor.point-dir*.55f+Vector3.up;found=true;
                        output.AppendLine(target.label+": "+previous+" -> "+floor.point);
                    }
                    if(found)break;
                }
                if(!found)throw new InvalidOperationException("No capsule-sized mechanism approach: "+target.label);
            }
        }
        finally { root.SetActive(active); }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllText("Logs/MansionEscapeApproachFit.txt",output.ToString());Debug.Log(output);
    }
    [MenuItem("Tools/Mansion Escape/4 Align Safe Rewards To Existing Supports")]
    public static void AlignSafeRewards()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!=ScenePath)throw new InvalidOperationException("Open MansionEscapeScene outside Play Mode");
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        var root=(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue;
        bool active=root.activeSelf;
        try { root.SetActive(true);foreach(var target in root.GetComponentInChildren<MansionPuzzleWorld>().mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Safe))PlaceSafeReward(target); }
        finally { root.SetActive(active); }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Debug.Log("Safe rewards aligned to existing housing tops in independent escape scene only");
    }
    private static void PlaceSafeReward(MansionPuzzleTarget safe)
    {
        var presentation=safe.GetComponent<MansionSafePresentation>();
        if(presentation!=null && presentation.rewardShelf!=null)
        {
            var bounds=safe.content.GetComponentsInChildren<Renderer>(true)[0].bounds;
            safe.content.transform.position+=Vector3.up*(presentation.rewardShelf.bounds.max.y+.02f-bounds.min.y);return;
        }
        var housing=safe.GetComponentsInChildren<Collider>().First(c=>c.name=="Housing").bounds;
        safe.content.transform.position=new Vector3(housing.center.x,housing.max.y+.02f,housing.center.z);
    }
    [MenuItem("Tools/Mansion Escape/3 Validate Edited Spawn Points")]
    public static void ValidateEditedPoints()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlaying || scene.path!=ScenePath)throw new InvalidOperationException("Open MansionEscapeScene outside Play Mode");
        var authority=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        var root=(GameObject)new SerializedObject(authority).FindProperty("roundTemplate").objectReferenceValue;
        bool active=root.activeSelf;var output=new StringBuilder("Edited escape points: physics validation, not manual gameplay.\n");
        try
        {
            root.SetActive(true);var puzzles=root.GetComponentInChildren<MansionPuzzleWorld>();
            var navigation=new MansionWalkability(puzzles.player.GetComponent<Rigidbody>().position-Vector3.up,puzzles.navigationBounds);
            foreach(var point in puzzles.points)
            {
                if(point==null || point.approach==null)throw new InvalidOperationException("Missing point/approach");
                point.reachable=navigation.CanReach(point.approach.position);EditorUtility.SetDirty(point);
                if(!point.IsValid())throw new InvalidOperationException("Invalid point "+point.room+"/"+point.name);
            }
            foreach(var room in puzzles.points.GroupBy(p=>p.room)) { if(room.Count()<2)throw new InvalidOperationException("Missing second point: "+room.Key);output.AppendLine(room.Key+": "+room.Count()); }
            if(puzzles.points.Select(p=>p.room).Distinct().Count()<puzzles.expectedRoomCount)throw new InvalidOperationException("Missing room groups");
            foreach(var target in puzzles.mechanisms)if(target.approach==null || !navigation.CanReach(target.approach.position))throw new InvalidOperationException("Inaccessible mechanism: "+target.label);
        }
        finally { root.SetActive(active); }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        File.WriteAllText("Logs/MansionEscapePointValidation.txt",output.ToString());Debug.Log("ESCAPE POINTS VALIDATED\n"+output);
    }
    [MenuItem("Tools/Mansion Escape/1 Create Independent Escape Scene")]
    public static void Build()
    {
        bool ownDraft=SceneManager.GetActiveScene().path==MonsterSetup.Scene && GameObject.Find("Mansion puzzle authority - per round")!=null
            && GameObject.Find("Mansion puzzle authority - per round").GetComponent<MansionPuzzleWorld>().points==null;
        if(EditorApplication.isPlaying || !ownDraft && Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Preserve unsaved scene work and exit Play Mode first");
        if(File.Exists(ScenePath))throw new InvalidOperationException("Escape scene already exists; preserve it");
        Directory.CreateDirectory(Output); AssetDatabase.Refresh();
        var scene=EditorSceneManager.OpenScene(MonsterSetup.Scene);
        SessionState.SetBool("MansionEscape.AuthoringDraft",true);
        report=new StringBuilder("Authoring validation in Unity physics; no human traversal.\n");
        iron=Material("Industrial iron",new Color(.22f,.24f,.25f)); paper=Material("Code paper",new Color(.72f,.67f,.48f));
        wood=AssetDatabase.LoadAssetAtPath<Material>("Assets/ModelsHome/Aged timber.mat");
        if(wood==null)throw new InvalidOperationException("Missing existing wood material");
        var player=UnityEngine.Object.FindAnyObjectByType<LocalPlayerMovement>();
        var combat=player.GetComponent<LocalCombat>();
        if(combat==null)throw new InvalidOperationException("Source monster scene missing combat fixture");
        foreach(var input in UnityEngine.Object.FindObjectsByType<LocalInteractionInput>())input.enabled=false;
        foreach(var hud in UnityEngine.Object.FindObjectsByType<ExplorationHUD>())hud.enabled=false;
        foreach(var hud in UnityEngine.Object.FindObjectsByType<CombatHUD>())hud.enabled=false;
        var exploration=player.GetComponent<LocalExploration>(); exploration.enabled=false;
        world=new GameObject("Mansion puzzle authority - per round").AddComponent<MansionPuzzleWorld>();
        world.player=player; world.combat=combat; world.gameObject.AddComponent<MansionPuzzleHUD>();
        var template=new GameObject("Pickup template - inactive"); template.transform.SetParent(world.transform);template.SetActive(false);
        world.pickupTemplate=template.AddComponent<MansionPuzzleTarget>();world.pickupTemplate.kind=MansionPuzzleTarget.Kind.Pickup;
        visuals.Clear(); targets.Clear(); BuildVisuals();world.itemVisuals=visuals.ToArray();
        walk=new MansionWalkability(player.GetComponent<Rigidbody>().position-Vector3.up);
        report.AppendLine("Reachable standing-capsule grid samples="+walk.Count);
        var all=scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<Transform>(true)).ToArray();
        var safe1=all.First(t=>t.name=="Library safe");var safe2=all.First(t=>t.name=="Private study safe");
        AddSafe(safe1,0); AddSafe(safe2,1);
        var generator=all.First(t=>t.name=="Basement power location");
        AddMechanism(generator.gameObject,MansionPuzzleTarget.Kind.Generator,0,"Insertar fusible en el generador");
        var exits=all.Where(t=>t.name=="Exit staging - key boards power code required").OrderByDescending(t=>t.position.y).ToArray();
        if(exits.Length!=2)throw new InvalidOperationException("Expected two original exit staging objects");
        for(int i=0;i<2;i++)AddExit(exits[i],i,all);
        world.mechanisms=targets.ToArray();
        var points=new List<MansionSpawnPoint>();
        var rooms=GameObject.Find("Rooms - provisional layout").transform;
        foreach(Transform room in rooms)
        {
            var floor=room.GetComponentsInChildren<BoxCollider>().FirstOrDefault(c=>c.name=="Floor collision");
            if(floor!=null)AddPoints("Ground / "+room.name,floor.bounds,points);
        }
        foreach(Transform room in GameObject.Find("Upper rooms").transform)
        {
            var floor=room.GetComponentsInChildren<BoxCollider>().First(c=>c.name=="Deck collision");AddPoints("Upper / "+room.name,floor.bounds,points);
        }
        var extensions=GameObject.Find("Completed structure - stair wings and lateral rooms").transform;
        foreach(Transform room in extensions)
        {
            var floor=room.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled && c.gameObject.activeInHierarchy
                && (c.transform.parent.name=="Lateral room floor" || c.transform.parent.name=="Front wing room floor"))
                .OrderByDescending(c=>c.bounds.size.x*c.bounds.size.z).FirstOrDefault();
            if(floor!=null)AddPoints("Wing / "+room.name,floor.bounds,points);
        }
        AddPoints("Garden / Patio",new Bounds(new Vector3(36,-.15f,0),new Vector3(24,.3f,38)),points);
        AddPoints("Basement / West storage",new Bounds(new Vector3(-15,-5.75f,45),new Vector3(10,.3f,10)),points);
        AddPoints("Basement / East storage",new Bounds(new Vector3(15,-5.75f,45),new Vector3(10,.3f,10)),points);
        AddPoints("Basement / Circulation",new Bounds(new Vector3(0,-5.75f,45),new Vector3(16,.3f,10)),points);
        world.points=points.ToArray(); Physics.SyncTransforms();
        // Final graph includes the new supports; reject if authoring blocked any approach.
        walk=new MansionWalkability(player.GetComponent<Rigidbody>().position-Vector3.up);
        foreach(var point in points) { point.reachable=walk.CanReach(point.approach.position);if(!point.IsValid())throw new InvalidOperationException("Invalid final spawn "+point.room+"/"+point.name); }
        foreach(var target in targets)if(!walk.CanReach(target.approach.position))throw new InvalidOperationException("Inaccessible mechanism "+target.label);
        var root=new GameObject("Mansion round template - inactive; fresh puzzles each round");
        foreach(var child in scene.GetRootGameObjects().Where(g=>g!=root))child.transform.SetParent(root.transform,true);
        root.SetActive(false);
        var session=new GameObject("Local mansion series authority").AddComponent<LocalSeriesSession>();
        MonsterSetup.Set(session,"roundTemplate",root);session.gameObject.AddComponent<SeriesHUD>();
        var background=new GameObject("Series background camera").AddComponent<Camera>();background.clearFlags=CameraClearFlags.SolidColor;background.cullingMask=0;background.backgroundColor=new Color(.025f,.025f,.03f);
        MonsterSetup.Set(session,"menuCamera",background);
        EditorSceneManager.SaveScene(scene,ScenePath);AssetDatabase.SaveAssets();
        SessionState.SetBool("MansionEscape.AuthoringDraft",false);
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/MansionEscapeAuthoring.txt",report.ToString());Debug.Log("MANSION ESCAPE CREATED. "+points.Count+" points; original scenes untouched.");
    }
    private static Material Material(string name,Color color)
    {
        string path=Output+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
        material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetColor("_BaseColor",color);AssetDatabase.CreateAsset(material,path);return material;
    }
    private static GameObject Part(string name,Transform parent,Vector3 pos,Vector3 scale,Material material,PrimitiveType shape=PrimitiveType.Cube)
    {
        var obj=GameObject.CreatePrimitive(shape);obj.name=name;obj.transform.SetParent(parent,false);obj.transform.localPosition=pos;obj.transform.localScale=scale;obj.GetComponent<Renderer>().sharedMaterial=material;return obj;
    }
    private static void BuildVisuals()
    {
        for(int i=0;i<6;i++)
        {
            var root=new GameObject("Visual template "+(MansionPuzzleState.Item)i);root.transform.SetParent(world.transform,false);root.SetActive(false);
            if(i<4)
            {
                string path=i<3?"Assets/Puzzles/KeysLocks/key_lock/prefab/prf_key_01.prefab":"Assets/Puzzles/Hammer/Model/hammer.prefab";
                var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),root.transform);
                foreach(var component in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(component);
                var renderers=model.GetComponentsInChildren<Renderer>(true);Bounds bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                model.transform.localScale*=.36f/Mathf.Max(bounds.size.x,Mathf.Max(bounds.size.y,bounds.size.z));
                bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                model.transform.position+=new Vector3(-bounds.center.x,-bounds.min.y,-bounds.center.z);
                foreach(var r in renderers)
                {
                    r.sharedMaterials=r.sharedMaterials.Select(original=>
                    {
                        string materialPath=Output+"/"+(i<3?"Key "+(i+1):original.name.Replace('/','_'))+".mat";
                        var copy=AssetDatabase.LoadAssetAtPath<Material>(materialPath);if(copy!=null)return copy;
                        copy=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                        if(original!=null){ var tex=original.HasProperty("_BaseMap")?original.GetTexture("_BaseMap"):original.HasProperty("_MainTex")?original.GetTexture("_MainTex"):null;copy.SetTexture("_BaseMap",tex); }
                        copy.SetColor("_BaseColor",i==0?new Color(.85f,.65f,.2f):i==1?new Color(.3f,.65f,.85f):i==2?new Color(.75f,.3f,.25f):Color.white);
                        AssetDatabase.CreateAsset(copy,materialPath);return copy;
                    }).ToArray();
                }
            }
            else if(i==4)
            {
                Part("Ceramic fuse body",root.transform,new Vector3(0,.06f,0),new Vector3(.22f,.09f,.1f),paper);
                foreach(float x in new[]{-.14f,.14f})Part("Metal fuse terminal",root.transform,new Vector3(x,.06f,0),new Vector3(.08f,.1f,.12f),iron);
                Part("Industrial fuse label",root.transform,new Vector3(0,.11f,0),new Vector3(.08f,.01f,.07f),iron);
            }
            else Part("Code document",root.transform,new Vector3(0,.008f,0),new Vector3(.3f,.016f,.22f),paper);
            foreach(var c in root.GetComponentsInChildren<Collider>(true))UnityEngine.Object.DestroyImmediate(c);
            visuals.Add(root);
        }
    }
    private static MansionPuzzleTarget AddMechanism(GameObject obj,MansionPuzzleTarget.Kind kind,int index,string label)
    {
        var target=obj.AddComponent<MansionPuzzleTarget>();target.kind=kind;target.index=index;target.label=label;target.blockers=Array.Empty<GameObject>();
        var bounds=obj.GetComponentsInChildren<Collider>().Where(c=>c.enabled && !c.isTrigger).Select(c=>c.bounds).ToArray();
        Vector3 basePosition=obj.transform.position;float floorY=basePosition.y;
        if(bounds.Length>0){var b=bounds[0];foreach(var a in bounds)b.Encapsulate(a);basePosition=new Vector3(b.center.x,b.min.y,b.center.z);floorY=b.min.y;}
        for(int i=0;i<16;i++)
        {
            Vector3 dir=Quaternion.Euler(0,i*22.5f,0)*Vector3.back;
            Vector3 point=basePosition+dir*1.5f;
            if(!Physics.Raycast(point+Vector3.up*.5f,Vector3.down,out var hit,1f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            if(Mathf.Abs(hit.point.y-floorY)>.6f || !walk.CanReach(hit.point))continue;
            var approach=new GameObject("Validated mechanism approach").transform;approach.SetParent(obj.transform,true);approach.position=hit.point;target.approach=approach;
            var interaction=new GameObject("Interaction face").transform;interaction.SetParent(obj.transform,true);interaction.position=hit.point-dir*.55f+Vector3.up;
            target.interactionPoint=interaction;targets.Add(target);report.AppendLine(label+" approach="+hit.point);return target;
        }
        throw new InvalidOperationException("No safe mechanism approach: "+label);
    }
    private static void AddSafe(Transform safe,int index)
    {
        var target=AddMechanism(safe.gameObject,MansionPuzzleTarget.Kind.Safe,index,"Abrir caja fuerte "+(index+1));
        var panel=safe.GetComponentsInChildren<Transform>().First(t=>t.name=="Front panel");target.blockers=new[]{panel.gameObject};
        var content=new GameObject("Safe reward - key "+(index+2));content.transform.SetParent(safe,true);
        content.transform.position=target.interactionPoint.position+Vector3.up*.04f;
        var pickup=content.AddComponent<MansionPuzzleTarget>();pickup.kind=MansionPuzzleTarget.Kind.Pickup;pickup.item=index==0?MansionPuzzleState.Item.Key2:MansionPuzzleState.Item.Key3;pickup.label=MansionPuzzleWorld.Name(pickup.item);
        var visual=UnityEngine.Object.Instantiate(visuals[(int)pickup.item],content.transform);visual.SetActive(true);
        content.SetActive(false);target.content=content;
        PlaceSafeReward(target);
    }
    private static void AddExit(Transform staging,int index,Transform[] all)
    {
        string name=index==0?"Closed exterior door collision":"Closed second exit collision";
        var collision=all.First(t=>t.name==name).GetComponent<Collider>();
        var doorObject=collision.transform.parent.gameObject;
        var door=doorObject.AddComponent<MansionPuzzleTarget>();door.kind=MansionPuzzleTarget.Kind.Door;door.index=index;door.label=index==0?"Abrir salida principal":"Abrir salida del sótano";door.blockers=new[]{doorObject};
        var approach=new GameObject("Exit approach").transform;approach.SetParent(staging,true);approach.position=new Vector3(staging.position.x,staging.position.y,staging.position.z-1.6f);
        if(!walk.CanReach(approach.position))throw new InvalidOperationException("Original exit inaccessible "+index);
        door.approach=approach;var face=new GameObject("Exit interaction point").transform;face.SetParent(staging,true);face.position=approach.position+Vector3.up+Vector3.forward*.45f;door.interactionPoint=face;targets.Add(door);
        var boards=new GameObject("Hammer interaction - existing wooden boards");boards.transform.SetParent(staging,false);
        var boardTarget=boards.AddComponent<MansionPuzzleTarget>();boardTarget.kind=MansionPuzzleTarget.Kind.Boards;boardTarget.index=index;boardTarget.label="Romper tablas con el martillo";boardTarget.approach=approach;boardTarget.interactionPoint=face;
        boardTarget.blockers=staging.GetComponentsInChildren<Transform>().Where(t=>t.name=="Removable board - visual only").Select(t=>t.gameObject).ToArray();
        if(boardTarget.blockers.Length==0)throw new InvalidOperationException("Missing original boards");targets.Add(boardTarget);
        var lockObject=new GameObject("Shared powered code lock interaction");lockObject.transform.SetParent(staging,false);
        var code=lockObject.AddComponent<MansionPuzzleTarget>();code.kind=MansionPuzzleTarget.Kind.CodeLock;code.index=index;code.label="Introducir código";code.approach=approach;
        var codeFace=new GameObject("Keypad interaction point").transform;codeFace.SetParent(staging,false);codeFace.position=face.position+Vector3.right*.9f;code.interactionPoint=codeFace;targets.Add(code);
        var exit=new GameObject(index==0?"Principal escape confirmation":"Basement escape confirmation");exit.transform.SetParent(staging,true);
        // Confirmation stands inside the original door opening; no new exterior floor is required.
        exit.transform.position=new Vector3(0,staging.position.y+1f,staging.position.z+.2f);
        var finish=exit.AddComponent<MansionPuzzleTarget>();finish.kind=MansionPuzzleTarget.Kind.Exit;finish.index=index;finish.label="Salir de la mansión";finish.approach=approach;targets.Add(finish);
    }
    private static void AddPoints(string room,Bounds floor,List<MansionSpawnPoint> points)
    {
        var group=new GameObject(room+" - spawn supports").transform;group.SetParent(world.transform);
        var chosen=new List<Vector3>();
        int clear=0, supported=0, reachable=0, reserved=0;
        // Search near perimeter first, never door axes; each support must have a reachable standing approach.
        for(float inset=1.1f;inset<=3.2f && chosen.Count<2;inset+=1f)
        for(float x=floor.min.x+inset;x<=floor.max.x-inset && chosen.Count<2;x+=1.2f)
        for(float z=floor.min.z+inset;z<=floor.max.z-inset && chosen.Count<2;z+=1.2f)
        {
            Vector3 pos=new Vector3(x,floor.max.y,z);
            if(chosen.Any(p=>Vector3.Distance(p,pos)<2.5f))continue;
            if(Mathf.Abs(x-floor.center.x)<1.9f || Mathf.Abs(z-floor.center.z)<1.9f)continue;
            if(Physics.OverlapBox(pos+Vector3.up*.55f,new Vector3(.42f,.5f,.42f),Quaternion.identity,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!MansionWalkability.Actor(c)))continue;
            clear++;
            Vector3 inward=Vector3.ProjectOnPlane(floor.center-pos,Vector3.up).normalized;
            Vector3 approach=pos+inward*1.1f;
            if(!Physics.Raycast(approach+Vector3.up*.35f,Vector3.down,out var hit,.65f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
            supported++;if(!walk.CanReach(hit.point))continue;reachable++;
            // Keep the support away from every reserved puzzle face and approach.
            if(targets.Any(t=>Vector3.Distance(t.approach.position,pos)<2.2f || Vector3.Distance(t.Point,pos)<1.8f))continue;
            reserved++;
            var support=new GameObject("Gothic clue stand "+(chosen.Count+1));support.transform.SetParent(group);support.transform.position=pos;
            var top=Part("Tabletop support",support.transform,new Vector3(0,.72f,0),new Vector3(.68f,.1f,.68f),wood);
            Part("Carved pedestal",support.transform,new Vector3(0,.34f,0),new Vector3(.28f,.68f,.28f),wood);
            Part("Iron foot",support.transform,new Vector3(0,.04f,0),new Vector3(.55f,.08f,.55f),iron);
            var point=new GameObject("Point "+(chosen.Count+1)).AddComponent<MansionSpawnPoint>();point.transform.SetParent(support.transform);point.transform.position=pos+Vector3.up*.78f;point.room=room;point.support=top.GetComponent<Collider>();point.reachable=true;
            var a=new GameObject("Standing pickup approach").transform;a.SetParent(support.transform,true);a.position=hit.point;point.approach=a;
            Physics.SyncTransforms();if(!point.IsValid())throw new InvalidOperationException("Spawn support invalid "+room);
            points.Add(point);chosen.Add(pos);
        }
        report.AppendLine(room+" candidate diagnostics: clear="+clear+", supported="+supported+", reachable="+reachable+", unreserved="+reserved+", floor="+floor);
        Directory.CreateDirectory("Logs");File.WriteAllText("Logs/MansionEscapeAuthoring.txt",report.ToString());
        if(chosen.Count<2)throw new InvalidOperationException("Fewer than two valid supports in "+room+". See authoring diagnostics");
        report.AppendLine(room+": "+chosen.Count+" supports at "+string.Join("; ",chosen));
    }
}
