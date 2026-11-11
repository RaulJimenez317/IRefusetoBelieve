using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CombatBloodChecks
{
    const string Pending="CombatBloodChecks.Pending";
    static readonly Stack<IEnumerator> stack=new();static readonly StringBuilder report=new();
    static GameObject template,player,monster,ground,wall;static LocalCombat combat;
    static int runtimeErrors;static string firstError;static bool mansionMode;
    static string ReportPath=>mansionMode?"Logs/MansionBloodChecks.txt":"Logs/CombatBloodChecks.txt";
    static readonly Vector3 start=new(0,1.06f,1000);
    static CombatBloodChecks()
    {
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode){EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;}};
    }
    [MenuItem("Tools/Combat Blood/2 Run Confirmed Impact Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene changes first");
        EditorSceneManager.OpenScene(MonsterSetup.Scene);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    [MenuItem("Tools/Combat Blood/5 Run Mansion Integration Checks")]
    public static void RunMansion()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve scene changes first");
        SessionState.SetBool(Pending+".Mansion",true);EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Begin()
    {
        mansionMode=SessionState.GetBool(Pending+".Mansion",false);SessionState.SetBool(Pending+".Mansion",false);report.Clear();report.AppendLine("Automated Play Mode: existing combat authority, actual particles and rendered URP effect. Not manual gameplay.");
        runtimeErrors=0;firstError="";Application.logMessageReceived+=OnLog;
        if(mansionMode){stack.Clear();stack.Push(MansionSuite());EditorApplication.update+=Tick;return;}
        monster=UnityEngine.Object.FindAnyObjectByType<MonsterMotor>().gameObject;template=monster.GetComponent<MonsterMotor>().Combat.gameObject;template.SetActive(false);monster.GetComponent<MonsterInput>().enabled=false;
        ground=GameObject.CreatePrimitive(PrimitiveType.Cube);ground.transform.position=new Vector3(0,-.1f,1000);ground.transform.localScale=new Vector3(40,.2f,40);
        Camera.main.GetComponent<FollowCamera>().enabled=false;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();stack.Push(Suite());EditorApplication.update+=Tick;
    }
    static void Check(bool ok,string label){report.AppendLine((ok?"PASS ":"FAIL ")+label);Directory.CreateDirectory("Logs/CombatBlood");File.WriteAllText(ReportPath,report.ToString());if(!ok)throw new InvalidOperationException(label);}
    static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    static CombatBloodEffect Latest()=>UnityEngine.Object.FindAnyObjectByType<CombatBloodEffect>();
    static void NewPlayer(string profile)
    {
        if(player!=null)UnityEngine.Object.DestroyImmediate(player);
        player=UnityEngine.Object.Instantiate(template);SurvivorCharacterSetup.ApplyVisual(player,profile);player.transform.position=start;player.GetComponent<SurvivorInput>().enabled=false;player.SetActive(true);
        combat=player.GetComponent<LocalCombat>();monster.GetComponent<MonsterAttack>().Combat=combat;
        player.GetComponent<Rigidbody>().position=start;monster.GetComponent<Rigidbody>().position=start+Vector3.forward*1.2f;Physics.SyncTransforms();
    }
    static IEnumerator Suite()
    {
        var prefab=Resources.Load<CombatBloodEffect>("VFX/CombatBlood");
        Check(prefab!=null&&prefab.GetComponent<ParticleSystemRenderer>().sharedMaterial.shader.name=="Universal Render Pipeline/Particles/Unlit","native particle resource with existing URP shader");
        Check(prefab.GetComponent<ParticleSystemRenderer>().renderMode==ParticleSystemRenderMode.Stretch&&prefab.GetComponent<ParticleSystem>().main.maxParticles==64,"stronger spray uses velocity-aligned flecks and capacity for its full burst");
        foreach(string profile in new[]{"Duelista","YoungBoy","police"})
        {
            NewPlayer(profile);yield return Wait(.2f);int before=CombatBloodEffect.SpawnedCount;
            monster.GetComponent<Rigidbody>().position=start+Vector3.forward*5;Physics.SyncTransforms();yield return Wait(.12f);combat.TryAttack();
            Check(CombatBloodEffect.SpawnedCount==before&&combat.State.HitsToday==0,profile+" missed melee emits nothing");yield return Wait(1.05f);
            monster.GetComponent<Rigidbody>().position=start+Vector3.forward*1.2f;Physics.SyncTransforms();yield return Wait(.12f);combat.TryAttack(false);
            Check(CombatBloodEffect.SpawnedCount==before+1&&combat.State.HitsToday==1&&combat.State.Wounded,profile+" one valid wound emits exactly one burst");
            var effect=Latest();var particles=effect.GetComponent<ParticleSystem>();
            var splash=effect.GetComponentsInChildren<ParticleSystem>().Single(p=>p!=particles);
            Check(effect.EmittedSplashes==3&&splash.particleCount==3&&splash.GetComponent<ParticleSystemRenderer>().sharedMaterial.mainTexture.name=="BloodBurst",profile+" three large irregular main splashes use approved PNG");
            var initialDrops=new ParticleSystem.Particle[64];int initialCount=particles.GetParticles(initialDrops);
            Check(initialDrops.Take(initialCount).Select(p=>p.startSize).Distinct().Count()>10&&initialDrops.Take(initialCount).Any(p=>p.velocity.magnitude>1),profile+" flecks vary size and speed without generic circular texture");
            if(profile=="Duelista"){splash.Simulate(.04f,false,false,true);Capture();splash.Play();}
            Check(effect.Source==CombatBloodEffect.Kind.SurvivorHit&&particles.particleCount==48&&Vector3.Distance(effect.transform.position,player.transform.position)<.8f,profile+" visible forty-eight-drop burst near actual body contact");
            Check(effect.GetComponentsInChildren<Collider>().Length==0&&effect.GetComponentsInChildren<Rigidbody>().Length==0,profile+" presentation creates no gameplay physics components");
            combat.TryAttack(false);Check(CombatBloodEffect.SpawnedCount==before+1&&combat.State.HitsToday==1,profile+" protected/repeated hit emits nothing");
            // Editor wall-clock waits need not equal the particle simulation age (shader compilation / slow frames).
            // Sample this actual system at a controlled simulation interval, and verify descent directly.
            float simulationBefore=particles.time;particles.Simulate(.25f,false,false,true);
            var buffer=new ParticleSystem.Particle[64];int count=particles.GetParticles(buffer);
            report.AppendLine("DIAGNOSTIC "+profile+" particles before="+simulationBefore+" after="+particles.time+" live="+count+" minVY="+(count>0?buffer.Take(count).Min(p=>p.velocity.y):0));
            Check(count>0&&buffer.Take(count).Any(p=>p.velocity.y<0),profile+" actual droplets fall under particle gravity at known simulation age");particles.Play();
            Check(particles.GetComponent<ParticleSystemRenderer>().sharedMaterial.mainTexture.name=="BloodBranches",profile+" secondary drops use irregular approved branches");
            Check(particles.collision.enabled&&particles.collision.type==ParticleSystemCollisionType.Planes,profile+" droplets collide with sampled real floor plane");
            
            yield return Wait(1.75f);Check(effect==null,profile+" burst and collision plane destroyed within 1.6 seconds");
            var trap=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Trap),new Vector3(-.20125f,.03f,1000.0023f),Quaternion.identity).GetComponent<BearTrap>();yield return Wait(.15f);
            Check(trap.HasCaptive&&CombatBloodEffect.SpawnedCount==before+2&&Latest().Source==CombatBloodEffect.Kind.Trap,profile+" actual trap capture emits once at feet");
            report.AppendLine("DIAGNOSTIC trap emitted="+Latest().EmittedDrops+" live="+Latest().GetComponent<ParticleSystem>().particleCount+" sim="+Latest().GetComponent<ParticleSystem>().time);
            Check(Latest().EmittedDrops==32,profile+" bear trap emits exactly thirty-two drops (not a later live-particle count)");
            trap.TryCatch(player);Check(CombatBloodEffect.SpawnedCount==before+2,profile+" remaining in trap does not emit repeated blood");
            player.GetComponent<SurvivorRestraint>().Release();Check(combat.State.HitsToday==1&&CombatBloodEffect.SpawnedCount==before+2,profile+" freeing trap adds neither wounds nor another burst");yield return Wait(1.7f);
        }
        NewPlayer("Duelista");yield return Wait(.2f);int previous=CombatBloodEffect.SpawnedCount;
        Check(player.GetComponent<SurvivorAbilities>().TryActivate(),"Parry setup");combat.TryAttack();
        Check(combat.State.HitsToday==0&&combat.MonsterStatus.IsStunned&&CombatBloodEffect.SpawnedCount==previous,"successful parry emits no survivor or monster blood");
        combat.TryAttack();Check(CombatBloodEffect.SpawnedCount==previous,"stunned monster cannot emit hit blood");yield return Wait(combat.MonsterStatus.Remaining+.15f);
        NewPlayer("YoungBoy");yield return Wait(.15f);player.GetComponentInChildren<Animator>().transform.parent.rotation=Quaternion.Euler(0,180,0);Check(player.GetComponent<SurvivorAbilities>().TryActivate(),"Dodge setup away from monster");yield return Wait(.38f);combat.TryAttack();
        Check(combat.State.HitsToday==0&&CombatBloodEffect.SpawnedCount==previous,"successful physical dodge out of reach emits no blood");
        NewPlayer("police");var ability=player.GetComponent<SurvivorAbilities>();monster.GetComponent<Rigidbody>().position=start+Vector3.forward*6;Physics.SyncTransforms();yield return Wait(.2f);
        Camera.main.transform.position=start+new Vector3(0,1,-3);Camera.main.transform.LookAt(monster.transform.position);Check(ability.TryActivate(),"Police aim setup");yield return Wait(.2f);
        Check(ability.TryFire()&&combat.MonsterStatus.IsStunned&&CombatBloodEffect.SpawnedCount==previous+1,"actual confirmed pistol hit emits monster blood");
        var shot=Latest();Check(shot.Source==CombatBloodEffect.Kind.MonsterShot&&shot.GetComponent<ParticleSystem>().particleCount==5&&Vector3.Distance(shot.transform.position,ability.LastShotEnd)<.05f,"monster shot uses only five drops at raycast hit");
        Check(!ability.TryFire()&&CombatBloodEffect.SpawnedCount==previous+1&&ability.State.Remaining(Time.timeAsDouble)>89,"cooldown rejects repeated blood and keeps ninety seconds");yield return Wait(1.7f);
        NewPlayer("police");ability=player.GetComponent<SurvivorAbilities>();monster.GetComponent<Rigidbody>().position=start+Vector3.forward*6;Physics.SyncTransforms();yield return Wait(.2f);
        Camera.main.transform.LookAt(monster.transform.position);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=start+Vector3.forward*3;wall.transform.localScale=new Vector3(4,4,.15f);Physics.SyncTransforms();ability.TryActivate();ability.TryFire();
        Check(CombatBloodEffect.SpawnedCount==previous+1&&ability.Notice=="Disparo fallido","wall-blocked pistol shot emits no blood");UnityEngine.Object.DestroyImmediate(wall);
        NewPlayer("police");ability=player.GetComponent<SurvivorAbilities>();yield return Wait(.2f);
        var decoy=GameObject.CreatePrimitive(PrimitiveType.Capsule);decoy.transform.position=start+Vector3.right*4;var other=decoy.AddComponent<LocalMonsterStatus>();Physics.SyncTransforms();Camera.main.transform.LookAt(decoy.transform.position);ability.TryActivate();ability.TryFire();
        Check(!other.IsStunned&&CombatBloodEffect.SpawnedCount==previous+1,"shot at a different identity emits no monster blood");UnityEngine.Object.DestroyImmediate(decoy);
        yield return Wait(combat.MonsterStatus.Remaining+.15f);NewPlayer("Duelista");yield return Wait(.2f);int timedBefore=CombatBloodEffect.SpawnedCount;
        Check(monster.GetComponent<MonsterAttack>().TryAttack(),"actual animated melee setup");yield return Wait(.1f);
        Check(CombatBloodEffect.SpawnedCount==timedBefore,"animated windup cannot emit blood before contact");
        double contactDeadline=Time.timeAsDouble+3;while(Time.timeAsDouble<contactDeadline&&CombatBloodEffect.SpawnedCount==timedBefore)yield return null;
        Check(combat.State.HitsToday==1&&CombatBloodEffect.SpawnedCount==timedBefore+1,"actual animated contact applies one wound and one burst");yield return Wait(.3f);
        Check(CombatBloodEffect.SpawnedCount==timedBefore+1,"rest of attack animation cannot emit another burst");yield return Wait(1.7f);
        for(int i=0;i<20;i++)CombatBloodEffect.Spawn(player,start,Vector3.up,CombatBloodEffect.Kind.SurvivorHit);
        Check(CombatBloodEffect.ActiveCount==CombatBloodEffect.Limit&&UnityEngine.Object.FindObjectsByType<CombatBloodEffect>().Count(x=>x.gameObject.activeInHierarchy)<=8,"hard cap of eight visible bursts under stress");
        yield return Wait(1.8f);Check(CombatBloodEffect.ActiveCount==0&&UnityEngine.Object.FindObjectsByType<CombatBloodEffect>().Length==0,"all stress particles and helper objects cleaned up");
        yield return GroundMarks();
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=player.transform.position+Vector3.right*2;wall.transform.localScale=new Vector3(.2f,3,3);Physics.SyncTransforms();
        Check(CombatBloodGroundMark.TryWall(player,player.transform.position,Vector3.right,.8f),"approved wall splash on a real supported receiving plane");
        wall.transform.position=player.transform.position+Vector3.right*3.3f;Physics.SyncTransforms();
        Check(CombatBloodGroundMark.TryWall(player,player.transform.position,Vector3.right,.8f),"wall splash reaches nearby surface beyond old 2.5 metre limit");
        wall.transform.position=player.transform.position+Vector3.right*4;Physics.SyncTransforms();
        Check(!CombatBloodGroundMark.TryWall(player,player.transform.position,Vector3.right,.8f),"wall splash still respects bounded 3.5 metre reach");
        Check(!CombatBloodGroundMark.TryWall(player,player.transform.position+Vector3.up*5,Vector3.right,.8f),"no floating wall splash without receiving geometry");
        yield return WallCases();
        Check(Resources.LoadAll<Material>("VFX/BloodSurfaces").Length==3,"all three approved surface variants are included in player resources");
        Check(runtimeErrors==0,"no runtime errors or exceptions during blood and ground-trail checks: "+firstError);
    }
    static IEnumerator WallCases()
    {
        if(wall!=null)UnityEngine.Object.DestroyImmediate(wall);
        Vector3 origin=player.transform.position;monster.GetComponent<Rigidbody>().position=origin+Vector3.right*12;monster.GetComponent<Rigidbody>().linearVelocity=Vector3.zero;
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime narrow receiver";wall.transform.position=origin+Vector3.forward*2;wall.transform.localScale=new Vector3(.5f,3,.12f);Physics.SyncTransforms();
        Check(CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out var fit)&&fit.size<1.2f,"narrow solid wall accepts a smaller fully supported stain");
        Check(CombatBloodGroundMark.TryFindWall(player,origin-Vector3.up*.65f,(Vector3.forward-Vector3.up*.7f).normalized,1.2f,out _),"low crouched impact can reach a nearby wall through upward secondary spray");
        UnityEngine.Object.DestroyImmediate(wall);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime oblique receiver";wall.transform.position=origin+Quaternion.Euler(0,35,0)*Vector3.forward*2;wall.transform.rotation=Quaternion.Euler(0,35,0);wall.transform.localScale=new Vector3(1.3f,3,.12f);Physics.SyncTransforms();
        Check(!Physics.Raycast(origin,Vector3.forward,3.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out _),"spray fan reaches a side wall that the central ray misses");
        UnityEngine.Object.DestroyImmediate(wall);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime lateral receiver";wall.transform.position=origin+Vector3.right*2.8f;wall.transform.localScale=new Vector3(.12f,3,1.5f);Physics.SyncTransforms();
        Check(CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out _),"lateral flecks reach a nearby side panel without a backward search");
        wall.transform.position=origin+Vector3.back*2;wall.transform.rotation=Quaternion.identity;Physics.SyncTransforms();Check(!CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out _),"forward spray never searches behind the victim");
        UnityEngine.Object.DestroyImmediate(wall);wall=new GameObject("Runtime empty doorway");
        foreach(int sign in new[]{-1,1}){var post=GameObject.CreatePrimitive(PrimitiveType.Cube);post.transform.SetParent(wall.transform);post.transform.position=origin+new Vector3(sign*.9f,0,2);post.transform.localScale=new Vector3(.18f,3,.12f);}Physics.SyncTransforms();
        Check(!CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out _),"open doorway and undersized posts never receive a bridging floating stain");
        UnityEngine.Object.DestroyImmediate(wall);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime offset collision proxy";wall.transform.position=origin+Vector3.forward*2;wall.transform.localScale=new Vector3(3,3,.12f);wall.GetComponent<MeshRenderer>().enabled=false;
        var skin=GameObject.CreatePrimitive(PrimitiveType.Cube);UnityEngine.Object.DestroyImmediate(skin.GetComponent<Collider>());skin.transform.SetParent(wall.transform,false);skin.transform.localPosition=Vector3.forward*.5f;Physics.SyncTransforms();
        Check(CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out fit)&&Mathf.Abs(fit.point.z-skin.GetComponent<Renderer>().bounds.min.z)<.002f,"stain resolves visible mesh instead of a mismatched collision proxy");
        UnityEngine.Object.DestroyImmediate(wall);wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime relief wall";wall.transform.position=origin+Vector3.forward*2;wall.transform.localScale=new Vector3(3,3,.1f);wall.GetComponent<MeshRenderer>().enabled=false;
        skin=new GameObject("Runtime relief visual",typeof(MeshFilter),typeof(MeshRenderer));skin.transform.SetParent(wall.transform,false);
        var mesh=new Mesh{name="Runtime relief fixture mesh"};var vertices=new Vector3[9];var uv=new Vector2[9];var triangles=new int[24];int cursor=0;
        for(int y=0;y<3;y++)for(int x=0;x<3;x++){int i=y*3+x;float xx=x*.5f-.5f;vertices[i]=new Vector3(xx,y*.5f-.5f,-.5f+xx*xx*.8f);uv[i]=new Vector2(x*.5f,y*.5f);if(x<2&&y<2){triangles[cursor++]=i;triangles[cursor++]=i+3;triangles[cursor++]=i+1;triangles[cursor++]=i+1;triangles[cursor++]=i+3;triangles[cursor++]=i+4;}}
        mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();skin.GetComponent<MeshFilter>().sharedMesh=mesh;skin.GetComponent<MeshRenderer>().sharedMaterial=wall.GetComponent<MeshRenderer>().sharedMaterial;Physics.SyncTransforms();
        Check(CombatBloodGroundMark.TryFindWall(player,origin,Vector3.forward,1.2f,out fit)&&fit.vertices!=null,"small wall relief produces a supported conforming patch");
        int before=CombatBloodGroundMark.SpawnedCount;Check(CombatBloodGroundMark.TryWall(player,origin,Vector3.forward,1.2f)&&CombatBloodGroundMark.SpawnedCount==before+1,"wall projection creates exactly one stain per request");
        var mark=UnityEngine.Object.FindObjectsByType<CombatBloodGroundMark>().Single(m=>m.GetComponent<MeshFilter>().sharedMesh.name=="Temporary supported wall blood");var owned=mark.GetComponent<MeshFilter>().sharedMesh;
        Check(owned.vertexCount==25&&mark.GetComponentsInChildren<Collider>().Length==0,"conforming mark uses only twenty-five visual vertices and no collider");
        UnityEngine.Object.DestroyImmediate(wall);wall=null;UnityEngine.Object.DestroyImmediate(mesh);yield return Wait(7.3f);
        Check(mark==null&&owned==null,"temporary wall mark and its private mesh expire together");
    }
    static IEnumerator MansionSuite()
    {
        var pipeline=QualitySettings.renderPipeline;
        Check(CombatBloodEffect.PresentationOverride==null,"production uses shared effect without demo override");
        var session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();
        Check(session.Advance()&&session.Advance()&&session.Advance(),"MansionEscapeScene assigns roles and starts actual round");
        Check(session.Puzzles!=null&&session.Puzzles.Ready&&session.State.Current==SeriesState.Phase.Playing,"52 spawns and mechanism access validations allow playing");
        yield return Wait(3.5f);
        combat=session.Combat;player=combat.gameObject;monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>().gameObject;
        player.GetComponent<SurvivorInput>().enabled=false;monster.GetComponent<MonsterInput>().enabled=false;
        var body=monster.GetComponent<Rigidbody>();var survivor=player.GetComponent<Rigidbody>();
        var follow=session.RoundInstance.GetComponentInChildren<FollowCamera>();follow.enabled=false;
        var capsule=monster.GetComponent<CapsuleCollider>();Vector3 candidate=default;bool found=false;
        foreach(var direction in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
        {
            Vector3 point=survivor.position+direction*1.35f+Vector3.up*.1f;
            Vector3 centre=point+capsule.center;float radius=capsule.radius,height=capsule.height;
            bool blocked=Physics.OverlapCapsule(centre+Vector3.up*(height*.5f-radius),centre-Vector3.up*(height*.5f-radius),radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(c=>!MansionWalkability.Actor(c));
            if(blocked||!Physics.Raycast(point+Vector3.up*.2f,Vector3.down,out var floor,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||floor.normal.y<.8f)continue;
            if(Physics.Linecast(point,survivor.worldCenterOfMass,out var obstacle,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&obstacle.rigidbody!=survivor)continue;
            candidate=point;found=true;break;
        }
        Check(found,"existing upstairs room has physically clear test approach, no furniture moved");
        body.position=candidate+(candidate-survivor.position).normalized*3;Physics.SyncTransforms();yield return Wait(.15f);
        int before=CombatBloodEffect.SpawnedCount;combat.TryAttack(false);Check(CombatBloodEffect.SpawnedCount==before&&combat.State.HitsToday==0,"real mansion out-of-range attack creates no effect");yield return Wait(1.1f);
        body.position=candidate;body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.2f);
        var attack=monster.GetComponent<MonsterAttack>();Check(attack.TryAttack(),"mansion monster requests existing animated melee");yield return Wait(.1f);
        Check(CombatBloodEffect.SpawnedCount==before,"mansion windup creates no premature blood");
        double end=Time.timeAsDouble+4;while(CombatBloodEffect.SpawnedCount==before&&Time.timeAsDouble<end)yield return null;
        Check(CombatBloodEffect.SpawnedCount==before+1&&combat.State.HitsToday==1,"mansion animated contact confirms one wound and one effect");
        var effect=Latest();Check(effect!=null&&effect.EmittedSplashes==3&&effect.EmittedDrops==48,"mansion loads integrated large PNG splash and varied flecks");
        var camera=follow.GetComponent<Camera>();camera.transform.position=survivor.position+(candidate-survivor.position).normalized*3+Vector3.up*1.15f+Vector3.right*.7f;camera.transform.LookAt(survivor.position-Vector3.up*.1f);
        foreach(var ps in effect.GetComponentsInChildren<ParticleSystem>())ps.Simulate(.06f,false,false,true);
        Capture();yield return Wait(.4f);
        Check(CombatBloodGroundMark.ActiveCount>0&&UnityEngine.Object.FindObjectsByType<CombatBloodGroundMark>().All(m=>m.GetComponent<MeshRenderer>().sharedMaterial.mainTexture.name.StartsWith("Blood")),"mansion actual receiving floor has approved transparent splatter");
        Check(CombatBloodEffect.SpawnedCount==before+1,"one swing never duplicates blood");
        Check(QualitySettings.renderPipeline==pipeline,"mansion render pipeline remains unchanged");
        yield return Wait(8f);Check(CombatBloodEffect.ActiveCount==0&&CombatBloodGroundMark.ActiveCount==0&&CombatBloodTrail.ActiveCount==0,"mansion effect and trails completely expire");
        Check(runtimeErrors==0,"no errors during real mansion blood integration: "+firstError);
    }
    static IEnumerator GroundMarks()
    {
        yield return Wait(CombatBloodGroundMark.Duration+.2f);
        Check(CombatBloodGroundMark.ActiveCount==0&&CombatBloodTrail.ActiveCount==0,"previous combat trails and ground marks expire");
        NewPlayer("Duelista");yield return Wait(.2f);int before=CombatBloodGroundMark.SpawnedCount;
        combat.TryAttack(false);yield return Wait(.3f);
        Check(CombatBloodGroundMark.SpawnedCount==before+1,"valid machete impact leaves a supported ground splash");
        var first=UnityEngine.Object.FindAnyObjectByType<CombatBloodGroundMark>();
        Check(first!=null&&first.Opacity>.8f&&first.transform.position.y>.001f&&first.transform.position.y<.03f,"ground splash is visible just above actual floor");
        var body=player.GetComponent<Rigidbody>();for(int i=0;i<4;i++){body.position+=Vector3.right*.55f;Physics.SyncTransforms();yield return Wait(.25f);}
        Check(CombatBloodGroundMark.SpawnedCount>=before+4&&CombatBloodGroundMark.ActiveCount<=CombatBloodGroundMark.Limit,"moving victim leaves spaced temporary drops");
        Check(UnityEngine.Object.FindObjectsByType<CombatBloodGroundMark>().All(m=>m.GetComponent<Collider>()==null&&m.GetComponent<Rigidbody>()==null),"ground trail cannot block physics or interactions");
        CaptureGround("Machete-trail");
        Check(!CombatBloodGroundMark.TrySpawn(player,new Vector3(60,0,1000),.6f),"ground mark rejected without support");
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.position=new Vector3(5,1,1000);wall.transform.localScale=new Vector3(.15f,2,3);Physics.SyncTransforms();
        Check(!CombatBloodGroundMark.TrySpawn(player,new Vector3(4.85f,0,1000),.65f),"ground mark rejected when footprint crosses wall");UnityEngine.Object.DestroyImmediate(wall);
        yield return Wait(3.2f);Check(first!=null&&first.Opacity>0&&first.Opacity<.8f,"ground splash gradually fades after its readable hold");
        yield return Wait(4f);Check(CombatBloodGroundMark.ActiveCount==0&&CombatBloodTrail.ActiveCount==0,"all marks disappear after their seven-second lifetime");
        int beforeTeleport=CombatBloodGroundMark.SpawnedCount;CombatBloodTrail.Begin(player,body.position,CombatBloodEffect.Kind.SurvivorHit);body.position+=Vector3.right*4;Physics.SyncTransforms();yield return Wait(.1f);
        Check(CombatBloodTrail.ActiveCount==0&&CombatBloodGroundMark.SpawnedCount==beforeTeleport,"teleport cancels trail without drawing across the discontinuity");
        int after=CombatBloodGroundMark.SpawnedCount;
        for(int i=0;i<30;i++)Check(CombatBloodGroundMark.TrySpawn(player,new Vector3((i%6)*.8f,0,1002+(i/6)*.6f),.3f),"stress supported ground mark "+i);
        Check(CombatBloodGroundMark.ActiveCount==24&&CombatBloodGroundMark.SpawnedCount==after+30,"ground stains capped at twenty-four visible marks");
        var owner=new GameObject("Runtime round cleanup owner");foreach(var mark in UnityEngine.Object.FindObjectsByType<CombatBloodGroundMark>())mark.transform.SetParent(owner.transform,true);UnityEngine.Object.Destroy(owner);yield return Wait(.1f);
        Check(CombatBloodGroundMark.ActiveCount==0,"destroying round owner removes its ground traces immediately");
        NewPlayer("police");yield return Wait(.2f);var trap=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Trap),new Vector3(-.20125f,.03f,1000.0023f),Quaternion.identity).GetComponent<BearTrap>();yield return Wait(.35f);
        Check(trap.HasCaptive&&Latest().GetComponent<ParticleSystem>().particleCount>0&&CombatBloodGroundMark.ActiveCount==1,"bear trap emits a larger burst and one visible foot pool");
        CaptureGround("Trap-pool");yield return Wait(5.1f);
        Check(trap.HasCaptive&&CombatBloodTrail.ActiveCount==1&&CombatBloodGroundMark.ActiveCount==1,"trap keeps one pool without accumulating marks while victim is restrained");
        int beforeRelease=CombatBloodGroundMark.SpawnedCount;player.GetComponent<SurvivorRestraint>().Release();player.GetComponent<Rigidbody>().position+=Vector3.right*.6f;Physics.SyncTransforms();yield return Wait(.25f);
        Check(CombatBloodGroundMark.SpawnedCount==beforeRelease+1,"freed bear-trap victim can leave a short foot trail");yield return Wait(7.3f);
        Check(CombatBloodGroundMark.ActiveCount==0&&CombatBloodTrail.ActiveCount==0,"trap pool fades and is cleaned after release");
    }
    static void CaptureGround(string name)
    {
        var camera=Camera.main;var centre=player.transform.position;camera.transform.position=centre+new Vector3(-1.4f,1.4f,-2.7f);camera.transform.LookAt(centre-Vector3.up*.45f);WriteImage(name);
    }
    static void WriteImage(string name)
    {
        var camera=Camera.main;var rt=RenderTexture.GetTemporary(1280,720,24);var old=camera.targetTexture;var active=RenderTexture.active;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes("Logs/CombatBlood/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);}
        finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
    }
    static void Capture()
    {
        var camera=Camera.main;
        if(mansionMode)
        {
            Vector3 focus=player.transform.position+Vector3.up*.1f,best=focus;float distance=0;
            for(int i=0;i<12;i++)
            {
                Vector3 direction=Quaternion.Euler(0,i*30,0)*new Vector3(0,.3f,1).normalized;float free=2.8f;
                foreach(var hit in Physics.SphereCastAll(focus,.12f,direction,free,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))if(!MansionWalkability.Actor(hit.collider))free=Mathf.Min(free,Mathf.Max(0,hit.distance-.15f));
                if(free>distance){distance=free;best=focus+direction*free;}
            }
            camera.transform.position=best;camera.transform.LookAt(focus);camera.nearClipPlane=.05f;
        }
        else {camera.transform.position=player.transform.position+new Vector3(-1.6f,.8f,.3f);camera.transform.LookAt(player.transform.position);}
        var rt=RenderTexture.GetTemporary(1280,720,24);var old=camera.targetTexture;var active=RenderTexture.active;
        try{camera.targetTexture=rt;camera.Render();RenderTexture.active=rt;var image=new Texture2D(1280,720,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,1280,720),0,0);image.Apply();File.WriteAllBytes((mansionMode?"Logs/CombatBlood/Mansion-hit.png":"Logs/CombatBlood/Hit.png"),image.EncodeToPNG());UnityEngine.Object.Destroy(image);}
        finally{camera.targetTexture=old;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);}
    }
    static void Tick(){try{if(stack.Count==0){Finish();return;}var routine=stack.Peek();if(!routine.MoveNext())stack.Pop();else if(routine.Current is IEnumerator nested)stack.Push(nested);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void OnLog(string message,string trace,LogType type){if(type==LogType.Error||type==LogType.Exception||type==LogType.Assert){runtimeErrors++;if(firstError=="")firstError=message;}}
    static void Finish(){File.WriteAllText(ReportPath,report.ToString());Debug.Log("Combat blood checks finished\n"+report);stack.Clear();EditorApplication.update-=Tick;Application.logMessageReceived-=OnLog;EditorApplication.isPlaying=false;}
}
