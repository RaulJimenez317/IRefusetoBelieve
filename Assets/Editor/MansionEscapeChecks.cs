using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

/// <summary>Opt-in real scene integration via authority APIs, not a human walkthrough.</summary>
[InitializeOnLoad]
public static class MansionEscapeChecks
{
    private const string Pending="MansionEscapeChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly StringBuilder report=new();
    private static LocalSeriesSession session;
    private static MansionPuzzleWorld world;
    private static Keyboard keyboard;
    private static Mouse mouse;
    static MansionEscapeChecks()
    {
        EditorApplication.playModeStateChanged+=mode=>
        {
            if(mode==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)) { SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin; }
            if(mode==PlayModeStateChange.ExitingPlayMode) Cleanup();
        };
    }
    [MenuItem("Tools/Mansion Escape/2 Run Puzzle And Round Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlaying || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Preserve unsaved scene work and exit Play Mode");
        EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    private static void Check(bool ok,string label)
    {
        report.AppendLine((ok?"PASS ":"FAIL ")+label);Directory.CreateDirectory("Logs");File.WriteAllText("Logs/MansionEscapeChecks.txt",report.ToString());
        if(!ok)throw new InvalidOperationException(label);
    }
    private static void Begin()
    {
        report.Clear();report.AppendLine("Unity Play Mode. Real physics and authority APIs; actors repositioned by test. Not manual navigation, visual QA or network validation.");
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();stack.Push(Suite());EditorApplication.update+=Tick;
        keyboard=InputSystem.AddDevice<Keyboard>("Escape test keyboard");mouse=InputSystem.AddDevice<Mouse>("Escape test mouse");
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
    }
    private static IEnumerator Wait(float seconds)
    { double until=Time.timeAsDouble+seconds;while(Time.timeAsDouble<until)yield return null; }
    private static IEnumerator Use(MansionPuzzleTarget target,Transform approach=null,bool input=false)
    {
        var body=world.player.GetComponent<Rigidbody>();
        Vector3 floor=approach!=null?approach.position:target.approach!=null?target.approach.position:
            world.points.FirstOrDefault(p=>p.Occupant==target)?.approach.position ?? target.transform.parent.GetComponent<MansionPuzzleTarget>().approach.position;
        var capsule=body.GetComponent<CapsuleCollider>();
        body.position=floor+Vector3.up*(capsule.height/2-capsule.center.y+.06f);body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.12f);
        if(input)
        {
            Check(world.Reach(target),"Physical input target in range and sight");
            if(target.kind==MansionPuzzleTarget.Kind.Pickup)InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
            else InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left));
            yield return Wait(.12f);InputSystem.QueueStateEvent(keyboard,new KeyboardState());InputSystem.QueueStateEvent(mouse,new MouseState());yield return Wait(.1f);
            Check(target.kind==MansionPuzzleTarget.Kind.Pickup?world.State.Has(target.item):world.State.BoardBroken(target.index),"Input System E / left click reaches actual interactor "+target.label);
        }
        else Check(world.TryUse(target),"Use "+target.kind+" "+target.label);
        if(target.kind==MansionPuzzleTarget.Kind.Safe)yield return Wait(target.GetComponent<MansionSafePresentation>()?.duration+.05f??.05f);yield return null;
    }
    private static MansionPuzzleTarget Mechanism(MansionPuzzleTarget.Kind kind,int index=0)=>world.mechanisms.First(t=>t.kind==kind && t.index==index);
    private static MansionPuzzleTarget Item(MansionPuzzleState.Item item)=>session.RoundInstance.GetComponentsInChildren<MansionPuzzleTarget>(true).First(t=>t.kind==MansionPuzzleTarget.Kind.Pickup && t!=world.pickupTemplate && t.item==item && t.gameObject.activeInHierarchy);
    private static void Rules()
    {
        var items=new[]{MansionPuzzleState.Item.Key1,MansionPuzzleState.Item.Hammer,MansionPuzzleState.Item.Fuse,MansionPuzzleState.Item.CodeNote};
        var ids=new[]{"A","B","C","D","E","F"};string previous="";bool valid=true;
        for(int seed=0;seed<100;seed++)
        {
            var plan=MansionSpawnPlan.Create(new[]{63,63,63,63,63,63},ids,items,previous,new System.Random(seed));
            string signature=string.Join("|",plan.Select(i=>ids[i]));valid&=plan.Distinct().Count()==4 && signature!=previous;previous=signature;
        }
        Check(valid,"100 seeded layouts: unique supports and no immediate repeat when alternatives exist");
        var restricted=MansionSpawnPlan.Create(new[]{9,1,16,32},ids.Take(4).ToArray(),items,"",new System.Random(0));
        Check(restricted!=null && restricted[0]==1 && restricted[1]==0,"Restricted masks use backtracking rather than consuming hammer-only support");
        var unique=MansionSpawnPlan.Create(new[]{1,8,16,32},ids.Take(4).ToArray(),items,"A|B|C|D",new System.Random(0));
        Check(unique!=null && unique.SequenceEqual(new[]{0,1,2,3}),"Sole valid layout may repeat when no alternative exists");
        Check(MansionSpawnPlan.Create(new[]{1,0,16,32},ids.Take(4).ToArray(),items,"",new System.Random(0))==null,"Impossible item mask assignment rejected");
        for(int route=0;route<2;route++)
        {
            var s=new MansionPuzzleState("0042");
            Check(!s.OpenSafe(0) && !s.OpenSafe(1) && !s.OpenDoor(route) && !s.Escape(route),"Rules reject missing dependencies route "+route);
            Check(!s.SubmitCode(route,"0042") && !s.BreakBoards(route),"Rules require power and hammer");
            Check(s.Collect(MansionPuzzleState.Item.Key1) && !s.Collect(MansionPuzzleState.Item.Key1) && s.OpenSafe(0) && !s.OpenSafe(0),"Independent key 1 and one-shot safe 1");
            Check(!s.Has(MansionPuzzleState.Item.Key1),"Key 1 consumed by safe");
            Check(s.Collect(MansionPuzzleState.Item.Key2) && s.OpenSafe(1) && s.Collect(MansionPuzzleState.Item.Key3),"Acyclic key chain 1 -> 2 -> 3");
            Check(!s.Has(MansionPuzzleState.Item.Key2),"Key 2 consumed by safe");
            Check(s.Collect(MansionPuzzleState.Item.Fuse) && s.InsertFuse() && !s.InsertFuse() && !s.Collect(MansionPuzzleState.Item.Fuse),"Fuse consumed once and cannot duplicate after installation");
            Check(!s.SubmitCode(route,"1234") && s.SubmitCode(route,"0042") && !s.OpenDoor(route),"Code matches; boards and note still required");
            s.Collect(MansionPuzzleState.Item.Hammer);s.Collect(MansionPuzzleState.Item.CodeNote);
            Check(s.CodeAccepted(route) && !s.CodeAccepted(1-route) && !s.OpenDoor(1-route),"Code accepted only on selected route " + route);
            Check(s.Powered && !s.Has(MansionPuzzleState.Item.Fuse),"One generator powers both route mechanisms");
            Check(s.SubmitCode(1-route,"0042") && s.BreakBoards(0) && s.BreakBoards(1) && s.OpenDoor(0) && s.OpenDoor(1),"Both doors open independently from shared progress");
            Check(s.Escape(route) && !s.Escape(1-route) && s.Escaped && s.EscapeRoute==route,"Either route completes only once");
            var fresh=new MansionPuzzleState("9999");Check(!fresh.Powered && !fresh.Has(MansionPuzzleState.Item.Key1) && !fresh.SafeOpened(0) && !fresh.DoorOpened(route) && !fresh.CodeAccepted(0) && !fresh.CodeAccepted(1),"New round starts clean");
        }
    }
    private static IEnumerator Suite()
    {
        Rules();Check(session.Advance() && session.Advance(),"Start and assign roles");
        var template=(GameObject)new SerializedObject(session).FindProperty("roundTemplate").objectReferenceValue;
        var configured=template.GetComponentInChildren<MansionPuzzleWorld>(true);
        configured.points[0].reachable=false;
        Check(!session.Advance() && session.State.Current==SeriesState.Phase.PreparingRound && !session.RoundInstance.activeSelf,
            "Deliberately invalid point refuses to start a round (expected diagnostic error)");
        configured.points[0].reachable=true;
        string previous="";
        for(int round=0;round<3;round++)
        {
            var profile=(LocalSeriesSession.Profile)round;
            int survivorPlayer=session.State.SurvivorPlayer;
            Check(session.SelectProfile(survivorPlayer,profile) && !session.SelectProfile(3-survivorPlayer,profile),
                "Preparation selects the survivor profile for the correct player");
            Check(session.Advance() && session.State.Current==SeriesState.Phase.Playing,"Validated mansion round "+(round+1)+" starts");
            world=session.RoundInstance.GetComponentInChildren<MansionPuzzleWorld>();
            Check(world.Ready && world.Layout!=previous,"Different valid item distribution round "+(round+1));previous=world.Layout;
            Check(world.points.GroupBy(p=>p.room).All(g=>g.Count()>=2) && world.points.All(p=>p.IsValid()),"Two supported clear points per room including garden/basement");
            foreach(var group in world.points.GroupBy(p=>p.room))report.AppendLine("ROOM "+group.Key+" points="+group.Count());
            var loose=world.points.Where(p=>p.Occupant!=null).ToArray();
            Check(loose.Length==5 && loose.Select(p=>p.Occupant.item).Distinct().Count()==5 && loose.Select(p=>p.transform.position).Distinct().Count()==5 && loose.Count(p=>p.Occupant.item==MansionPuzzleState.Item.Healing)==1,"Five unique loose items including one medical supply, distinct supports; rewards remain inside safes");
            session.Observe(session.State.SurvivorPlayer);
            yield return Wait(.2f);
            var animator=world.player.GetComponent<SurvivorAnimationDriver>().VisualAnimator;
            var ability=world.player.GetComponent<SurvivorAbilities>();
            var expected=profile==LocalSeriesSession.Profile.YoungBoy?SurvivorAbilityState.Kind.Dodge:
                profile==LocalSeriesSession.Profile.Police?SurvivorAbilityState.Kind.Pistol:SurvivorAbilityState.Kind.Parry;
            Check(animator.avatar.isValid && !animator.applyRootMotion && animator.runtimeAnimatorController==ability.AnimationSet.locomotion
                && ability.State.Ability==expected && !session.SelectProfile(survivorPlayer,profile),
                profile+" uses its own controller and skill; profile cannot change during the round");
            Check(session.RoundInstance.GetComponentInChildren<MonsterMotor>().Combat==world.combat,profile+" monster shares actual combat");
            if (round == 0)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
                yield return Wait(.12f);
                Check(Cursor.lockState == CursorLockMode.None, "F1 releases the cursor for the local player switch");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(.1f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F1));
                yield return Wait(.12f);
                Check(Cursor.lockState == CursorLockMode.Locked, "Escape returns control to the active player");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Wait(.1f);
            }
            yield return Wait(3.2f);
            var key=Item(MansionPuzzleState.Item.Key1);var position=world.player.transform.position;
            world.player.GetComponent<Rigidbody>().position=new Vector3(45,1,-20);Physics.SyncTransforms();
            Check(!world.TryUse(key),"Cannot collect remotely");
            var keyPoint=world.points.First(p=>p.Occupant==key).approach.position;
            var survivorBody=world.player.GetComponent<Rigidbody>();survivorBody.position=keyPoint+Vector3.up*1.06f;Physics.SyncTransforms();yield return Wait(.12f);
            session.Observe(3-session.State.SurvivorPlayer);Check(!world.TryUse(key),"Monster observation cannot issue survivor pickup commands");session.Observe(session.State.SurvivorPlayer);
            var trap=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MonsterSetup.Trap),new Vector3(0,100,0),Quaternion.identity).GetComponent<BearTrap>();
            // This fixture isolates the interaction lock; physical pressure-plate coverage is tested by TrapRefinementChecks.
            var trapLock=world.player.GetComponent<SurvivorRestraint>()??world.player.gameObject.AddComponent<SurvivorRestraint>();
            Check(trapLock.TryCapture(trap) && !world.TryUse(key),profile+" trap blocks puzzle interaction");
            world.player.GetComponent<SurvivorRestraint>().Release();UnityEngine.Object.Destroy(trap.gameObject);
            yield return Use(key,null,round==0);
            Check(world.State.Has(MansionPuzzleState.Item.Key1) && !key.gameObject.activeSelf && !world.TryUse(key),"Key 1 no duplicate pickup");
            yield return Use(Mechanism(MansionPuzzleTarget.Kind.Safe));yield return Use(Item(MansionPuzzleState.Item.Key2));
            yield return Use(Mechanism(MansionPuzzleTarget.Kind.Safe,1));yield return Use(Item(MansionPuzzleState.Item.Key3));
            yield return Wait(3.2f);
            yield return Use(Item(MansionPuzzleState.Item.Hammer));yield return Use(Item(MansionPuzzleState.Item.Fuse));yield return Use(Mechanism(MansionPuzzleTarget.Kind.Generator));yield return Use(Item(MansionPuzzleState.Item.CodeNote));
            Check(world.Selected==MansionPuzzleState.Item.CodeNote && world.State.Code.Length==4,"Inventory note exposes same round code as powered lock");
            if(round==0)
            {
                var selected=world.Selected;InputSystem.QueueStateEvent(mouse,new MouseState{scroll=new Vector2(0,120)});yield return Wait(.12f);
                InputSystem.QueueStateEvent(mouse,new MouseState());yield return Wait(.1f);
                Check(world.Selected!=selected,"Mouse wheel changes inventory selection");
            }
            if(round==0)
            {
                var mob=session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>();var body=world.player.GetComponent<Rigidbody>();
                for(int hit=0;hit<2;hit++) { body.position=new Vector3(0,1.06f,0);mob.position=body.position+Vector3.forward*1.2f;Physics.SyncTransforms();yield return Wait(.1f);world.combat.TryAttack(false);yield return Wait(Mathf.Max(1.4f,(float)world.combat.State.DayTransitionRemaining(Time.timeAsDouble)+.15f)); }
                Check(world.combat.State.Captures==1 && world.combat.State.Day==2 && world.State.Has(MansionPuzzleState.Item.Key3) && world.State.SafeOpened(1),"Capture advances day without losing inventory, layout or safes");
            }
            Check(world.State.Powered && !world.State.Has(MansionPuzzleState.Item.Fuse),"Fuse installation powers shared generator");
            yield return Use(Mechanism(MansionPuzzleTarget.Kind.CodeLock,round%2));
            if(round==0)
            {
                var mob=session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>();var body=world.player.GetComponent<Rigidbody>();
                for(int hit=0;hit<2;hit++) { mob.position=body.position+Vector3.back*1.2f;Physics.SyncTransforms();yield return Wait(.1f);world.combat.TryAttack(false);yield return Wait(Mathf.Max(1.4f,(float)world.combat.State.DayTransitionRemaining(Time.timeAsDouble)+.15f)); }
                Check(world.combat.State.Captures==2 && world.combat.State.Day==3 && world.CodeTarget==null && world.IsObservedSurvivor,
                    "Capture during code panel closes modal and restores input after next day");
                Check(world.State.Powered && world.State.Has(MansionPuzzleState.Item.Key3),"Power and inventory persist after modal capture");
                yield return Use(Mechanism(MansionPuzzleTarget.Kind.CodeLock,round%2));
            }
            Check(!world.SubmitCode(world.State.Code=="0000"?"9999":"0000") && !world.State.CodeAccepted(round%2),"Wrong code rejected");
            var feedback=Mechanism(MansionPuzzleTarget.Kind.CodeLock,round%2).GetComponent<MansionKeypadAudio>();
            Check(feedback!=null && feedback.click!=null && feedback.accepted!=null && feedback.denied!=null
                && feedback.GetComponent<AudioSource>().spatialBlend==1 && !feedback.GetComponent<AudioSource>().loop
                && feedback.GetComponent<AudioSource>().volume<=.3f,"Existing positional keypad sounds assigned with bounded volume; no looping");
            yield return Wait(.03f);
            var deniedClip=GameAudio.Library?.Get(GameSound.CodeDenied)?.clip??feedback.denied;
            Check(UnityEngine.Object.FindObjectsByType<AudioSource>().Any(a=>a.isPlaying&&a.clip==deniedClip&&Vector3.Distance(a.transform.position,feedback.transform.position)<.1f),"Wrong code plays actual positional keypad voice through shared audio (not subjective listening)");
            Check(world.SubmitCode(world.State.Code) && world.State.CodeAccepted(round%2) && world.CodeTarget==null && world.IsObservedSurvivor,"Correct note code accepted and input restored");
            Check(!world.State.CodeAccepted(1-round%2) && !world.State.DoorOpened(1-round%2),"Selected code leaves the other route pending in both directions");
            for(int route=0;route<2;route++)
            {
                if(route!=round%2)
                {
                    yield return Use(Mechanism(MansionPuzzleTarget.Kind.CodeLock,route));
                    Check(world.SubmitCode(world.State.Code) && world.State.CodeAccepted(route),"Other exit requires its own code submission");
                }
                var approach=Mechanism(MansionPuzzleTarget.Kind.Door,route).approach.position;
                Check(!DoorPassable(approach),"Original exit blocked before unlocking route "+route);
                yield return Use(Mechanism(MansionPuzzleTarget.Kind.Boards,route),null,round==0 && route==0);
                Check(Mechanism(MansionPuzzleTarget.Kind.Boards,route).blockers.All(b=>!b.activeSelf),"Hammer removes original physical boards route "+route);
                yield return Use(Mechanism(MansionPuzzleTarget.Kind.Door,route));
                Check(Mechanism(MansionPuzzleTarget.Kind.Door,route).blockers.All(b=>!b.activeSelf),"Physical door/collider removed only when unlocked route "+route);
                Check(DoorPassable(approach),"Standing capsule can cross original opening after unlock route "+route);
            }
            int winner=session.State.SurvivorPlayer;yield return Use(Mechanism(MansionPuzzleTarget.Kind.Exit,round%2));yield return Wait(.15f);
            Check(world.combat.State.Winner==LocalCombatState.Result.Survivor && session.State.Current==SeriesState.Phase.RoundResult
                && session.State.Results.Last().Winner==winner,"Escape route "+(round%2)+" recorded by existing combat and series authority");
            Check(!world.Allowed && !world.TryUse(Mechanism(MansionPuzzleTarget.Kind.Exit,1-round%2)),"No duplicate result or interactions after escape");
            var old=session.RoundInstance;
            Check(session.Advance(),"Continue result");
            if(round<2)Check(session.Advance(),"Swap / decisive assignment");
            if(round==2)Check(session.State.Current==SeriesState.Phase.FinalResult && session.NewMatch(),"Final series result and new match reset");
        }
        session.Advance();session.Advance();Check(session.Advance(),"Fresh series prepares mansion again");
        world=session.RoundInstance.GetComponentInChildren<MansionPuzzleWorld>();
        Check(world.Ready && world.Layout!=previous && !world.State.Powered && !world.State.CodeAccepted(0) && !world.State.CodeAccepted(1) && !world.State.SafeOpened(0)
            && !world.State.BoardBroken(0) && !world.State.DoorOpened(1) && !world.State.Has(MansionPuzzleState.Item.Key1),"New series clean progress and new distribution; no old inventory/references");
    }
    private static void Tick()
    {
        if(!EditorApplication.isPlaying)return;
        try { if(stack.Count==0){Finish();return;}var current=stack.Peek();if(!current.MoveNext())stack.Pop();else if(current.Current is IEnumerator nested)stack.Push(nested); }
        catch(Exception e){report.AppendLine("EXCEPTION "+e);Finish();}
    }
    private static bool DoorPassable(Vector3 floor)=>!Physics.CapsuleCastAll(floor+Vector3.up*.64f,floor+Vector3.up*1.68f,.52f,Vector3.forward,2.2f,
        Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(hit=>!MansionWalkability.Actor(hit.collider));
    private static void Cleanup()
    {
        EditorApplication.update-=Tick;stack.Clear();
        if(keyboard!=null && keyboard.added)InputSystem.RemoveDevice(keyboard);keyboard=null;
        if(mouse!=null && mouse.added)InputSystem.RemoveDevice(mouse);mouse=null;
    }
    private static void Finish()
    { File.WriteAllText("Logs/MansionEscapeChecks.txt",report.ToString());Debug.Log("MANSION ESCAPE CHECKS\n"+report);Cleanup();EditorApplication.isPlaying=false; }
}
