using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

/// <summary>Adds a disposable gameplay shell to the saved map; never rebuilds its architecture.</summary>
public static class CemeteryGameSetup
{
    [MenuItem("Tools/Cemetery/20 Finalize Map Sprite Imports")]
    public static void ImportCards()
    {
        foreach(string name in new[]{"Mansion","Cemetery"})
        {
            string path="Assets/Resources/Maps/"+name+".png";var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.SaveAndReimport();
            if(AssetDatabase.LoadAssetAtPath<Sprite>(path)==null)throw new InvalidOperationException("Map card has no Sprite: "+path);
        }
        Debug.Log("PASS Both map cards imported as individual Sprites");
    }
    [MenuItem("Tools/Cemetery/19 Finish Mechanism Presentation")]
    public static void FinishMechanisms()
    {
        Guard();var scene=EditorSceneManager.OpenScene(GameMaps.Path(1));var world=Object.FindAnyObjectByType<LocalSeriesSession>().RoundTemplate.GetComponentInChildren<MansionPuzzleWorld>(true);
        if(world.GetComponentsInChildren<PuzzleKeypadPresentation>(true).Length>0)throw new InvalidOperationException("Legacy authoring positions superseded: use Map Revision tools; preserve attached mechanisms.");
        var map=Object.FindAnyObjectByType<CemeteryStructure>();
        foreach(var prototype in map.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("05 Standalone walkthrough")))prototype.gameObject.SetActive(false);
        var preview=EditorSceneManager.OpenPreviewScene(GameMaps.Path(0));
        try
        {
            var source=preview.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MansionPuzzleWorld>(true)).Single();
            foreach(var safe in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Safe))
            {
                var old=source.mechanisms.Single(t=>t.kind==safe.kind&&t.index==safe.index);var offset=safe.transform.position-old.transform.position;
                safe.approach.position=old.approach.position+offset;safe.interactionPoint.position=old.Point+offset;
                safe.content.GetComponent<MansionPuzzleTarget>().approach=safe.approach;
            }
            var wood=source.mechanisms.First(t=>t.kind==MansionPuzzleTarget.Kind.Boards).blockers.SelectMany(g=>g.GetComponentsInChildren<Renderer>(true)).First().sharedMaterial;
            foreach(var boards in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Boards))foreach(var renderer in boards.GetComponentsInChildren<Renderer>(true))renderer.sharedMaterial=wood;
            foreach(var target in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Exit))
            {float sign=target.index==0?-1:1;target.approach.position=new Vector3(0,0,sign*33.05f);target.interactionPoint.position=new Vector3(0,1,sign*35.2f);}
            foreach(var target in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.Door&&t.blockers.Length==1))
            {
                var original=source.mechanisms.Single(t=>t.kind==target.kind&&t.index==target.index);
                var hardware=Clone(original.blockers.Skip(1).First(),world.transform);hardware.name="Exit padlock "+target.index;hardware.SetActive(true);
                var renderers=hardware.GetComponentsInChildren<Renderer>(true);var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                hardware.transform.position+=new Vector3(0,1.25f,(target.index==0?-1:1)*34.6f)-bounds.center;
                target.blockers=new[]{target.blockers[0],hardware};
            }
            foreach(var target in world.mechanisms.Where(t=>t.kind==MansionPuzzleTarget.Kind.CodeLock))if(target.GetComponent<MansionKeypadAudio>()==null)
            {target.gameObject.AddComponent<MansionKeypadAudio>();target.GetComponent<AudioSource>().playOnAwake=false;target.GetComponent<AudioSource>().spatialBlend=1;}
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        finally{EditorSceneManager.ClosePreviewScene(preview);}
    }
    [MenuItem("Tools/Cemetery/18 Validate Gameplay Anchors")]
    public static void Validate()
    {
        Guard();var scene=EditorSceneManager.OpenScene(GameMaps.Path(1));var map=Object.FindAnyObjectByType<CemeteryStructure>();
        var session=Object.FindAnyObjectByType<LocalSeriesSession>();var root=session.RoundTemplate;root.SetActive(true);Physics.SyncTransforms();
        var world=root.GetComponentInChildren<MansionPuzzleWorld>();var walk=new MansionWalkability(map.monsterStart.position,map.navigationBounds);
        var report=new StringBuilder("Edit Mode validation of final authored colliders and real connectivity.\n");int pass=0;
        void Check(bool ok,string message){report.AppendLine((ok?"PASS ":"FAIL ")+message);File.WriteAllText("Logs/TwoMaps/Anchors.txt",report.ToString());if(!ok)throw new InvalidOperationException(message);pass++;}
        Check(Object.FindObjectsByType<LocalPlayerMovement>().Length==1&&Object.FindObjectsByType<MonsterMotor>().Length==1,"Only the shared round actor pair is active; original standalone preview stays inactive");
        foreach(var p in world.points)
        {
            if(!walk.CanReach(p.approach.position))
            {
                bool found=false;
                foreach(float radius in new[]{1.25f,1.5f})for(int n=0;n<16&&!found;n++)
                {
                    float angle=n*Mathf.PI/8;var floor=p.transform.position+new Vector3(Mathf.Sin(angle)*radius,-.87f,Mathf.Cos(angle)*radius);
                    if(walk.CanReach(floor)&&!Physics.Linecast(floor+Vector3.up*1.3f,p.transform.position,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {report.AppendLine("Adjusted new approach only: "+p.room+"/"+p.name+" "+p.approach.position+" -> "+floor);p.approach.position=floor;found=true;}
                }
            }
            Check(p.IsValid(),"Support and free item volume "+p.room+"/"+p.name);
            Check(walk.CanReach(p.approach.position),"Physical approach connected "+p.room+"/"+p.name);
        }
        foreach(var t in world.mechanisms)Check(t.approach!=null&&walk.CanReach(t.approach.position),"Mechanism connected "+t.label);
        foreach(var p in root.GetComponentInChildren<RoundDaySpawns>().survivorPoints)Check(walk.CanReach(p.position)&&MonsterDestination.TryPosition(p.position,world.player.GetComponent<CapsuleCollider>(),out _),"Daily actor arrival "+p.name);
        foreach(var p in root.GetComponentsInChildren<MonsterDestination>())Check(walk.CanReach(p.transform.position)&&p.TryGetPosition(root.GetComponentInChildren<MonsterMotor>().GetComponent<CapsuleCollider>(),out _),"Portal arrival "+p.zone);
        var monsterWalk=new MansionWalkability(map.monsterStart.position,map.navigationBounds,root.GetComponentInChildren<MonsterMotor>().GetComponent<CapsuleCollider>());
        foreach(var area in map.areas)Check(monsterWalk.CanReach(area.approach.position),"Real monster capsule reaches sector "+area.name);
        var ids=world.points.Select(p=>p.room+"/"+p.name).ToArray();var used=new HashSet<int>();string previous="";var random=new System.Random(731);
        for(int i=0;i<1000;i++)
        {
            var plan=MansionSpawnPlan.Create(world.points.Select(p=>p.EffectiveAllowedItems).ToArray(),ids,new[]{MansionPuzzleState.Item.Key1,MansionPuzzleState.Item.Hammer,MansionPuzzleState.Item.Fuse,MansionPuzzleState.Item.CodeNote,MansionPuzzleState.Item.Healing},previous,random);
            Check(plan!=null&&plan.Distinct().Count()==5,"Valid unique distribution "+i);foreach(int index in plan)used.Add(index);previous=string.Join("|",plan.Select(index=>ids[index]));
        }
        Check(used.Count==world.points.Length,"Every authored point participates in generation");
        foreach(var tr in root.GetComponentsInChildren<Transform>())Check(GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject)==0,"No missing scripts "+tr.name);
        Check(GameMaps.Resolve(GameMaps.Choice.Mansion,()=>throw new Exception())==0&&GameMaps.Resolve(GameMaps.Choice.Cemetery,()=>throw new Exception())==1,"Explicit maps do not draw");
        Check(GameMaps.Resolve(GameMaps.Choice.Random,()=>0)==0&&GameMaps.Resolve(GameMaps.Choice.Random,()=>1)==1,"Random accepts either authoritative map result");
        root.SetActive(false);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        report.AppendLine("TOTAL "+pass+" PASS");File.WriteAllText("Logs/TwoMaps/Anchors.txt",report.ToString());
    }
    [MenuItem("Tools/Cemetery/16 Capture Map Cards")]
    public static void CaptureCards()
    {
        Guard();Directory.CreateDirectory("Assets/Resources/Maps");Directory.CreateDirectory("Logs/TwoMaps");
        for(int i=0;i<2;i++)
        {
            var scene=EditorSceneManager.OpenScene(GameMaps.Path(i));
            var session=Object.FindAnyObjectByType<LocalSeriesSession>();if(i==0)session.RoundTemplate.SetActive(true);
            var go=new GameObject("Temporary map photograph");var cam=go.AddComponent<Camera>();
            var pos=i==0?new Vector3(-20,1.8f,5.6f):new Vector3(56,43,-63);var target=i==0?new Vector3(-27,1.7f,11):new Vector3(0,0,2);
            if(i==0)
            {
                Physics.SyncTransforms();var point=session.RoundTemplate.GetComponentInChildren<MansionPuzzleWorld>().points.First(p=>p.room.Contains("Central Hall"));pos=point.approach.position+Vector3.up*1.72f;
                float best=-1;Vector3 facing=Vector3.forward;
                for(int n=0;n<24;n++)
                {
                    var direction=Quaternion.Euler(0,n*15,0)*Vector3.forward;float score=0;
                    foreach(float angle in new[]{-25f,0,25f}){var ray=Quaternion.Euler(0,angle,0)*direction;score+=Physics.Raycast(pos,ray,out var hit,15,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)?hit.distance:15;}
                    if(score>best){best=score;facing=direction;}
                }
                target=pos+facing*8-Vector3.up*.4f;
            }
            go.transform.SetPositionAndRotation(pos,Quaternion.LookRotation(target-pos));cam.clearFlags=CameraClearFlags.Skybox;cam.fieldOfView=58;cam.nearClipPlane=.1f;cam.farClipPlane=300;
            var rt=RenderTexture.GetTemporary(960,540,24);var previous=RenderTexture.active;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            var texture=new Texture2D(960,540,TextureFormat.RGB24,false);texture.ReadPixels(new Rect(0,0,960,540),0,0);texture.Apply();
            string path="Assets/Resources/Maps/"+(i==0?"Mansion":"Cemetery")+".png";File.WriteAllBytes(path,texture.EncodeToPNG());
            RenderTexture.active=previous;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);Object.DestroyImmediate(texture);Object.DestroyImmediate(go);
            // These temporary scene visibility changes are never saved.
            AssetDatabase.ImportAsset(path);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
        }
        EditorSceneManager.OpenScene(GameMaps.Path(1));Debug.Log("Two actual map photographs saved; original scenes not saved by capture.");
    }
    const string RootName="07 Cemetery game - shared series and puzzles";
    static readonly string Report="Logs/TwoMaps/Authoring.txt";
    static Transform Marker(Transform parent,string name,Vector3 position)
    {var t=new GameObject(name).transform;t.SetParent(parent,true);t.position=position;return t;}
    static void Set(Object obj,string name,Object value)=>MonsterSetup.Set(obj,name,value);
    static GameObject Clone(GameObject source,Transform parent)
    {var go=Object.Instantiate(source,parent);go.name=source.name;return go;}
    static void Guard()
    {if(EditorApplication.isPlayingOrWillChangePlaymode||Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save current work and exit Play Mode first");}
    [MenuItem("Tools/Cemetery/15 Integrate Shared Game")]
    public static void Build()
    {
        Guard();var scene=EditorSceneManager.OpenScene(GameMaps.Path(1));
        if(scene.GetRootGameObjects().Any(g=>g.name==RootName))throw new InvalidOperationException("Gameplay shell already exists; validate instead");
        Directory.CreateDirectory("Logs/TwoMaps");var log=new StringBuilder();
        var map=Object.FindAnyObjectByType<CemeteryStructure>();
        foreach(var prototype in map.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("05 Standalone walkthrough")))prototype.gameObject.SetActive(false);
        var preview=EditorSceneManager.OpenPreviewScene(GameMaps.Path(0));
        try
        {
            var original=preview.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<LocalSeriesSession>(true)).Single();
            var template=original.RoundTemplate;
            var shell=new GameObject(RootName);var round=new GameObject("Cemetery round template - inactive");round.transform.SetParent(shell.transform);round.SetActive(false);
            var sourceWorld=template.GetComponentInChildren<MansionPuzzleWorld>(true);
            var s=Clone(template.GetComponentInChildren<LocalPlayerMovement>(true).gameObject,round.transform);
            var m=Clone(template.GetComponentInChildren<MonsterMotor>(true).gameObject,round.transform);
            var c=Clone(template.GetComponentInChildren<FollowCamera>(true).gameObject,round.transform);
            var player=s.GetComponent<LocalPlayerMovement>();var combat=s.GetComponent<LocalCombat>();var motor=m.GetComponent<MonsterMotor>();
            var camera=c.GetComponent<Camera>();Set(player,"movementCamera",camera);Set(combat,"monster",m.transform);Set(combat,"survivor",s.GetComponent<Rigidbody>());Set(combat,"movement",player);
            if(m.GetComponent<MonsterCombatBinding>() is MonsterCombatBinding binding)Set(binding,"target",combat);
            Set(c.GetComponent<FollowCamera>(),"target",s.transform);Set(c.GetComponent<FollowCamera>(),"posturePivot",s.transform.Find("Camera pivot"));
            s.transform.position=map.survivorStart.position+Vector3.up*1.06f;m.transform.position=map.monsterStart.position+Vector3.up*(m.GetComponent<CapsuleCollider>().height*.5f+.06f);
            var wg=new GameObject("Shared puzzle world");wg.transform.SetParent(round.transform);var world=wg.AddComponent<MansionPuzzleWorld>();EditorUtility.CopySerialized(sourceWorld,world);
            world.player=player;world.combat=combat;world.navigationBounds=map.navigationBounds;world.expectedRoomCount=map.areas.Length;
            world.itemVisuals=sourceWorld.itemVisuals.Select(v=>Clone(v,wg.transform)).ToArray();foreach(var v in world.itemVisuals)v.SetActive(false);
            world.pickupTemplate=Clone(sourceWorld.pickupTemplate.gameObject,wg.transform).GetComponent<MansionPuzzleTarget>();world.pickupTemplate.gameObject.SetActive(false);
            var mechanisms=new List<MansionPuzzleTarget>();
            // Preserve all approved safe/reward presentation and the real generator, only place copies in this map.
            for(int i=0;i<3;i++)
            {
                var kind=i<2?MansionPuzzleTarget.Kind.Safe:MansionPuzzleTarget.Kind.Generator;
                var source=sourceWorld.mechanisms.Single(t=>t.kind==kind&&(i>=2||t.index==i));
                var go=Clone(source.gameObject,wg.transform);go.SetActive(true);
                var target=go.GetComponent<MansionPuzzleTarget>();
                var rr=go.GetComponentsInChildren<Renderer>(true);Bounds b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
                var destination=map.mechanismReservations[i].position;
                go.transform.position+=destination-new Vector3(b.center.x,b.min.y,b.center.z);
                mechanisms.Add(target);log.AppendLine("Cloned "+target.kind+" "+i+" "+go.transform.position);
            }
            var stone=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Weathered limestone.mat");
            var iron=AssetDatabase.LoadAssetAtPath<Material>(CemeteryStructureBuilder.Output+"/Materials/Blackened iron.mat")??stone;
            GameObject Box(string name,Transform parent,Vector3 position,Vector3 size,Material material)
            {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent,true);go.transform.position=position;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;return go;}
            for(int i=0;i<2;i++)
            {
                float sign=i==0?-1:1;var originalDoor=map.exitDoors[i];var door=Clone(originalDoor,wg.transform);originalDoor.SetActive(false);door.SetActive(true);
                var t=door.AddComponent<MansionPuzzleTarget>();t.kind=MansionPuzzleTarget.Kind.Door;t.index=i;t.label=i==0?"Puerta sur":"Puerta norte";t.blockers=new[]{door};
                t.approach=Marker(wg.transform,"Door approach "+i,new Vector3(0,0,sign*32.5f));t.interactionPoint=Marker(wg.transform,"Door face "+i,new Vector3(0,1,sign*34));mechanisms.Add(t);
                var boards=new GameObject("Wooden barrier "+i);boards.transform.SetParent(wg.transform);
                for(int n=0;n<3;n++)Box("Breakable plank",boards.transform,new Vector3(0,.55f+n*.55f,sign*33.75f),new Vector3(2.7f,.23f,.12f),stone);
                t=boards.AddComponent<MansionPuzzleTarget>();t.kind=MansionPuzzleTarget.Kind.Boards;t.index=i;t.label="Tablas · "+(i==0?"sur":"norte");t.blockers=new[]{boards};
                t.approach=Marker(wg.transform,"Boards approach "+i,new Vector3(1,0,sign*32.5f));t.interactionPoint=Marker(wg.transform,"Boards face "+i,new Vector3(.7f,1,sign*33.7f));mechanisms.Add(t);
                var code=Box("Powered code lock "+i,wg.transform,new Vector3(-2.4f,1.1f,sign*33.65f),new Vector3(.5f,.7f,.18f),iron);
                // Raised buttons make a readable keypad silhouette without a new puzzle implementation.
                for(int n=0;n<9;n++)Box("Key "+n,code.transform,new Vector3(-2.55f+(n%3)*.15f,1.3f-(n/3)*.17f,sign*33.52f),new Vector3(.08f,.08f,.04f),stone);
                t=code.AddComponent<MansionPuzzleTarget>();t.kind=MansionPuzzleTarget.Kind.CodeLock;t.index=i;t.label="Teclado · "+(i==0?"sur":"norte");
                t.approach=Marker(wg.transform,"Code approach "+i,new Vector3(-2.4f,0,sign*32.4f));t.interactionPoint=Marker(wg.transform,"Code face "+i,new Vector3(-2.4f,1.1f,sign*33.45f));mechanisms.Add(t);
                var exit=new GameObject("Escape trigger "+i);exit.transform.SetParent(wg.transform);t=exit.AddComponent<MansionPuzzleTarget>();t.kind=MansionPuzzleTarget.Kind.Exit;t.index=i;t.label="Escapar · "+(i==0?"sur":"norte");
                t.approach=Marker(wg.transform,"Exit approach "+i,new Vector3(0,0,sign*32.5f));t.interactionPoint=Marker(wg.transform,"Escape threshold "+i,new Vector3(0,1,sign*37));mechanisms.Add(t);
            }
            // Scene references from the read-only preview must never leak into a saved gameplay shell.
            foreach(var behaviour in round.GetComponentsInChildren<MonoBehaviour>(true))
            {
                var so=new SerializedObject(behaviour);var it=so.GetIterator();bool dirty=false;
                while(it.Next(true))if(it.propertyType==SerializedPropertyType.ObjectReference)
                {
                    var value=it.objectReferenceValue;GameObject referenced=value is Component comp?comp.gameObject:value as GameObject;
                    if(referenced!=null&&referenced.scene==preview){it.objectReferenceValue=null;dirty=true;}
                }
                if(dirty)so.ApplyModifiedPropertiesWithoutUndo();
            }
            world.mechanisms=mechanisms.ToArray();
            var session=shell.AddComponent<LocalSeriesSession>();EditorUtility.CopySerialized(original,session);Set(session,"roundTemplate",round);
            var menu=Clone(((Camera)new SerializedObject(original).FindProperty("menuCamera").objectReferenceValue).gameObject,shell.transform);Set(session,"menuCamera",menu.GetComponent<Camera>());
            shell.AddComponent<SeriesHUD>();var ui=shell.AddComponent<MansionRoundUI>();ui.theme=original.GetComponent<MansionRoundUI>().theme;
            var days=wg.AddComponent<RoundDaySpawns>();
            // Enable only the new round while surveying its final physical colliders.
            round.SetActive(true);Physics.SyncTransforms();
            var walk=new MansionWalkability(map.monsterStart.position,map.navigationBounds);
            foreach(var target in mechanisms.Where(t=>t.kind is MansionPuzzleTarget.Kind.Safe or MansionPuzzleTarget.Kind.Generator))
            {
                var renderers=target.GetComponentsInChildren<Renderer>(true);var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);
                bool found=false;
                foreach(var delta in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
                {
                    var floor=new Vector3(b.center.x,b.min.y,b.center.z)+delta*(Mathf.Max(b.extents.x,b.extents.z)+.85f);
                    if(!walk.CanReach(floor))continue;
                    target.approach=Marker(wg.transform,target.label+" approach",floor);
                    target.interactionPoint=Marker(wg.transform,target.label+" face",floor+Vector3.up*.95f-delta*.35f);found=true;break;
                }
                if(!found)throw new InvalidOperationException("No safe mechanism approach: "+target.label);
            }
            var points=new List<MansionSpawnPoint>();
            foreach(var area in map.areas)
            {
                int count=0;float floorY=area.bounds.min.y;
                // Scan existing free ground in each named sector. Never move existing scenery.
                for(float z=area.bounds.min.z+1.4f;z<area.bounds.max.z-1.4f&&count<2;z+=2.4f)
                for(float x=area.bounds.min.x+1.4f;x<area.bounds.max.x-1.4f&&count<2;x+=2.4f)
                {
                    var floor=new Vector3(x,floorY,z);
                    if(!Physics.Raycast(floor+Vector3.up*.25f,Vector3.down,out var hit,.5f)||hit.normal.y<.95f||Mathf.Abs(hit.point.y-floorY)>.08f)continue;
                    floor=hit.point;
                    if(Physics.OverlapBox(floor+Vector3.up*.6f,new Vector3(.8f,.55f,.5f)).Any(col=>!MansionWalkability.Actor(col)))continue;
                    if(mechanisms.Any(t=>(t.approach.position-floor).sqrMagnitude<9)||points.Any(p=>(p.transform.position-floor).sqrMagnitude<9))continue;
                    Vector3? approach=null;
                    foreach(var d in new[]{Vector3.forward,Vector3.back})if(walk.CanReach(floor+d*1.25f)){approach=floor+d*1.25f;break;}
                    if(!approach.HasValue)continue;
                    var table=new GameObject("Funerary offering table · "+area.name+" "+count);table.transform.SetParent(wg.transform);
                    var support=Box("Weathered stone slab",table.transform,floor+Vector3.up*.8f,new Vector3(1.4f,.12f,.8f),stone).GetComponent<Collider>();
                    foreach(float dx in new[]{-.48f,.48f})Box("Iron trestle",table.transform,floor+new Vector3(dx,.37f,0),new Vector3(.12f,.74f,.55f),iron);
                    var p=Marker(table.transform,"Point "+(count+1),floor+Vector3.up*.87f).gameObject.AddComponent<MansionSpawnPoint>();p.room=area.name;p.support=support;p.approach=Marker(wg.transform,"Approach "+area.name+count,approach.Value);p.reachable=true;
                    // Small-note/fuse tables alternate with key/hammer tables; healing is added by existing policy.
                    p.allowedItems=count==0?49:57;
                    Physics.SyncTransforms();if(!p.IsValid()){Object.DestroyImmediate(p.approach.gameObject);Object.DestroyImmediate(table);continue;}
                    points.Add(p);count++;log.AppendLine("Spawn "+p.room+"/"+p.name+" "+p.transform.position+" approach="+approach);
                }
                if(count<2)throw new InvalidOperationException("Insufficient free supports in "+area.name);
            }
            world.points=points.ToArray();walk=new MansionWalkability(map.monsterStart.position,map.navigationBounds);
            var anchors=new List<Transform>();
            foreach(var area in map.areas.Where(a=>a.bounds.min.y>3))
                foreach(float dx in new[]{-2f,0,2f})
                {var p=area.approach.position+Vector3.right*dx;if(walk.CanReach(p)&&MonsterDestination.TryPosition(p,s.GetComponent<CapsuleCollider>(),out _))anchors.Add(Marker(wg.transform,"Daily spawn · "+area.name+dx,p));}
            days.survivorPoints=anchors.ToArray();if(anchors.Count<2)throw new InvalidOperationException("Missing safe upper-level daily spawns");
            var destinations=new List<MonsterDestination>();
            foreach(int i in new[]{0,1,2,3})
            {
                var area=map.areas[new[]{0,7,1,10}[i]];var pos=area.approach.position;
                if(!MonsterDestination.TryPosition(pos,m.GetComponent<CapsuleCollider>(),out _))throw new InvalidOperationException("Portal arrival blocked: "+area.name);
                var d=Marker(wg.transform,"Portal · "+area.name,pos).gameObject.AddComponent<MonsterDestination>();d.zone=(MonsterDestination.Zone)i;destinations.Add(d);
            }
            motor.GetComponent<MonsterAbilities>().BindDestinations(destinations.ToArray());
            // Keep dormant until LocalSeriesSession/OnlineWorld owns the round.
            round.SetActive(false);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            var build=EditorBuildSettings.scenes.ToList();if(!build.Any(s=>s.path==GameMaps.Path(1)))build.Add(new EditorBuildSettingsScene(GameMaps.Path(1),true));EditorBuildSettings.scenes=build.ToArray();
            log.AppendLine("Saved additive gameplay shell. "+points.Count+" spawns, 11 mechanisms, "+anchors.Count+" daily anchors. Original geometry retained.");
        }
        catch(Exception e){log.AppendLine("EXCEPTION "+e);throw;}
        finally {EditorSceneManager.ClosePreviewScene(preview);File.WriteAllText(Report,log.ToString());}
    }
}
