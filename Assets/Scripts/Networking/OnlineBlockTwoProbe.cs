#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Two real players; only fixture placement is performed by the authoritative test Host.</summary>
public sealed class OnlineBlockTwoProbe : MonoBehaviour
{
    private string folder,peer;private bool host;private int profile,seat,checks;
    private OnlineSessionController session;private OnlinePlayerInput sampler;
    private double booted;private bool fatal;
    private void Awake(){booted=Time.realtimeSinceStartupAsDouble;Application.logMessageReceived+=OnLog;}
    private void OnLog(string message,string stack,UnityEngine.LogType type)
    {if(type==UnityEngine.LogType.Exception&&!fatal){fatal=true;if(!string.IsNullOrEmpty(folder))File.AppendAllText(folder+"/"+peer+".txt","FAIL Runtime exception: "+message+"\n");}}
    private void Update(){if(fatal)Application.Quit(2);else if(Time.realtimeSinceStartupAsDouble-booted>240){File.AppendAllText(folder+"/"+peer+".txt","FAIL Probe watchdog timeout\n");Application.Quit(2);}}
    private void OnDestroy()=>Application.logMessageReceived-=OnLog;
    private static string Arg(string name,string fallback="")=>Environment.GetCommandLineArgs().FirstOrDefault(s=>s.StartsWith(name+"="))?.Substring(name.Length+1)??fallback;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string role=Arg("--combatProbe");if(role=="")return;
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        var go=new GameObject("Explicit two process combat probe");DontDestroyOnLoad(go);
        var probe=go.AddComponent<OnlineBlockTwoProbe>();probe.host=role=="host";probe.peer=role;probe.folder=Arg("--probeFolder");probe.profile=int.Parse(Arg("--probeProfile","0"));probe.StartCoroutine(probe.Run());
    }
    private void Check(bool ok,string label)
    {
        File.AppendAllText(folder+"/"+peer+".txt",(ok?"PASS ":"FAIL ")+label+"\n");checks++;
        if(!ok){Application.Quit(2);throw new InvalidOperationException(label);}
    }
    private IEnumerator Wait(Func<bool> predicate,string label,float seconds=90)
    { double until=Time.realtimeSinceStartupAsDouble+seconds;while(!predicate()&&Time.realtimeSinceStartupAsDouble<until)yield return null;if(!predicate())File.AppendAllText(folder+"/"+peer+".txt","DIAGNOSTIC scene="+UnityEngine.SceneManagement.SceneManager.GetActiveScene().name+" requested="+session?.GameplayRequested+" stage="+session?.Snapshot?.stage+" peers="+session?.LoadedPeerCount+" world="+(OnlineWorld.Instance!=null)+" actors="+FindObjectsByType<OnlineActor>().Length+"\n");Check(predicate(),label); }
    private IEnumerator Barrier(string phase)
    {
        File.WriteAllText(folder+"/"+peer+"-"+phase,"ok");
        yield return Wait(()=>File.Exists(folder+"/"+(host?"client":"host")+"-"+phase),"Both peers: "+phase);
    }
    private Button TextButton(string text)=>FindObjectsByType<Button>().First(b=>b.GetComponentInChildren<TMP_Text>()?.text==text);
    private IEnumerator Run()
    {
        Directory.CreateDirectory(folder);File.WriteAllText(folder+"/"+peer+".txt","");yield return null;yield return null;
        OnlineSessionController.TestRoleDraw=()=>int.Parse(Arg("--survivorSeat","1"));
        session=OnlineSessionController.Open();sampler=session.GetComponent<OnlinePlayerInput>();
        if(!host)yield return Wait(()=>File.Exists(folder+"/code"),"Host room code");
        var start=session.Connect(host,host?"":File.ReadAllText(folder+"/code"),host?"Ana":"Bruno","sa",(GameMaps.Choice)int.Parse(Arg("--map","0")));
        yield return Wait(()=>start.IsCompleted,"Connected to Photon");Check(session.Runner!=null&&session.Runner.IsRunning,"Transport is real");
        var conditions=session.Runner.Config.NetworkConditions;
        File.AppendAllText(folder+"/"+peer+".txt","RATES "+TickRate.Resolve(session.Runner.Config.Simulation.TickRateSelection)+" legacy="+OnlineResponseSettings.LegacyTiming+"\n");
        bool requested=float.Parse(Arg("--netDelayMs","0"),System.Globalization.CultureInfo.InvariantCulture)>0 || float.Parse(Arg("--netJitterMs","0"),System.Globalization.CultureInfo.InvariantCulture)>0 || float.Parse(Arg("--netLoss","0"),System.Globalization.CultureInfo.InvariantCulture)>0;
        Check(conditions.Enabled==requested,"Runtime network simulation configuration matches requested profile");
        File.AppendAllText(folder+"/"+peer+".txt",FormattableString.Invariant($"CONDITIONS enabled={conditions.Enabled} delay_setting_ms={conditions.DelayMin*1000} jitter_ms={conditions.AdditionalJitter*1000} loss_setting={conditions.LossChanceMin}\n"));
        if(host)File.WriteAllText(folder+"/code",session.RoomCode);
        yield return Wait(()=>session.Snapshot?.stage==OnlinePreparationState.Stage.Ceremony,"Authoritative assignment");seat=session.Snapshot.seat;
        yield return Wait(()=>FindObjectsByType<Button>().Any(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR")&&!FindAnyObjectByType<RoleAssignmentView>().IsAnimating,"Ceremony bound and complete");TextButton("CONTINUAR").onClick.Invoke();
        yield return Wait(()=>session.Snapshot.stage==OnlinePreparationState.Stage.Choosing,"Role screens");
        bool survivor=seat==session.Snapshot.survivor;
        yield return Wait(()=>survivor?FindAnyObjectByType<SurvivorSelectionView>()!=null:FindAnyObjectByType<MonsterBriefingView>()!=null,"Own role view");yield return null;yield return null;
        if(survivor){FindObjectsByType<Button>().First(b=>b.name=="Superviviente "+(profile+1)).onClick.Invoke();TextButton("CONFIRMAR SELECCIÓN").onClick.Invoke();}
        else FindObjectsByType<Button>().First(b=>b.name=="ESTOY LISTO").onClick.Invoke();
        yield return Wait(()=>OnlineWorld.Instance!=null&&OnlineWorld.Instance.Bound,"Fusion loads and binds same mansion",150);
        yield return Wait(()=>sampler.Actor!=null,"Owned actor assigned");
        Check(sampler.Actor.HasInputAuthority&&sampler.Actor.Object.InputAuthority==session.Runner.LocalPlayer,"Exclusive input authority");
        if(!host)Check(sampler.Actor.Object.ForceRemoteRenderTimeframe,"Owned Client actor uses authoritative remote render buffers");
        Check(FindObjectsByType<OnlineActor>().Length==2,"Exactly two actors");
        Check(FindObjectsByType<NetworkRunner>().Count(r=>r.IsRunning)==1,"Exactly one running Runner per process");
        Check(FindObjectsByType<LocalPlayerMovement>().Length==1&&FindObjectsByType<MonsterMotor>().Length==1,"Original template actors inactive");
        Check(sampler.Actor.IsMonster!=survivor,"Role independent from Host identity");
        Check(OnlineWorld.Instance.Follow.enabled,"One local following camera");
        Check(FindObjectsByType<LocalSeriesSession>().All(s=>!s.enabled),"Local round authority dormant online");
        yield return Wait(()=>OnlineRound.Instance!=null&&OnlineRound.Instance.Bound&&OnlineRound.Instance.World.combat.State.CanAct,"Full online round ready after Day 1");
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Cooldown>8&&OnlineWorld.Instance.Monster.Cooldown>8&&OnlineWorld.Instance.Monster.TrapCooldown>8,"Host replicates ten-second initial wait for both roles and traps",3);
        Check(OnlineRound.Instance.World.Ready,"Same combat runs with real puzzle authority active");
        Check(!session.GetComponent<OnlineLobbyView>().CancelBannerVisible,"Preparation banner does not cover gameplay scoreboard");
        Check(!sampler.Actor.GetComponentInChildren<Animator>().applyRootMotion,"No root motion");
        yield return Barrier("spawn");
        if(Arg("--captureOnline")=="1")ScreenCapture.CaptureScreenshot(Path.Combine(folder,peer+"-mansion.png"));
        var actor=sampler.Actor;Vector3 before=actor.transform.position;
        var metrics=session.GetComponent<OnlineDiagnostics>();metrics.Phase="movement";
        File.AppendAllText(folder+"/"+peer+".txt","CLOCK fusionHz="+session.Runner.TickRate+" physicsHz="+(1/Time.fixedDeltaTime)+"\n");
        var animated=actor.GetComponentInChildren<Animator>();var foot=animated.GetBoneTransform(HumanBodyBones.LeftFoot);Vector3 footBefore=actor.transform.InverseTransformPoint(foot.position);
        bool walked=false,posed=false;double movementStarted=Time.realtimeSinceStartupAsDouble,movementEnd=movementStarted+1.2;
        double moveResponse=-1,walkResponse=-1;float measuredWalk=0;
        sampler.ProbeInput=Input(new Vector2(.35f,0));
        while(Time.realtimeSinceStartupAsDouble<movementEnd)
        {
            measuredWalk=Mathf.Max(measuredWalk,Vector3.ProjectOnPlane(actor.Velocity,Vector3.up).magnitude);
            var clip=animated.GetCurrentAnimatorStateInfo(0);walked|=clip.IsName("Walk")||clip.IsName("Walking");
            posed|=(actor.transform.InverseTransformPoint(foot.position)-footBefore).sqrMagnitude>.0001f;
            if(moveResponse<0&&Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude>.02f)moveResponse=(Time.realtimeSinceStartupAsDouble-movementStarted)*1000;
            var next=animated.GetNextAnimatorStateInfo(0);
            if(walkResponse<0&&(walked||animated.IsInTransition(0)&&(next.IsName("Walk")||next.IsName("Walking"))))walkResponse=(Time.realtimeSinceStartupAsDouble-movementStarted)*1000;
            yield return null;
        }
        foreach(var observed in new[]{OnlineWorld.Instance.Monster,OnlineWorld.Instance.Survivor})
            File.AppendAllText(folder+"/"+peer+".txt","ACTIVE monster="+observed.IsMonster+" move="+observed.Controls.Move+" networkMove="+observed.RequestedMove+" body="+observed.GetComponent<Rigidbody>().position+" transform="+observed.transform.position+" velocity="+observed.GetComponent<Rigidbody>().linearVelocity+" motor="+(observed.IsMonster?observed.GetComponent<MonsterMotor>().enabled:observed.GetComponent<LocalPlayerMovement>().enabled)+" dir="+(observed.IsMonster?observed.GetComponent<MonsterMotor>().Direction:observed.GetComponent<LocalPlayerMovement>().MoveDirection)+"\n");
        sampler.ProbeInput=Input(Vector2.zero);double releasedAt=Time.realtimeSinceStartupAsDouble;
        yield return Wait(()=>actor.RequestedMove.sqrMagnitude<.001f&&Vector3.ProjectOnPlane(actor.Velocity,Vector3.up).magnitude<.1f,"Released input stops actor",3);
        File.AppendAllText(folder+"/"+peer+".txt","MOTION before="+before+" after="+actor.transform.position+" inputs="+session.InputsSubmitted+" accepted="+actor.InputSamples+" requested="+actor.RequestedMove+" velocity="+actor.Velocity+" body="+actor.GetComponent<Rigidbody>().isKinematic+" constraints="+actor.GetComponent<Rigidbody>().constraints+" flags="+actor.Flags+" physics="+Physics.simulationMode+"\n");
        Check(Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude>.25f,"Own input moves actor via Host physics");
        File.AppendAllText(folder+"/"+peer+".txt",FormattableString.Invariant($"RESPONSE move_ms={moveResponse:F1} walk_animation_ms={walkResponse:F1}\n"));
        File.AppendAllText(folder+"/"+peer+".txt","STOP_ECHO_MS "+((Time.realtimeSinceStartupAsDouble-releasedAt)*1000).ToString(System.Globalization.CultureInfo.InvariantCulture)+"\n");
        File.AppendAllText(folder+"/"+peer+".txt","ANIM walked="+walked+" posed="+posed+" renders="+actor.RenderSamples+" net="+actor.BaseState+" current="+animated.GetCurrentAnimatorStateInfo(0).fullPathHash+" walkHash="+Animator.StringToHash("Base Layer.Walk")+" enabled="+animated.enabled+" speed="+animated.speed+" cull="+animated.cullingMode+"\n");
        Check(walked&&posed,"Walking clip actually plays and moves skinned foot bones");
        if(actor.IsMonster)Check(measuredWalk>1.1f&&measuredWalk<1.35f,"Host monster physics uses 3.6 m/s walk base at 35 percent input");
        if(!host)File.AppendAllText(folder+"/"+peer+".txt",FormattableString.Invariant($"POSE confirmed_gap_m={Vector3.Distance(actor.transform.position,actor.GetComponent<OnlinePhysicsTransform>().LatestConfirmedPosition):F3} buffered={OnlineResponseSettings.BufferedOwnedPose}\n"));
        File.AppendAllText(folder+"/"+peer+".txt","RTT "+session.Runner.GetPlayerRtt(actor.Object.InputAuthority)+"\n");
        yield return Barrier("movement");
        if(Arg("--movementOnly")=="1")
        {
            metrics.Phase="latency";
            // Repeated short changes exercise input transport without running out of room.
            for(int i=0;i<20;i++)
            {sampler.ProbeInput=Input(new Vector2(i%2==0?-.15f:.15f,0));yield return new WaitForSecondsRealtime(.4f);sampler.ProbeInput=Input(Vector2.zero);yield return new WaitForSecondsRealtime(.4f);}
            Check(actor.InputSamples>100,"Continuous inputs still arrive under adverse conditions");
            yield return Barrier("latency-done");
            File.AppendAllText(folder+"/"+peer+".txt","TOTAL "+checks+" PASS\n");
            if(host){yield return new WaitForSecondsRealtime(1);var close=session.Leave();yield return Wait(()=>close.IsCompleted,"Close latency session");}
            else yield return Wait(()=>session.Runner==null,"Latency client closes");
            Application.Quit();yield break;
        }
        metrics.Phase="combat";
        if(host)
        {
            var world=OnlineWorld.Instance;var s=world.Survivor;var m=world.Monster;
            // Use the authored survivor spawn's real floor, not an invented room.
            Vector3 origin=s.GetComponent<Rigidbody>().position;
            var garden=FindObjectsByType<MonsterDestination>().First(d=>d.zone==MonsterDestination.Zone.Garden);
            Check(garden.TryGetPosition(s.GetComponent<CapsuleCollider>(),out origin),"Combat fixture uses validated authored garden floor");
            var capsule=s.GetComponent<CapsuleCollider>();
            float floor=origin.y+capsule.center.y-capsule.height*.5f;
            File.WriteAllText(folder+"/fixture.json",JsonUtility.ToJson(new Fixture{position=origin}));
            Move(s,origin);Move(m,origin+Vector3.forward*1.25f);
            m.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(Vector3.back);
            File.WriteAllText(folder+"/fixture","ok");
        }
        yield return Wait(()=>File.Exists(folder+"/fixture"),"Authoritative fixture placement");yield return new WaitForSecondsRealtime(.6f);
        var sprint=Input(new Vector2(-.3f,0),OnlineButton.Sprint);sampler.ProbeInput=sprint;
        yield return Wait(()=>actor.Flag(0)&&actor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName(actor.IsMonster?"Run":"Running"),"Actual running clip and physical running state",4);
        if(actor.IsMonster)
        {
            File.AppendAllText(folder+"/"+peer+".txt","RUN_DIAGNOSTIC velocity="+actor.Velocity+" requested="+actor.RequestedMove+" base="+actor.GetComponent<MonsterMotor>().RunSpeed+"\n");
            // Post-physics velocity includes floor friction; it is not exactly the motor command.
            Check(Mathf.Abs(actor.GetComponent<MonsterMotor>().RunSpeed-5.4f)<.001f&&Vector3.ProjectOnPlane(actor.Velocity,Vector3.up).magnitude>1.3f&&Vector3.ProjectOnPlane(actor.Velocity,Vector3.up).magnitude<1.75f,"Reduced 5.4 m/s run base and actual Host-resolved movement with floor contact");
        }
        sampler.ProbeInput=Input(Vector2.zero);yield return Barrier("run");
        if(!actor.IsMonster)sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Crouch);
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Flag(1)&&OnlineWorld.Instance.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Crouch Idle"),"Crouch idle capsule and actual clip replicated",4);
        if(!actor.IsMonster)sampler.ProbeInput=Input(new Vector2(-.3f,0),OnlineButton.Crouch);
        yield return Wait(()=>OnlineWorld.Instance.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Crouch Walk"),"Actual crouch walk clip replicated",4);
        if(!actor.IsMonster)sampler.ProbeInput=Input(Vector2.zero);
        yield return Wait(()=>!OnlineWorld.Instance.Survivor.Flag(1),"Standing posture restored",4);
        yield return Barrier("posture");
        if(host){var origin=JsonUtility.FromJson<Fixture>(File.ReadAllText(folder+"/fixture.json")).position;Move(OnlineWorld.Instance.Survivor,origin);}
        // First verify an out-of-range animated swing misses, then approach for a valid hit.
        if(host)Move(OnlineWorld.Instance.Monster,OnlineWorld.Instance.Survivor.transform.position+Vector3.forward*4);
        yield return Barrier("far");yield return new WaitForSecondsRealtime(.3f);
        int bloodBefore=CombatBloodEffect.SpawnedCount;
        double attackStarted=Time.realtimeSinceStartupAsDouble;
        if(actor.IsMonster)sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);
        yield return Wait(()=>{var a=OnlineWorld.Instance.Monster.GetComponentInChildren<Animator>();return a.GetCurrentAnimatorStateInfo(0).IsName("Attack")||a.IsInTransition(0)&&a.GetNextAnimatorStateInfo(0).IsName("Attack");},"Attack visual begins during confirmed Host transition",4);
        File.AppendAllText(folder+"/"+peer+".txt",FormattableString.Invariant($"RESPONSE attack_animation_ms={(Time.realtimeSinceStartupAsDouble-attackStarted)*1000:F1}\n"));
        if(actor.IsMonster)sampler.ProbeInput=Input(Vector2.zero);
        yield return new WaitForSecondsRealtime(2.8f);Check(OnlineWorld.Instance.Survivor.Hits==0,"Out-of-range swing causes no damage");
        Check(CombatBloodEffect.SpawnedCount==bloodBefore,"Miss produces no confirmed blood effect");
        yield return Barrier("miss");
        if(host)
        {
            var w=OnlineWorld.Instance;Move(w.Monster,w.Survivor.transform.position+Vector3.forward*1.1f);w.Monster.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(Vector3.back);
        }
        yield return Barrier("near");yield return new WaitForSecondsRealtime(.4f);
        GameObject obstruction=null;
        if(host)
        {
            yield return Wait(AttackReady,"Host ready for obstacle test");
            var w=OnlineWorld.Instance;
            obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube);obstruction.name="Runtime Host-only contact obstruction fixture";
            obstruction.transform.position=(w.Survivor.GetComponent<Rigidbody>().worldCenterOfMass+w.Monster.GetComponent<Rigidbody>().worldCenterOfMass)*.5f;
            obstruction.transform.localScale=new Vector3(.8f,2,.08f);Physics.SyncTransforms();
            File.WriteAllText(folder+"/wall-ready","ok");
        }
        yield return Wait(()=>File.Exists(folder+"/wall-ready"),"Authoritative obstacle fixture ready");
        yield return Barrier("wall");
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Monster.Flag(4),"Blocked swing animation is replicated");
        yield return new WaitForSecondsRealtime(2.8f);
        Check(OnlineWorld.Instance.Survivor.Hits==0&&CombatBloodEffect.SpawnedCount==bloodBefore,"Host obstacle rejects damage and blood on both peers");
        if(host)
        {
            obstruction.GetComponent<Collider>().enabled=false;Destroy(obstruction);Physics.SyncTransforms();
            yield return Wait(AttackReady,"Blocked swing recovery finishes");File.WriteAllText(folder+"/wall-removed","ok");
        }
        yield return Wait(()=>File.Exists(folder+"/wall-removed"),"Only runtime obstacle removed");
        yield return Barrier("clear-contact");
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Hits==1,"Confirmed machete hit replicated");
        if(actor.IsMonster)
        {
            for(int repeat=0;repeat<2;repeat++){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.06f);sampler.ProbeInput=Input(Vector2.zero);yield return new WaitForSecondsRealtime(.06f);}
        }
        yield return new WaitForSecondsRealtime(2.8f);Check(OnlineWorld.Instance.Survivor.Hits==1,"One swing cannot duplicate damage");
        Check(CombatBloodEffect.SpawnedCount==bloodBefore+1,"One accepted hit produces exactly one blood effect per peer");
        Check(OnlineWorld.Instance.Survivor.Flag(2),"Wound visual state replicated");
        yield return Wait(()=>OnlineWorld.Instance.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Injured Idle"),"Actual injured idle clip after hit",4);
        yield return Barrier("hit");
        // Continue ability-specific validation before the final capture.
        if(profile==0)
        {
            if(host)
            {
                yield return Wait(AttackReady,"Previous swing and recovery fully finished");
                File.WriteAllText(folder+"/parry-ready","ok");
            }
            yield return Wait(()=>File.Exists(folder+"/parry-ready"),"Host allows a fresh parry fixture swing");
            yield return Barrier("parry-start");
            if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.08f);sampler.ProbeInput=Input(Vector2.zero);}
            if(host)
            {
                yield return Wait(()=>{var state=OnlineWorld.Instance.Monster.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);return OnlineWorld.Instance.Monster.GetComponent<MonsterAttack>().Presenting&&state.IsName("Attack")&&state.normalizedTime>=.35f-.16f/Mathf.Max(.01f,state.length)&&state.normalizedTime<.35f;},"Actual parry windup 160ms before contact");
                File.WriteAllText(folder+"/parry-window","ok");
            }
            yield return Wait(()=>File.Exists(folder+"/parry-window"),"Observed windup signal");
            if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Ability);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
            yield return Wait(()=>OnlineWorld.Instance.Survivor.Cooldown>0,"Parry input accepted by Host",3);
            yield return Wait(()=>OnlineWorld.Instance.Monster.StunRemaining>0,"Parry blocks a real network swing and stuns monster",5);
            Check(OnlineWorld.Instance.Survivor.Hits==1,"Successful parry adds no wound");
            Check(OnlineWorld.Instance.Survivor.Cooldown>20,"Parry cooldown comes from Host");
            if(!actor.IsMonster)
            {
                before=actor.transform.position;sampler.ProbeInput=Input(Vector2.right);
                yield return new WaitForSecondsRealtime(.2f);sampler.ProbeInput=Input(Vector2.zero);
                Check(Vector3.Distance(before,actor.transform.position)<.08f,"Parry presentation blocks physical movement");
            }
            yield return new WaitForSecondsRealtime(6.5f);
            Check(!OnlineWorld.Instance.Survivor.Flag(4),"Parry returns to locomotion");
        }
        else if(profile==1)
        {
            GameObject dodgeWall=null;
            if(host)
            {
                dodgeWall=GameObject.CreatePrimitive(PrimitiveType.Cube);dodgeWall.name="Runtime Host-only dodge obstacle";
                dodgeWall.transform.position=OnlineWorld.Instance.Survivor.GetComponent<Rigidbody>().worldCenterOfMass+Vector3.right*1.3f;
                dodgeWall.transform.localScale=new Vector3(.12f,2.2f,2);Physics.SyncTransforms();
            }
            yield return Barrier("dodge-wall");
            if(!actor.IsMonster)
            {
                before=actor.transform.position;var dodge=Input(new Vector2(.6f,0),OnlineButton.Ability);dodge.Buttons.Set(OnlineButton.Sprint,true);sampler.ProbeInput=dodge;
                yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);
                yield return Wait(()=>actor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Dodge"),"Sprint does not cancel actual Dodge clip",3);
                yield return new WaitForSecondsRealtime(.55f);
                Vector3 delta=Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up);
                Check(delta.x>.3f&&delta.x<.9f&&Mathf.Abs(delta.z)<.1f,"Dodge follows input and stops before authoritative wall");
            }
            yield return new WaitForSecondsRealtime(.8f);Check(OnlineWorld.Instance.Survivor.Cooldown>20,"Dodge cooldown replicated");
            yield return Wait(()=>!OnlineWorld.Instance.Survivor.Flag(4),"Dodge returns to locomotion",5);
            yield return Barrier("dodge-complete");if(host){dodgeWall.GetComponent<Collider>().enabled=false;Destroy(dodgeWall);Physics.SyncTransforms();}
        }
        else
        {
            if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Ability);yield return new WaitForSecondsRealtime(.2f);sampler.ProbeInput=Input(Vector2.zero);}
            yield return new WaitForSecondsRealtime(.6f);Check(OnlineWorld.Instance.Survivor.Flag(3),"Pistol aiming replicated");
            var world=OnlineRound.Instance.World;
            var aimedPickup=world.Pickups.Single(p=>p.item==MansionPuzzleState.Item.Key1);Vector3 originalPickup=aimedPickup.transform.position;
            if(host)aimedPickup.transform.position=OnlineWorld.Instance.Survivor.transform.position+Vector3.right*.7f;
            yield return Barrier("aimed-pickup-fixture");yield return new WaitForSecondsRealtime(.4f);
            Check(world.Reach(aimedPickup),"Pickup fixture is actually in reach while aiming");
            if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Pickup);yield return new WaitForSecondsRealtime(.15f);sampler.ProbeInput=Input(Vector2.zero);}
            yield return new WaitForSecondsRealtime(.4f);Check(world.State.Count==0&&aimedPickup.gameObject.activeSelf,"Aiming preserves local interaction priority: E cannot collect");
            if(host)aimedPickup.transform.position=originalPickup;
            yield return Barrier("aimed-pickup-restored");
            if(!actor.IsMonster)
            {
                var f=Input(Vector2.zero,OnlineButton.Hold);f.AimOrigin=actor.GetComponent<Rigidbody>().worldCenterOfMass;f.AimDirection=(OnlineWorld.Instance.Monster.GetComponent<Rigidbody>().worldCenterOfMass-f.AimOrigin).normalized;
                sampler.ProbeInput=f;yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);
            }
            yield return Wait(()=>OnlineWorld.Instance.Monster.StunRemaining>0,"Police shot stuns real monster");
            Check(OnlineWorld.Instance.Survivor.Cooldown>85,"Police 90-second cooldown preserved");
            yield return new WaitForSecondsRealtime(6.5f);Check(OnlineWorld.Instance.Monster.StunRemaining<=0,"Monster recovers from stun");
            if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Ability);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
            yield return Wait(()=>!OnlineWorld.Instance.Survivor.Flag(3),"Police Q stores pistol without changing cooldown",3);
        }
        yield return Barrier("ability");
        if(!actor.IsMonster)sampler.ProbeInput=Input(new Vector2(-.3f,0));
        yield return Wait(()=>OnlineWorld.Instance.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Injured Walk"),"Actual injured walk after ability",4);
        if(!actor.IsMonster)sampler.ProbeInput=Input(new Vector2(-.3f,0),OnlineButton.Sprint);
        yield return Wait(()=>OnlineWorld.Instance.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0).IsName("Injured Run"),"Actual injured run after ability",4);
        if(!actor.IsMonster)sampler.ProbeInput=Input(Vector2.zero);
        yield return Barrier("injured-locomotion");
        before=OnlineWorld.Instance.Monster.transform.position;
        if(actor.IsMonster){var portal=Input(Vector2.zero,OnlineButton.Portal);portal.Zone=1;sampler.ProbeInput=portal;yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Monster.Cooldown>20,"Authored portal destination and cooldown replicated");
        yield return Wait(()=>Vector3.Distance(before,OnlineWorld.Instance.Monster.transform.position)>2,"Portal actually relocates monster",5);
        yield return Barrier("portal");
        if(host)
        {
            var w=OnlineWorld.Instance;var sc=w.Survivor.GetComponent<CapsuleCollider>();
            Vector3 floor=w.Survivor.GetComponent<Rigidbody>().position+sc.center-Vector3.up*sc.height*.5f;
            bool found=false;var mc=w.Monster.GetComponent<CapsuleCollider>();
            var method=typeof(MonsterAbilities).GetMethod("TryTrapPosition",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            for(int x=-4;x<=4&&!found;x+=2)for(int z=-4;z<=4&&!found;z+=2)
            {
                if(!MonsterDestination.TryPosition(floor+new Vector3(x,0,z),mc,out var pos))continue;
                Move(w.Monster,pos);
                foreach(var direction in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
                {
                    w.Monster.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(direction);Physics.SyncTransforms();
                    object[] args={null,null};if((bool)method.Invoke(w.Monster.GetComponent<MonsterAbilities>(),args)){found=true;break;}
                }
            }
            Check(found,"Fixture finds actual safe trap support without moving furniture");
        }
        yield return Barrier("trap-position");yield return new WaitForSecondsRealtime(.4f);
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Trap);yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>FindObjectsByType<OnlineTrap>().Length==1,"One network trap spawned");
        yield return Wait(()=>OnlineWorld.Instance.Monster.ActiveTraps==1,"Trap count replicated");
        Check(OnlineWorld.Instance.Monster.TrapCooldown>15,"Trap cooldown preserved");
        if(host)
        {
            var trap=FindAnyObjectByType<BearTrap>();var s=OnlineWorld.Instance.Survivor;var c=s.GetComponent<CapsuleCollider>();
            Vector3 p=trap.PressurePosition;p.y=p.y-.07f+c.height*.5f-c.center.y;Move(s,p);
        }
        yield return Wait(()=>OnlineWorld.Instance.Survivor.TrapObject!=null,"Trap contact restrains survivor on both peers");
        yield return new WaitForSecondsRealtime(.35f);yield return Barrier("trap-settled");
        before=OnlineWorld.Instance.Survivor.transform.position;
        if(host)OnlineWorld.Instance.Survivor.GetComponent<Rigidbody>().AddForce(Vector3.right*40,ForceMode.Impulse);
        yield return new WaitForSecondsRealtime(.4f);
        Check(Vector3.Distance(before,OnlineWorld.Instance.Survivor.transform.position)<.1f,"Trapped actor cannot be pushed");
        if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Hold);yield return new WaitForSecondsRealtime(5.5f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Survivor.TrapObject==null && FindObjectsByType<OnlineTrap>().Length==0,"Continuous hold frees survivor and despawns trap");
        yield return Barrier("trap-released");
        if(profile<2)yield return FullDefenseWindow();
        // End this block at the capture boundary, never start the next day's puzzle/reset flow.
        if(host){var w=OnlineWorld.Instance;Move(w.Monster,w.Survivor.transform.position+Vector3.forward*1.1f);w.Monster.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(Vector3.back);}
        yield return Barrier("capture-position");yield return new WaitForSecondsRealtime(.4f);
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Captures==1,"Second accepted hit produces one capture");
        Check(!OnlineWorld.Instance.Survivor.Flag(6),"Capture blocks further actions");
        yield return Wait(()=>OnlineWorld.Instance.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1).IsName("Death"),"Actual Death clip is entered on both peers",4);
        yield return Barrier("done");File.AppendAllText(folder+"/"+peer+".txt","TOTAL "+checks+" PASS\n");
        if(host){yield return new WaitForSecondsRealtime(2);sampler.MenuOpen=true;var leave=session.Leave();yield return Wait(()=>leave.IsCompleted,"Close gameplay session");Check(!sampler.MenuOpen&&sampler.Actor==null&&!sampler.ProbeInput.HasValue,"Leaving clears modal and input state for next room");}
        else yield return Wait(()=>session.Runner==null,"Client closes after Host leaves");
        Application.Quit();
    }
    [Serializable] private sealed class Fixture {public Vector3 position;}
    private IEnumerator FullDefenseWindow()
    {
        var w=OnlineWorld.Instance;
        if(host)
        {
            yield return Wait(AttackReady,"Attack ready for full-clip defense check");
            var a=w.Survivor.GetComponent<SurvivorAbilities>();a.Configure(a.State.Ability,a.AnimationSet);
        }
        yield return Barrier("full-defense-ready");
        if(!sampler.Actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Ability);yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);}
        if(host)
        {
            var a=w.Survivor.GetComponent<SurvivorAbilities>();
            yield return Wait(()=>a.Presenting,"Host starts full-clip defense from real Fusion input");
            float duration=a.AnimationSet.special.length;
            Check(a.TryDefend(false)==(profile==1),"Only Dodge protects against non-blockable attack; Parry remains selective");
            yield return new WaitForSecondsRealtime(duration*.78f);
            Check(a.Presenting&&a.State.Defending(Time.timeAsDouble),"Defense still active near clip end, beyond former short window");
            var pose=w.Survivor.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(1);
            Check(pose.IsName(profile==0?"Parry":"Dodge")&&pose.normalizedTime>.5f&&pose.normalizedTime<1,"Actual defense clip is playing its latter half at contact");
            if(profile==1)Check(!a.State.Active(Time.timeAsDouble),"Late Dodge defense does not extend physical impulse");
            Move(w.Monster,w.Survivor.transform.position+Vector3.forward*1.1f);
            var target=w.Survivor.GetComponent<Rigidbody>();Vector3 origin=w.Monster.transform.position;
            bool clear=!Physics.Linecast(origin,target.worldCenterOfMass,out var obstruction,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)||obstruction.rigidbody==target;
            Check(clear&&Vector3.Distance(origin,target.worldCenterOfMass)<1.7f&&w.Survivor.GetComponent<LocalCombat>().State.CanAttack(Time.timeAsDouble),"Late contact fixture is reachable, unobstructed and outside attack cooldown");
            int hits=w.Survivor.GetComponent<LocalCombat>().State.HitsToday,blood=CombatBloodEffect.SpawnedCount;
            w.Survivor.GetComponent<LocalCombat>().TryAttack();
            Check(w.Survivor.GetComponent<LocalCombat>().State.HitsToday==hits&&CombatBloodEffect.SpawnedCount==blood,"Real late Host melee contact is defended without wound or blood");
            if(profile==0)Check(w.Monster.GetComponent<LocalMonsterStatus>().IsStunned,"Late parry still stuns once");
            yield return Wait(()=>!a.Presenting,"Full defense presentation ends",4);
            Check(!a.TryDefend(true),"No protection after presentation or during remaining cooldown");
            Check(a.State.Remaining(Time.timeAsDouble)>18,"Full defense preserves original cooldown");
            yield return Wait(()=>!w.Monster.GetComponent<LocalMonsterStatus>().IsStunned,"Monster recovers after late defense",8);
            // The deliberate defended contact still spends the existing attack cooldown.
            // Do not send the next fixture swing while the real combat rejects it.
            yield return Wait(()=>w.Survivor.GetComponent<LocalCombat>().State.CanAttack(Time.timeAsDouble)&&AttackReady(),"Original attack cooldown finished after defended contact",4);
            File.WriteAllText(folder+"/full-defense-done","ok");
        }
        yield return Wait(()=>File.Exists(folder+"/full-defense-done"),"Host verifies full defense interval");
        Check(w.Survivor.Hits==1,"Late defended contact replicates without extra damage");
        yield return Barrier("full-defense-complete");
    }
    private bool AttackReady()
    {
        var attack=OnlineWorld.Instance.Monster.GetComponent<MonsterAttack>();
        double ready=(double)typeof(MonsterAttack).GetField("readyAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(attack);
        var state=attack.GetComponentInChildren<Animator>().GetCurrentAnimatorStateInfo(0);
        return Time.timeAsDouble>ready && !attack.Presenting && !attack.MovementBlocked && (!state.IsName("Attack")||state.normalizedTime>=1);
    }
    private static void Move(OnlineActor actor,Vector3 position)
    {var body=actor.GetComponent<Rigidbody>();body.linearVelocity=Vector3.zero;body.position=position;Physics.SyncTransforms();actor.GetComponent<OnlinePhysicsTransform>().Teleport(position);}
    private OnlineInput Input(Vector2 move,OnlineButton? pressed=null)
    {var f=new OnlineInput{Move=move,Forward=Vector3.forward,AimOrigin=sampler.Actor.GetComponent<Rigidbody>().worldCenterOfMass,AimDirection=Vector3.forward,Zone=-1};if(pressed.HasValue)f.Buttons.Set(pressed.Value,true);return f;}
}
#endif
