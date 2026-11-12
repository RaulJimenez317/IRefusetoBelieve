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
    private static string Arg(string name,string fallback="")=>Environment.GetCommandLineArgs().FirstOrDefault(s=>s.StartsWith(name+"="))?.Substring(name.Length+1)??fallback;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        string role=Arg("--combatProbe");if(role=="")return;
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
        var start=session.Connect(host,host?"":File.ReadAllText(folder+"/code"),host?"Ana":"Bruno","sa");
        yield return Wait(()=>start.IsCompleted,"Connected to Photon");Check(session.Runner!=null&&session.Runner.IsRunning,"Transport is real");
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
        Check(FindObjectsByType<OnlineActor>().Length==2,"Exactly two actors");
        Check(FindObjectsByType<LocalPlayerMovement>().Length==1&&FindObjectsByType<MonsterMotor>().Length==1,"Original template actors inactive");
        Check(sampler.Actor.IsMonster!=survivor,"Role independent from Host identity");
        Check(OnlineWorld.Instance.Follow.enabled,"One local following camera");
        Check(FindObjectsByType<LocalSeriesSession>().All(s=>!s.enabled),"Local round authority dormant online");
        Check(FindObjectsByType<MansionPuzzleWorld>().All(p=>!p.enabled),"Puzzles not initialized outside scope");
        Check(!sampler.Actor.GetComponentInChildren<Animator>().applyRootMotion,"No root motion");
        yield return Barrier("spawn");
        var actor=sampler.Actor;Vector3 before=actor.transform.position;
        sampler.ProbeInput=Input(new Vector2(.35f,0));yield return new WaitForSecondsRealtime(1.2f);sampler.ProbeInput=Input(Vector2.zero);
        yield return new WaitForSecondsRealtime(.4f);
        File.AppendAllText(folder+"/"+peer+".txt","MOTION before="+before+" after="+actor.transform.position+" inputs="+session.InputsSubmitted+" accepted="+actor.InputSamples+" requested="+actor.RequestedMove+" velocity="+actor.Velocity+" body="+actor.GetComponent<Rigidbody>().isKinematic+" constraints="+actor.GetComponent<Rigidbody>().constraints+" flags="+actor.Flags+" physics="+Physics.simulationMode+"\n");
        Check(Vector3.ProjectOnPlane(actor.transform.position-before,Vector3.up).magnitude>.25f,"Own input moves actor via Host physics");
        Check(actor.Velocity.magnitude<1,"Released input stops actor");
        File.AppendAllText(folder+"/"+peer+".txt","RTT "+session.Runner.GetPlayerRtt(actor.Object.InputAuthority)+"\n");
        yield return Barrier("movement");
        if(host)
        {
            var world=OnlineWorld.Instance;var s=world.Survivor;var m=world.Monster;
            // Use the authored survivor spawn's real floor, not an invented room.
            Vector3 origin=s.GetComponent<Rigidbody>().position;
            var capsule=s.GetComponent<CapsuleCollider>();
            float floor=origin.y+capsule.center.y-capsule.height*.5f;
            File.WriteAllText(folder+"/fixture.json",JsonUtility.ToJson(new Fixture{position=origin}));
            Move(s,origin);Move(m,origin+Vector3.forward*1.25f);
            m.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(Vector3.back);
            File.WriteAllText(folder+"/fixture","ok");
        }
        yield return Wait(()=>File.Exists(folder+"/fixture"),"Authoritative fixture placement");yield return new WaitForSecondsRealtime(.6f);
        // First verify an out-of-range animated swing misses, then approach for a valid hit.
        if(host)Move(OnlineWorld.Instance.Monster,OnlineWorld.Instance.Survivor.transform.position+Vector3.forward*4);
        yield return Barrier("far");yield return new WaitForSecondsRealtime(.3f);
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return new WaitForSecondsRealtime(2.8f);Check(OnlineWorld.Instance.Survivor.Hits==0,"Out-of-range swing causes no damage");
        yield return Barrier("miss");
        if(host)
        {
            var w=OnlineWorld.Instance;Move(w.Monster,w.Survivor.transform.position+Vector3.forward*1.1f);w.Monster.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(Vector3.back);
        }
        yield return Barrier("near");yield return new WaitForSecondsRealtime(.4f);
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Hits==1,"Confirmed machete hit replicated");
        yield return new WaitForSecondsRealtime(2.8f);Check(OnlineWorld.Instance.Survivor.Hits==1,"One swing cannot duplicate damage");
        Check(OnlineWorld.Instance.Survivor.Flag(2),"Wound visual state replicated");
        yield return Barrier("hit");
        // Continue ability-specific validation before the final capture.
        if(profile==0)
        {
            if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Ability);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
            yield return new WaitForSecondsRealtime(.1f);
            Check(OnlineWorld.Instance.Survivor.Cooldown>20,"Parry cooldown comes from Host");
            yield return new WaitForSecondsRealtime(1.8f);
            Check(!OnlineWorld.Instance.Survivor.Flag(4),"Parry returns to locomotion");
        }
        else if(profile==1)
        {
            if(!actor.IsMonster){before=actor.transform.position;sampler.ProbeInput=Input(new Vector2(.6f,0),OnlineButton.Ability);yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);yield return new WaitForSecondsRealtime(.55f);Check(Vector3.Distance(before,actor.transform.position)>.5f,"Dodge uses physical directional displacement");}
            yield return new WaitForSecondsRealtime(.8f);Check(OnlineWorld.Instance.Survivor.Cooldown>20,"Dodge cooldown replicated");
        }
        else
        {
            if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Ability);yield return new WaitForSecondsRealtime(.2f);sampler.ProbeInput=Input(Vector2.zero);}
            yield return new WaitForSecondsRealtime(.6f);Check(OnlineWorld.Instance.Survivor.Flag(3),"Pistol aiming replicated");
            if(!actor.IsMonster)
            {
                var f=Input(Vector2.zero,OnlineButton.Hold);f.AimOrigin=actor.GetComponent<Rigidbody>().worldCenterOfMass;f.AimDirection=(OnlineWorld.Instance.Monster.GetComponent<Rigidbody>().worldCenterOfMass-f.AimOrigin).normalized;
                sampler.ProbeInput=f;yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);
            }
            yield return Wait(()=>OnlineWorld.Instance.Monster.StunRemaining>0,"Police shot stuns real monster");
            Check(OnlineWorld.Instance.Survivor.Cooldown>85,"Police 90-second cooldown preserved");
            yield return new WaitForSecondsRealtime(6.5f);Check(OnlineWorld.Instance.Monster.StunRemaining<=0,"Monster recovers from stun");
        }
        yield return Barrier("ability");
        before=OnlineWorld.Instance.Monster.transform.position;
        if(actor.IsMonster){var portal=Input(Vector2.zero,OnlineButton.Portal);portal.Zone=1;sampler.ProbeInput=portal;yield return new WaitForSecondsRealtime(.12f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Monster.Cooldown>20,"Authored portal destination and cooldown replicated");
        Check(Vector3.Distance(before,OnlineWorld.Instance.Monster.transform.position)>2,"Portal actually relocates monster");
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
        before=OnlineWorld.Instance.Survivor.transform.position;
        if(host)OnlineWorld.Instance.Survivor.GetComponent<Rigidbody>().AddForce(Vector3.right*40,ForceMode.Impulse);
        yield return new WaitForSecondsRealtime(.4f);
        Check(Vector3.Distance(before,OnlineWorld.Instance.Survivor.transform.position)<.1f,"Trapped actor cannot be pushed");
        if(!actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Hold);yield return new WaitForSecondsRealtime(5.5f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Survivor.TrapObject==null && FindObjectsByType<OnlineTrap>().Length==0,"Continuous hold frees survivor and despawns trap");
        yield return Barrier("trap-released");
        // End this block at the capture boundary, never start the next day's puzzle/reset flow.
        if(host){var w=OnlineWorld.Instance;Move(w.Monster,w.Survivor.transform.position+Vector3.forward*1.1f);w.Monster.GetComponent<MonsterMotor>().VisualRoot.rotation=Quaternion.LookRotation(Vector3.back);}
        yield return Barrier("capture-position");yield return new WaitForSecondsRealtime(.4f);
        if(actor.IsMonster){sampler.ProbeInput=Input(Vector2.zero,OnlineButton.Attack);yield return new WaitForSecondsRealtime(.1f);sampler.ProbeInput=Input(Vector2.zero);}
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Captures==1,"Second accepted hit produces one capture");
        Check(!OnlineWorld.Instance.Survivor.Flag(6),"Capture blocks further actions");
        yield return Barrier("done");File.AppendAllText(folder+"/"+peer+".txt","TOTAL "+checks+" PASS\n");
        if(host){yield return new WaitForSecondsRealtime(2);var leave=session.Leave();yield return Wait(()=>leave.IsCompleted,"Close gameplay session");}
        else yield return Wait(()=>session.Runner==null,"Client closes after Host leaves");
        Application.Quit();
    }
    [Serializable] private sealed class Fixture {public Vector3 position;}
    private static void Move(OnlineActor actor,Vector3 position)
    {var body=actor.GetComponent<Rigidbody>();body.linearVelocity=Vector3.zero;body.position=position;Physics.SyncTransforms();actor.GetComponent<NetworkTransform>().Teleport(position);}
    private OnlineInput Input(Vector2 move,OnlineButton? pressed=null)
    {var f=new OnlineInput{Move=move,Forward=Vector3.forward,AimOrigin=sampler.Actor.GetComponent<Rigidbody>().worldCenterOfMass,AimDirection=Vector3.forward,Zone=-1};if(pressed.HasValue)f.Buttons.Set(pressed.Value,true);return f;}
}
#endif
