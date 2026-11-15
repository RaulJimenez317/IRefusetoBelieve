#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using System.Linq;
using Fusion;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Opt-in two-executable integration test. Files coordinate fixtures only;
/// every puzzle command still travels through the authenticated Fusion RPC.</summary>
public sealed class OnlineFullGameProbe : MonoBehaviour
{
    private string folder,peer;private bool host;private int checks,step;private int firstMap=-1;private double boot;
    private OnlineSessionController session;private OnlinePlayerInput sampler;
    private MansionPuzzleWorld World=>OnlineRound.Instance.World;
    private static string Arg(string key,string fallback="")=>OnlineDiagnostics.Argument(key,fallback);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()
    {
        if(Arg("--fullGameProbe")=="")return;
        Application.targetFrameRate=60;QualitySettings.vSyncCount=0;
        var root=new GameObject("Explicit full online game probe");DontDestroyOnLoad(root);
        var p=root.AddComponent<OnlineFullGameProbe>();p.host=Arg("--fullGameProbe")=="host";p.peer=p.host?"host":"client";p.folder=Arg("--probeFolder");p.boot=Time.realtimeSinceStartupAsDouble;
        Directory.CreateDirectory(p.folder);File.WriteAllText(p.folder+"/"+p.peer+".txt","");
        Application.logMessageReceived+=p.Log;p.StartCoroutine(p.Run());
    }
    private void Log(string message,string stack,UnityEngine.LogType type){if(type==UnityEngine.LogType.Exception){File.AppendAllText(folder+"/"+peer+".txt","FAIL Exception "+message+"\n"+stack);Application.Quit(2);}}
    private void Update(){if(Time.realtimeSinceStartupAsDouble-boot>900){File.AppendAllText(folder+"/"+peer+".txt","FAIL watchdog\n");Application.Quit(2);}}
    private void Check(bool ok,string name){File.AppendAllText(folder+"/"+peer+".txt",(ok?"PASS ":"FAIL ")+name+"\n");checks++;if(!ok){Application.Quit(2);throw new InvalidOperationException(name);}}
    private IEnumerator Wait(Func<bool> test,string name,float seconds=80)
    {double until=Time.realtimeSinceStartupAsDouble+seconds;while(!test()&&Time.realtimeSinceStartupAsDouble<until)yield return null;Check(test(),name);}
    private IEnumerator Barrier(string name)
    {int id=step++;File.WriteAllText(folder+"/"+peer+"-"+id,"ok");yield return Wait(()=>File.Exists(folder+"/"+(host?"client":"host")+"-"+id),"Both: "+name);}
    private Button Button(string text)=>FindObjectsByType<Button>().First(b=>b.name==text||b.GetComponentInChildren<TMP_Text>()?.text==text);
    private bool OwnSurvivor=>session.Snapshot.seat==session.Snapshot.survivor;
    private MansionPuzzleTarget Item(MansionPuzzleState.Item item)=>World.Pickups.Single(p=>p.item==item);
    private MansionPuzzleTarget Target(MansionPuzzleTarget.Kind kind,int index=0)=>World.mechanisms.Single(p=>p.kind==kind&&p.index==index);
    private static void Move(OnlineActor actor,Vector3 position,Quaternion rotation)
    {var body=actor.GetComponent<Rigidbody>();body.linearVelocity=Vector3.zero;body.position=position;body.rotation=rotation;Physics.SyncTransforms();actor.GetComponent<OnlinePhysicsTransform>().Teleport(position,rotation);}
    private IEnumerator Approach(MansionPuzzleTarget target)
    {
        if(host)
        {
            var support=World.points.FirstOrDefault(p=>p.Occupant==target);
            var approach=support!=null?support.approach:target.approach!=null?target.approach:target.transform.parent.GetComponent<MansionPuzzleTarget>()?.approach;
            Vector3 floor=approach!=null?approach.position:target.transform.position;
            if(approach==null)
            {
                var hits=Physics.RaycastAll(floor+Vector3.up*.4f,Vector3.down,2,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!MansionWalkability.Actor(h.collider)).OrderByDescending(h=>h.point.y).ToArray();
                Check(hits.Length>0,"Dropped item has real floor");floor=hits[0].point;
            }
            var actor=OnlineWorld.Instance.Survivor;var capsule=actor.GetComponent<CapsuleCollider>();
            Move(actor,floor+Vector3.up*(capsule.height*.5f-capsule.center.y+.06f),Quaternion.identity);
        }
        yield return Barrier("approach "+target.label);yield return new WaitForSecondsRealtime(.35f);
        Check(World.Reach(target),"Physical range and visibility "+target.label);
    }
    private IEnumerator Use(MansionPuzzleTarget target,Func<bool> completed)
    {
        yield return Approach(target);
        if(OwnSurvivor)OnlineRound.Instance.Request("use",World.TargetId(target));
        yield return Wait(completed,"Replicated use "+target.label,5);
        yield return null;yield return null;
        if(!OwnSurvivor&&OnlineRound.Instance.Series.Current==SeriesState.Phase.Playing)Check(!MansionRoundUI.Instance.InteractionModalVisible,"Survivor interaction never covers monster HUD");
        if(target.kind==MansionPuzzleTarget.Kind.Safe)yield return new WaitForSecondsRealtime(.85f);
        yield return Barrier("used "+target.label);
    }
    private IEnumerator Prepare(int round,int profile)
    {
        yield return Wait(()=>session.Snapshot?.stage==OnlinePreparationState.Stage.Ceremony&&session.Snapshot.round==round,"Preparation round "+round,120);
        yield return Wait(()=>FindAnyObjectByType<RoleAssignmentView>()!=null&&!FindAnyObjectByType<RoleAssignmentView>().IsAnimating&&FindObjectsByType<Button>().Any(b=>b.GetComponentInChildren<TMP_Text>()?.text=="CONTINUAR"),"Ceremony view ready");
        yield return new WaitForSecondsRealtime(.15f);Button("CONTINUAR").onClick.Invoke();
        yield return Wait(()=>session.Snapshot.stage==OnlinePreparationState.Stage.Choosing,"Both acknowledged ceremony");
        yield return Wait(()=>OwnSurvivor?FindAnyObjectByType<SurvivorSelectionView>()!=null:FindAnyObjectByType<MonsterBriefingView>()!=null,"Own approved role screen");yield return null;yield return null;
        if(OwnSurvivor){Button("Superviviente "+(profile+1)).onClick.Invoke();Button("CONFIRMAR SELECCIÓN").onClick.Invoke();}else Button("ESTOY LISTO").onClick.Invoke();
        yield return Wait(()=>OnlineRound.Instance!=null&&OnlineRound.Instance.Bound,"Both actors and authoritative puzzle world initialized",150);
        yield return Wait(()=>OnlineRound.Instance.Series.Round==round&&World.combat.State.CanAct,"Actual Day 1 presentation completes");
        if(firstMap<0){firstMap=session.Map;File.AppendAllText(folder+"/"+peer+".txt","MAP choice="+session.MapChoice+" resolved="+GameMaps.Name(firstMap)+"\n");}
        Check(session.Map==firstMap,"Room map is retained through days, role swaps, decider and new series");
        Check(GameMaps.Valid(session.Map)&&UnityEngine.SceneManagement.SceneManager.GetSceneByName(GameMaps.SceneName(session.Map)).isLoaded&&session.Map==session.Snapshot.map,"Host map survives synchronized scene transitions");
        Check(World.combat.State.Day==1&&World.combat.State.Captures==0,"New round starts Day 1");
        yield return Wait(()=>OnlineWorld.Instance.Survivor.Cooldown>8&&OnlineWorld.Instance.Monster.Cooldown>8&&OnlineWorld.Instance.Monster.TrapCooldown>8,"Both roles receive ten-second start cooldown after each round card",3);
        Check(World.points.Length==(session.Map==1?26:52)&&World.mechanisms.Length==11,"Map-specific object supports and eleven mechanisms retained");
        Check(World.Pickups.Length==7&&World.State.Count==0&&World.State.PresentationBits==0,"Fresh seven unique pickups and empty inventory/progress");
        Check(FindObjectsByType<OnlineActor>().Length==2&&FindObjectsByType<OnlineRound>().Length==1,"Exactly two network actors and one round authority");
        Check(sampler.Actor.HasInputAuthority&&sampler.Actor.IsMonster!=OwnSurvivor,"Own controls follow identity, not Host role");
        yield return Wait(()=>MansionRoundUI.Instance!=null&&MansionRoundUI.Instance.Built,"Existing complete uGUI HUD reused");
        if(Arg("--captureOnline")=="1"&&round==1)ScreenCapture.CaptureScreenshot(folder+"/"+peer+"-hud.png");
        yield return Barrier("round-ready");
    }
    private void CombatFixture()
    {
        var survivor=OnlineWorld.Instance.Survivor;var monster=OnlineWorld.Instance.Monster;
        var anchor=FindObjectsByType<MonsterDestination>().Single(d=>d.zone==MonsterDestination.Zone.Garden);
        var capsule=survivor.GetComponent<CapsuleCollider>();
        Check(anchor.TryGetPosition(capsule,out var origin),"Combat fixture uses validated authored garden floor");
        Move(survivor,origin,Quaternion.identity);
        var floor=origin+capsule.center-Vector3.up*capsule.height*.5f;bool found=false;
        foreach(var d in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
            if(MonsterDestination.TryPosition(floor+d*1.3f,monster.GetComponent<CapsuleCollider>(),out var position))
            {Move(monster,position,Quaternion.LookRotation(-d));found=true;break;}
        Check(found,"Combat fixture has real space for monster capsule");
    }
    private IEnumerator CaptureDay(int expectedDay)
    {
        for(int hit=0;hit<2;hit++)
        {
            if(host)CombatFixture();
            yield return Barrier("hit-position");yield return new WaitForSecondsRealtime(.2f);
            if(host)World.combat.TryAttack(false);
            yield return Wait(()=>World.combat.State.HitsToday==hit+1,"Accepted authoritative hit replicated",4);
            yield return Barrier("hit-confirmed");yield return new WaitForSecondsRealtime(1.4f);
        }
        if(expectedDay<=3)
        {
            yield return Wait(()=>World.combat.State.Day==expectedDay&&!World.combat.State.Transitioning,"Death, next day card and validated respawn",15);
            yield return Wait(()=>World.player.transform.position.y>(session.Map==1?4:6),"Daily survivor spawn arrives upstairs on render timeline",5);
            Check(OnlineWorld.Instance.Survivor.Cooldown>8&&OnlineWorld.Instance.Monster.Cooldown>8&&OnlineWorld.Instance.Monster.TrapCooldown>8,"Next day ten-second cooldown replicated for survivor, portal and trap");
        }
        else
        {
            yield return Wait(()=>OnlineRound.Instance.Series.Current==SeriesState.Phase.RoundResult,"Third capture records monster result once",15);
            Check(World.combat.State.Day==3&&World.combat.State.Captures==3,"No Day 4");
        }
        yield return Barrier("capture-complete");
    }
    private IEnumerator Solve(bool exchange,int route)
    {
        if(exchange)
        {
            foreach(var item in new[]{MansionPuzzleState.Item.Hammer,MansionPuzzleState.Item.Fuse,MansionPuzzleState.Item.CodeNote})yield return Use(Item(item),()=>World.State.Has(item));
            var key=Item(MansionPuzzleState.Item.Key1);yield return Use(key,()=>World.ReplacementTarget!=null);
            if(OwnSurvivor)OnlineRound.Instance.Request("replace",0);
            yield return Wait(()=>World.State.Has(MansionPuzzleState.Item.Key1)&&Item(MansionPuzzleState.Item.Hammer).gameObject.activeSelf,"Atomic replacement drops first item on physical floor",5);
            var hammer=Item(MansionPuzzleState.Item.Hammer);yield return Use(hammer,()=>World.ReplacementTarget!=null);
            GameObject blocker=null;
            if(host){blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Unsafe drop test only";blocker.GetComponent<Collider>().isTrigger=true;blocker.transform.position=World.player.transform.position-Vector3.up*.8f;blocker.transform.localScale=Vector3.one*.5f;Physics.SyncTransforms();}
            yield return Barrier("unsafe-swap-fixture");
            if(OwnSurvivor)OnlineRound.Instance.Request("replace",1);
            yield return Wait(()=>World.ReplacementTarget==null,"Unsafe swap cancels modal",5);
            Check(World.State.Has(MansionPuzzleState.Item.Fuse)&&hammer.gameObject.activeSelf&&!Item(MansionPuzzleState.Item.Fuse).gameObject.activeSelf,"Unsafe swap loses neither item");
            if(host)Destroy(blocker);yield return Barrier("unsafe-fixture-removed");yield return null;
            yield return Use(hammer,()=>World.ReplacementTarget!=null);
            if(OwnSurvivor)OnlineRound.Instance.Request("replace",1);
            yield return Wait(()=>World.State.Has(MansionPuzzleState.Item.Hammer)&&Item(MansionPuzzleState.Item.Fuse).gameObject.activeSelf,"Dropped item can be picked up again",5);
            Vector3 drop=Item(MansionPuzzleState.Item.Fuse).transform.position;
            yield return CaptureDay(2);Check(Vector3.Distance(drop,Item(MansionPuzzleState.Item.Fuse).transform.position)<.01f&&World.State.Has(MansionPuzzleState.Item.CodeNote),"Day 2 preserves exact dropped pose and inventory");
            yield return CaptureDay(3);Check(Vector3.Distance(drop,Item(MansionPuzzleState.Item.Fuse).transform.position)<.01f&&World.State.Has(MansionPuzzleState.Item.Hammer),"Day 3 preserves dropped pose and inventory");
        }
        else yield return Use(Item(MansionPuzzleState.Item.Key1),()=>World.State.Has(MansionPuzzleState.Item.Key1));
        for(int safe=0;safe<2;safe++)
        {
            int index=safe;yield return Use(Target(MansionPuzzleTarget.Kind.Safe,index),()=>World.State.SafeOpened(index));
            Check(!World.State.Has(index==0?MansionPuzzleState.Item.Key1:MansionPuzzleState.Item.Key2),"Safe key consumed, permanent progress retained");
            var reward=index==0?MansionPuzzleState.Item.Key2:MansionPuzzleState.Item.Key3;
            yield return Use(Item(reward),()=>World.State.Has(reward));
        }
        if(!exchange)yield return Use(Item(MansionPuzzleState.Item.Hammer),()=>World.State.Has(MansionPuzzleState.Item.Hammer));
        for(int r=0;r<2;r++){int index=r;yield return Use(Target(MansionPuzzleTarget.Kind.Boards,index),()=>World.State.BoardBroken(index));}
        if(exchange)
        {
            yield return Use(Item(MansionPuzzleState.Item.Fuse),()=>World.ReplacementTarget!=null);
            int slot=Enumerable.Range(0,3).First(i=>World.State.Slot(i)==MansionPuzzleState.Item.Hammer);
            if(OwnSurvivor)OnlineRound.Instance.Request("replace",slot);
            yield return Wait(()=>World.State.Has(MansionPuzzleState.Item.Fuse),"Persistent fuse safely retrieved",5);
        }
        else yield return Use(Item(MansionPuzzleState.Item.Fuse),()=>World.State.Has(MansionPuzzleState.Item.Fuse));
        yield return Use(Target(MansionPuzzleTarget.Kind.Generator),()=>World.State.Powered);
        Check(!World.State.Has(MansionPuzzleState.Item.Fuse)&&!World.State.CodeAccepted(0)&&!World.State.CodeAccepted(1),"Shared energy consumes fuse, neither keyboard solved");
        if(!exchange)yield return Use(Item(MansionPuzzleState.Item.CodeNote),()=>World.State.Has(MansionPuzzleState.Item.CodeNote));
        for(int r=0;r<2;r++)
        {
            int index=r;yield return Use(Target(MansionPuzzleTarget.Kind.CodeLock,index),()=>World.CodeTarget!=null);
            if(OwnSurvivor)OnlineRound.Instance.Request("code",0,"xxxx");
            yield return new WaitForSecondsRealtime(.3f);Check(!World.State.CodeAccepted(index),"Wrong code rejected");
            if(OwnSurvivor)yield return Wait(()=>MansionRoundUI.Instance.CodeFeedbackText=="Código incorrecto","Wrong-code feedback reaches the owning HUD",5);
            yield return Barrier("wrong-code-observed");
            if(OwnSurvivor)OnlineRound.Instance.Request("code",0,World.State.Code);
            yield return Wait(()=>World.State.CodeAccepted(index),"Correct note code accepted independently",5);
            if(index==0)Check(!World.State.CodeAccepted(1)&&!World.State.DoorOpened(1),"Main code does not unlock basement");
            yield return Use(Target(MansionPuzzleTarget.Kind.Door,index),()=>World.State.DoorOpened(index));
            Check(World.State.Has(MansionPuzzleState.Item.Key3),"Final key not consumed");
        }
        Check(World.State.DoorOpened(0)&&World.State.DoorOpened(1),"Both routes unlocked in same round");
        yield return Use(Target(MansionPuzzleTarget.Kind.Exit,route),()=>World.State.Escaped);
        yield return Wait(()=>OnlineRound.Instance.Series.Current==SeriesState.Phase.RoundResult,"Escape records authoritative series result",5);
        Check(OnlineRound.Instance.Series.Results.Count==OnlineRound.Instance.Series.Round,"Exactly one result per round");
    }
    private IEnumerator Continue()
    {
        yield return Wait(()=>FindObjectsByType<Button>().Any(b=>b.name is "CONTINUAR" or "NUEVA SERIE"),"Result action rendered",5);
        var primary=FindObjectsByType<Button>().Single(b=>b.name is "CONTINUAR" or "NUEVA SERIE");
        Check(Mathf.Abs(primary.GetComponent<RectTransform>().anchoredPosition.x)<.01f,"Online result primary action centered");
        if(OnlineRound.Instance.Series.Winner!=0)
        {
            string winnerName=OnlineRound.Instance.Series.Winner==1?session.Snapshot.nameA:session.Snapshot.nameB;
            yield return Wait(()=>GameObject.Find("Series winner")?.GetComponent<TMP_Text>()?.text=="GANADOR DE LA SERIE\n"+winnerName,"Named final winner appears on both peers",5);
        }
        yield return Barrier("before-continue");var before=OnlineRound.Instance.Series.Current;
        if(host)OnlineRound.Instance.Request("continue");yield return new WaitForSecondsRealtime(.4f);
        Check(OnlineRound.Instance!=null&&OnlineRound.Instance.Series.Current==before,"One confirmation cannot advance the round");
        yield return Barrier("first-confirmation-observed");
        if(!host)OnlineRound.Instance.Request("continue");yield return new WaitForSecondsRealtime(.4f);
    }
    private IEnumerator Healing()
    {
        yield return Use(Item(MansionPuzzleState.Item.Healing),()=>World.State.Has(MansionPuzzleState.Item.Healing));
        if(OwnSurvivor)OnlineRound.Instance.Request("heal");
        yield return Wait(()=>World.HealingMessage=="No necesitas curarte","Healthy-player warning replicated without a second UI timer",5);
        Check(!World.IsHealing&&World.State.Has(MansionPuzzleState.Item.Healing),"Unnecessary healing never consumes item");
        if(host)CombatFixture();
        yield return Barrier("healing-hit");yield return new WaitForSecondsRealtime(.2f);if(host)World.combat.TryAttack(false);
        yield return Wait(()=>World.combat.State.NeedsHealing&&World.combat.State.HitsToday==1,"Wound requires healing",5);
        if(OwnSurvivor){var input=new OnlineInput{Forward=Vector3.forward,AimOrigin=World.player.transform.position,AimDirection=Vector3.forward,Zone=-1};input.Buttons.Set(OnlineButton.Hold,true);sampler.ProbeInput=input;}
        yield return Wait(()=>World.IsHealing,"Real hold begins replicated healing",5);yield return new WaitForSecondsRealtime(.8f);
        if(OwnSurvivor)sampler.ProbeInput=new OnlineInput{Forward=Vector3.forward,AimDirection=Vector3.forward,Zone=-1};
        yield return Wait(()=>!World.IsHealing,"Releasing hold interrupts remote healing",5);Check(World.State.Has(MansionPuzzleState.Item.Healing)&&World.combat.State.HitsToday==1,"Interrupted healing preserves item and wound");
        yield return Barrier("healing-interrupted");
        foreach(bool sprinting in new[]{false,true})
        {
            if(OwnSurvivor){var input=new OnlineInput{Forward=Vector3.forward,AimDirection=Vector3.forward,Zone=-1};input.Buttons.Set(OnlineButton.Hold,true);sampler.ProbeInput=input;}
            yield return Wait(()=>World.IsHealing,"Stationary healing begins before movement",5);
            yield return Barrier("both-observe-stationary-heal");yield return new WaitForSecondsRealtime(.2f);
            if(OwnSurvivor){var input=sampler.ProbeInput.Value;input.Move=Vector2.up;input.Buttons.Set(OnlineButton.Sprint,sprinting);sampler.ProbeInput=input;}
            yield return Wait(()=>!World.IsHealing,"Host cancels healing on walk/sprint intent "+sprinting,5);
            Check(World.State.Has(MansionPuzzleState.Item.Healing)&&World.combat.State.HitsToday==1,"Movement cancellation preserves unique medicine and wound");
            if(OwnSurvivor)sampler.ProbeInput=new OnlineInput{Forward=Vector3.forward,AimDirection=Vector3.forward,Zone=-1};
            yield return new WaitForSecondsRealtime(.5f);yield return Barrier("movement-heal-cancel");
        }
        if(OwnSurvivor){var input=new OnlineInput{Forward=Vector3.forward,AimOrigin=World.player.transform.position,AimDirection=Vector3.forward,Zone=-1};input.Buttons.Set(OnlineButton.Hold,true);sampler.ProbeInput=input;}
        yield return Wait(()=>World.State.HealingUsed,"Five-second hold consumes unique healing item",8);
        if(OwnSurvivor)sampler.ProbeInput=new OnlineInput{Forward=Vector3.forward,AimDirection=Vector3.forward,Zone=-1};
        yield return Wait(()=>World.combat.State.HitsToday==0&&!World.combat.State.Wounded,"Healing restores original combat state",3);
        Check(!World.State.Has(MansionPuzzleState.Item.Healing)&&!Item(MansionPuzzleState.Item.Healing).gameObject.activeSelf,"Healing cannot duplicate");yield return Barrier("healed");
    }
    private IEnumerator Run()
    {
        yield return null;yield return null;OnlineSessionController.TestRoleDraw=()=>int.Parse(Arg("--survivorSeat","1"));
        session=OnlineSessionController.Open();sampler=session.GetComponent<OnlinePlayerInput>();
        if(!host)yield return Wait(()=>File.Exists(folder+"/code"),"Host room code");
        if(host)
        {
            var lobby=session.GetComponent<OnlineLobbyView>();
            foreach(var field in session.GetComponentsInChildren<TMP_InputField>(true))
            {if(field.name=="Tu nombre input")field.text="Ana";if(field.name=="Región compartida input")field.text="sa";}
            Check(!lobby.ChoosingMap&&session.Runner==null,"Opening lobby does not create room or reveal map chooser");
            Button("CREAR SALA").onClick.Invoke();yield return null;
            Check(lobby.ChoosingMap&&session.Runner==null,"Create shows map chooser without opening Runner");
            Button("Map "+Arg("--map","0")).onClick.Invoke();
            yield return Wait(()=>session.Runner!=null&&session.Runner.IsRunning&&!session.Busy,"Map click creates real Host room",80);
        }
        else {var connection=session.Connect(false,File.ReadAllText(folder+"/code"),"Bruno","sa");yield return Wait(()=>connection.IsCompleted,"Photon connection");}
        Check(session.Runner!=null&&session.Runner.IsRunning,"Real Photon transport");if(host)File.WriteAllText(folder+"/code",session.RoomCode);
        yield return Prepare(1,0);int originalSurvivor=session.Snapshot.survivor;
        var identity=host?session.Authority.Series:null;
        // Monster cannot issue a survivor pickup command.
        if(!OwnSurvivor)OnlineRound.Instance.Request("use",100);yield return new WaitForSecondsRealtime(.25f);
        Check(World.State.Count==0,"Opponent cannot mutate survivor inventory");
        yield return Solve(true,0);yield return Continue();
        yield return Prepare(2,1);Check(session.Snapshot.survivor==3-originalSurvivor,"Round 2 swaps roles without reroll");
        if(host)Check(ReferenceEquals(identity,session.Authority.Series),"Same SeriesState retained across network scene loads");
        yield return Healing();
        if(Arg("--twoRoundWin")=="1")
        {
            yield return CaptureDay(2);yield return CaptureDay(3);yield return CaptureDay(4);
            Check(OnlineRound.Instance.Series.Results.Count==2&&OnlineRound.Instance.Series.Winner==originalSurvivor,"Two consecutive victories finish series after two rounds");
            yield return Continue();yield return Wait(()=>OnlineRound.Instance.Series.Current==SeriesState.Phase.FinalResult,"Both confirm two-round final screen",5);
            yield return Continue();yield return Prepare(1,2);
            Check(OnlineRound.Instance.Series.Results.Count==0&&GameObject.Find("Series winner")==null,"New two-round series clears previous winner UI");
            yield return Barrier("done-two");File.AppendAllText(folder+"/"+peer+".txt","TOTAL "+checks+" PASS\n");
            if(host){yield return new WaitForSecondsRealtime(1);var leave=session.Leave(true);yield return Wait(()=>leave.IsCompleted,"Leave complete");}else yield return Wait(()=>session.Runner==null,"Peer closes cleanly");
            Application.Quit();yield break;
        }
        yield return Solve(false,1);yield return Continue();
        yield return Prepare(3,2);Check(session.Snapshot.survivor==originalSurvivor,"Decisive round uses authoritative test draw");
        yield return CaptureDay(2);yield return CaptureDay(3);yield return CaptureDay(4);
        Check(OnlineRound.Instance.Series.Results.Count==3&&OnlineRound.Instance.Series.Winner!=0,"Decider establishes final winner");
        yield return Continue();yield return Wait(()=>OnlineRound.Instance.Series.Current==SeriesState.Phase.FinalResult,"Both confirm final series screen",5);
        yield return Continue();yield return Prepare(1,2);
        Check(OnlineRound.Instance.Series.Results.Count==0,"New series resets results and gameplay");
        Check(FindObjectsByType<NetworkRunner>().Count(r=>r.IsRunning)==1,"No duplicate Runner across four rounds");
        yield return Barrier("done");File.AppendAllText(folder+"/"+peer+".txt","TOTAL "+checks+" PASS\n");
        if(host){yield return new WaitForSecondsRealtime(1);var leave=session.Leave(true);yield return Wait(()=>leave.IsCompleted,"Leave complete");}
        else yield return Wait(()=>session.Runner==null,"Peer closes cleanly after Host leaves");
        Application.Quit();
    }
}
#endif
