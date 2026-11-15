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

/// <summary>Actual local rounds and virtual controls. Never saves a scene or changes production deadlines.</summary>
[InitializeOnLoad]
public static class HealingChecks
{
    const string Pending="HealingChecks.Pending";
    static readonly StringBuilder report=new();static readonly Stack<IEnumerator> stack=new();
    static LocalSeriesSession session;static MansionPuzzleWorld world;static Mouse mouse;static Keyboard keyboard;
    static int errors;static GameObject testFloor,obstacle;
    static HealingChecks()
    {
        EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode)Cleanup();};
        AssemblyReloadEvents.beforeAssemblyReload+=Cleanup;
    }
    [MenuItem("Tools/Healing/2 Run Medical And Trap Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save user scene work and exit Play Mode");
        Directory.CreateDirectory("Logs/Healing");report.Clear();report.AppendLine("Automated rules and actual MansionEscapeScene Play Mode, virtual mouse and repositioned actors. Not a manual match.");
        Rules();SessionState.SetString(Pending+".Report",report.ToString());EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string name){report.AppendLine((ok?"PASS ":"FAIL ")+name);File.WriteAllText("Logs/Healing/Checks.txt",report.ToString());if(!ok)throw new InvalidOperationException(name);}
    static void Rules()
    {
        var c=new LocalCombatState();Check(!c.NeedsHealing&&!c.TryHeal()&&c.HitsToday==0,"healthy survivor cannot gain additional hits");
        Check(c.TryAttack(0,true)&&c.Wounded&&c.HitsToday==1,"first wound uses existing combat state");
        Check(c.TryHeal()&&!c.Wounded&&c.HitsToday==0&&c.SpeedMultiplier==1&&c.Captures==0,"healing removes one hit and restores mobility without clearing captures");
        Check(!c.TryAttack(.5,true),"healing does not change attack/protection deadlines");
        Check(c.TryAttack(2,true)&&c.TryAttack(4,true)&&c.Captures==1&&!c.TryHeal(),"capture cannot be healed or reversed");
        Check(c.Advance(20)&&c.Day==2&&!c.Wounded&&c.HitsToday==0&&!c.TryHeal(),"Day 2 restores mobility and keeps exactly two pending hits");
        Check(c.TryAttack(22,true)&&c.TryAttack(24,true)&&c.Advance(40)&&c.Day==3&&c.Wounded&&c.HitsToday==0,"Day 3 may retain injury but resets daily hits");
        Check(c.TryHeal()&&!c.Wounded&&c.HitsToday==0&&c.Captures==2,"persistent injury healing restores only mobility, no third pending hit");
        Check(c.TryAttack(42,true)&&c.TryHeal()&&c.HitsToday==0&&c.Captures==2,"healing after a new daily hit recovers one pending hit");
        Check(c.TryAttack(44,true)&&c.TryAttack(46,true)&&c.Winner==LocalCombatState.Result.Monster&&!c.TryHeal()&&!c.Advance(100)&&c.Day==3,"third capture still wins and never creates Day 4");
        var p=new MansionPuzzleState("1234");Check(p.Collect(MansionPuzzleState.Item.Healing)&&p.Collect(MansionPuzzleState.Item.Key1)&&p.Collect(MansionPuzzleState.Item.Fuse)&&!p.Collect(MansionPuzzleState.Item.Hammer),"medical supply occupies one of the existing three slots");
        Check(p.ConsumeHealing()&&p.Count==2&&p.HealingUsed&&!p.ConsumeHealing()&&!p.Collect(MansionPuzzleState.Item.Healing),"consumed supply cannot duplicate or respawn in the same round");
        Check(new MansionPuzzleState("5678").Collect(MansionPuzzleState.Item.Healing),"new round owns a new unconsumed medical supply");
        var d=Resources.Load<HealingPickupDefinition>("HealingPickup");Check(d!=null&&d.visual!=null&&d.icon!=null&&d.localBounds.size.y<=.161f&&d.localBounds.size.x<=.281f&&d.localBounds.size.z<=.281f,"imported medical visual fits authored pickup clearance");
        Check(d.visual.GetComponentsInChildren<Collider>(true).Length==0,"medical decoration adds no movement collider");
        var tex=new Texture2D(2,2);tex.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(d.icon)));var pixels=tex.GetPixels32();Check(pixels.Any(x=>x.a==0)&&pixels.Any(x=>x.a>200),"rendered inventory sprite contains real transparent and visible pixels");UnityEngine.Object.DestroyImmediate(tex);
    }
    static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    static void Click(bool down)=>InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Left,down));
    static void Begin()
    {
        report.Clear();report.Append(SessionState.GetString(Pending+".Report",""));errors=0;Application.logMessageReceived+=Log;
        mouse=InputSystem.AddDevice<Mouse>("MedicalCheckMouse");keyboard=InputSystem.AddDevice<Keyboard>("MedicalCheckKeyboard");
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
    }
    static void Log(string message,string trace,LogType type){if(type is LogType.Error or LogType.Exception or LogType.Assert)errors++;}
    static MansionPuzzleTarget Pickup(MansionPuzzleState.Item item)=>world.Pickups.Single(x=>x.item==item);
    static IEnumerator Approach(MansionPuzzleTarget target)
    {
        var point=world.points.FirstOrDefault(p=>p.Occupant==target);var floor=point!=null?point.approach.position:target.transform.position;
        var body=world.player.GetComponent<Rigidbody>();var capsule=world.player.GetComponent<CapsuleCollider>();body.position=floor+Vector3.up*(capsule.height/2-capsule.center.y+.04f);body.linearVelocity=Vector3.zero;
        Physics.SyncTransforms();yield return Wait(.15f);Check(world.Reach(target),"reachable pickup "+target.label);
    }
    static IEnumerator Collect(MansionPuzzleState.Item item){var target=Pickup(item);yield return Approach(target);Check(world.TryUse(target),"collect "+item);}
    static IEnumerator Hit(bool release=true)
    {
        if(release)Click(false);var body=world.player.GetComponent<Rigidbody>();var monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var mb=monster.GetComponent<Rigidbody>();var original=mb.position;bool valid=false;
        var capsule=world.player.GetComponent<CapsuleCollider>();var floor=body.position+capsule.center-Vector3.up*capsule.height/2;
        foreach(var direction in new[]{Vector3.forward,Vector3.back,Vector3.left,Vector3.right})
        {
            if(!MonsterDestination.TryPosition(floor+direction*1.2f,monster.GetComponent<CapsuleCollider>(),out var position))continue;
            if(Physics.RaycastAll(position,(body.worldCenterOfMass-position).normalized,Vector3.Distance(position,body.worldCenterOfMass),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .Any(h=>!MansionWalkability.Actor(h.collider)))continue;
            mb.position=position;mb.linearVelocity=Vector3.zero;valid=true;break;
        }
        Check(valid,"physical attacker placement without furniture edits");Physics.SyncTransforms();yield return Wait(.15f);
        int before=world.combat.State.HitsToday;world.combat.TryAttack(false);Check(world.combat.State.HitsToday==before+1,"valid real monster hit recorded");
        mb.position=original;mb.linearVelocity=Vector3.zero;Physics.SyncTransforms();
        yield return Wait(1.4f);
    }
    static IEnumerator CaptureDay()
    {
        if(world.combat.State.HitsToday==0)yield return Hit();
        yield return Hit();Check(world.combat.State.Transitioning,"capture starts actual next-day presentation");
        yield return Wait((float)world.combat.State.DayTransitionRemaining(Time.timeAsDouble)+.25f);
    }
    static IEnumerator HoldHeal(bool capture=false)
    {
        Click(true);yield return Wait(.75f);Check(world.IsHealing&&world.HealingFraction>.1f&&world.HealingFraction<.3f,"continuous mouse hold advances five-second authority timer");
        Check(MansionRoundUI.Instance.HealingVisible&&Mathf.Abs(MansionRoundUI.Instance.DisplayedHealingFraction-world.HealingFraction)<.06f,"green radial reads real healing progress");
        if(capture)yield return CaptureView("GreenHealingWheel");
        yield return Wait(4.4f);Click(false);yield return Wait(.15f);
        Check(!world.IsHealing&&world.State.HealingUsed&&!world.State.Has(MansionPuzzleState.Item.Healing)&&!world.combat.State.Wounded&&world.combat.State.HitsToday==0,"five-second hold consumes once, heals movement and never exceeds two pending hits");
        Check(!world.TryBeginHealing()&&!Pickup(MansionPuzzleState.Item.Healing).gameObject.activeSelf,"used medical supply cannot activate or reappear again");
    }
    static IEnumerator Suite()
    {
        Check(session.Advance()&&session.Advance(),"existing series begins and draws roles once");
        string previous="";Vector3 dropped=default;
        foreach(var profile in new[]{LocalSeriesSession.Profile.Duelista,LocalSeriesSession.Profile.YoungBoy,LocalSeriesSession.Profile.Police})
        {
            Check(session.SelectProfile(session.State.SurvivorPlayer,profile)&&session.Advance(),"prepare actual round with "+profile);world=session.Puzzles;
            session.Observe(session.State.SurvivorPlayer);yield return Wait(3.4f);
            Check(world.Ready&&world.Pickups.Length==7&&world.Pickups.Count(p=>p.item==MansionPuzzleState.Item.Healing)==1&&world.Layout!=previous,"one loose medical supply in a fresh distinct round distribution: "+profile);previous=world.Layout;
            Check(world.State.Count==0&&!world.State.HealingUsed,"new round resets inventory and medical consumption");
            if(profile==LocalSeriesSession.Profile.Duelista)
            {
                // Use the same canonical floor as RoundDaySpawns.ValidPoints, then verify the random arrival separately.
                var daily=world.GetComponent<RoundDaySpawns>();
                var seed=(Vector3)typeof(RoundDaySpawns).GetField("monsterFloor",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(daily);
                var nav=new MansionWalkability(seed,world.navigationBounds);
                int valid=world.points.Count(p=>p.IsValid()&&nav.CanReach(p.approach.position));
                var capsule=world.player.GetComponent<CapsuleCollider>();var arrival=world.player.transform.TransformPoint(capsule.center-Vector3.up*capsule.height*.5f);
                report.AppendLine("AUDIT canonical floor="+seed.ToString("F4")+" random arrival="+arrival.ToString("F4")+" graph="+nav.Count);
                Check(valid==world.points.Length,"all "+valid+" original spawn points retain support, space and connectivity");
                Check(nav.CanReach(arrival)&&MonsterDestination.TryPosition(arrival,capsule,out _),"actual random survivor arrival connects to canonical graph and has floor/capsule clearance");
                Check(world.mechanisms.All(m=>nav.CanReach(m.approach.position)),"all "+world.mechanisms.Length+" mechanism approaches remain connected");
                int[] masks=world.points.Select(p=>world.HealingDefinition.Fits(p)?p.EffectiveAllowedItems:p.EffectiveAllowedItems&~64).ToArray();
                var items=new[]{MansionPuzzleState.Item.Key1,MansionPuzzleState.Item.Hammer,MansionPuzzleState.Item.Fuse,MansionPuzzleState.Item.CodeNote,MansionPuzzleState.Item.Healing};
                var ids=world.points.Select(p=>p.room+"/"+p.name).ToArray();var chosen=new HashSet<int>();string last="";
                for(int i=0;i<200;i++){var plan=MansionSpawnPlan.Create(masks,ids,items,last,new System.Random(i));Check(plan!=null&&plan.Distinct().Count()==5&&(masks[plan[4]]&64)!=0,"unique valid five-item layout seed "+i);last=string.Join("|",plan.Select(n=>ids[n]));chosen.Add(plan[4]);}
                Check(chosen.Count>1,"medical supply participates in random selection across "+chosen.Count+" surfaces; eligible="+masks.Count(m=>(m&64)!=0));
            }
            if(profile==LocalSeriesSession.Profile.YoungBoy)
            {
                yield return Collect(MansionPuzzleState.Item.Key1);yield return Collect(MansionPuzzleState.Item.Hammer);yield return Collect(MansionPuzzleState.Item.Fuse);
                var medical=Pickup(MansionPuzzleState.Item.Healing);yield return Approach(medical);
                Check(!world.TryUse(medical)&&world.ReplacementTarget==medical,"fourth item opens existing three-slot replacement modal");
                int slot=Enumerable.Range(0,3).Single(i=>world.State.Slot(i)==MansionPuzzleState.Item.Hammer);
                Check(world.ConfirmReplacement(slot)&&world.State.Has(MansionPuzzleState.Item.Healing)&&world.State.Count==3,"medical pickup uses existing atomic ground replacement");dropped=Pickup(MansionPuzzleState.Item.Hammer).transform.position;
            }
            else yield return Collect(MansionPuzzleState.Item.Healing);
            Click(true);yield return Wait(.2f);Check(!world.IsHealing&&world.HealingMessage.Contains("No necesitas")&&world.State.Has(MansionPuzzleState.Item.Healing),"healthy use shows notice without consumption: "+profile);Click(false);yield return Wait(.12f);
            yield return Hit();
            Click(true);yield return Wait(.8f);Check(world.IsHealing&&world.HealingFraction>.1f,"healing starts after an actual hit: "+profile);Click(false);yield return Wait(.15f);
            Check(!world.IsHealing&&!world.State.HealingUsed&&world.combat.State.HitsToday==1,"releasing early resets progress without consuming: "+profile);
            foreach(bool sprinting in new[]{false,true})
            {
                Click(true);yield return Wait(.35f);Check(world.IsHealing,"stationary hold starts before movement interruption");
                InputSystem.QueueStateEvent(keyboard,sprinting?new KeyboardState(Key.W,Key.LeftShift):new KeyboardState(Key.W));yield return Wait(.3f);
                Check(!world.IsHealing&&!world.State.HealingUsed&&world.State.Has(MansionPuzzleState.Item.Healing)&&world.combat.State.HitsToday==1,"walk/sprint input cancels without consuming medicine: "+profile+" sprint="+sprinting);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());Click(false);yield return Wait(.3f);
            }
            if(profile==LocalSeriesSession.Profile.Duelista)
            {
                var poses=world.Pickups.Where(p=>p.gameObject.activeSelf).ToDictionary(p=>p,p=>p.transform.position);
                Click(true);yield return Wait(.3f);yield return Hit(false);Check(!world.IsHealing&&!world.State.HealingUsed,"hit interrupts treatment without losing the medical item");
                yield return Wait((float)world.combat.State.DayTransitionRemaining(Time.timeAsDouble)+.3f);
                Check(world.combat.State.Day==2&&!world.combat.State.Wounded&&world.combat.State.HitsToday==0&&world.State.Has(MansionPuzzleState.Item.Healing),"actual Day 2 restores mobility and preserves carried medical supply");
                yield return CaptureDay();Check(world.combat.State.Day==3&&world.combat.State.Wounded&&world.combat.State.HitsToday==0,"actual Day 3 retains wound and two pending hits");
                Check(poses.All(p=>p.Key.transform.position==p.Value)&&world.Layout==previous,"uncollected object locations and layout persist through all three days");
                yield return HoldHeal(true);
                Check(world.combat.State.Captures==2&&world.player.SpeedMultiplier==1,"mobility-only treatment on Day 3 does not undo captures");
            }
            else
            {
                if(profile==LocalSeriesSession.Profile.Police)
                {
                    var ability=world.player.GetComponent<SurvivorAbilities>();while(ability.State.Remaining(Time.timeAsDouble)>0)yield return null;Click(true);yield return Wait(.2f);Check(ability.TryActivate()&&ability.Aiming,"Police shoulder aiming remains available");yield return Wait(.1f);
                    Check(!world.IsHealing&&!world.State.HealingUsed,"aiming cancels treatment without healing or consuming");Click(false);ability.TryActivate();yield return Wait(.15f);
                }
                yield return HoldHeal();Check(world.combat.State.Captures==0,"first-hit treatment grants one recovered hit without adding captures");
                if(profile==LocalSeriesSession.Profile.YoungBoy)
                {
                    yield return CaptureDay();Check(Pickup(MansionPuzzleState.Item.Hammer).gameObject.activeSelf&&Pickup(MansionPuzzleState.Item.Hammer).transform.position==dropped&&world.State.HealingUsed,"dropped item and consumed medicine persist across the next day");
                }
            }
            if(profile==LocalSeriesSession.Profile.Police)yield return Traps();
            world.combat.State.FinishEscape();yield return Wait(.15f);Check(session.State.Current==SeriesState.Phase.RoundResult,"existing series records survivor fixture result once");
            if(profile!=LocalSeriesSession.Profile.Police)Check(session.Advance()&&session.Advance()&&session.State.Current==SeriesState.Phase.PreparingRound,"existing role exchange/decisive draw prepares next profile");
        }
        Check(session.Advance()&&session.State.Current==SeriesState.Phase.FinalResult&&session.NewMatch()&&session.Advance()&&session.Advance()&&session.Advance(),"series restarts through existing authority");world=session.Puzzles;yield return Wait(3.4f);
        Check(!world.State.HealingUsed&&world.State.Count==0&&world.Pickups.Count(p=>p.item==MansionPuzzleState.Item.Healing&&p.gameObject.activeSelf)==1,"new series has exactly one new unconsumed medical item");Check(errors==0,"no runtime errors during medical and placement checks");
    }
    static IEnumerator Traps()
    {
        var monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var body=monster.GetComponent<Rigidbody>();var capsule=monster.GetComponent<CapsuleCollider>();var ability=monster.GetComponent<MonsterAbilities>();session.Observe(3-session.State.SurvivorPlayer);
        testFloor=GameObject.CreatePrimitive(PrimitiveType.Cube);testFloor.name="Runtime medical placement check floor";testFloor.transform.position=new Vector3(0,-.1f,1000);testFloor.transform.localScale=new Vector3(12,.2f,12);
        body.position=new Vector3(0,capsule.height/2-capsule.center.y+.04f,1000);body.linearVelocity=Vector3.zero;monster.GetComponentInChildren<Animator>().transform.rotation=Quaternion.identity;
        obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.transform.position=new Vector3(0,.45f,1001.4f);obstacle.transform.localScale=new Vector3(.5f,.9f,.4f);Physics.SyncTransforms();yield return Wait(.15f);
        Check(!ability.TryPlaceTrap()&&ability.PlacementFailureMessage.Contains("obstáculo")&&ability.TrapRemaining==0&&ability.ActiveTraps==0,"obstacle rejection explains failure without cooldown or trap loss");yield return Wait(.15f);
        Check(MansionRoundUI.Instance.DisplayedMonsterNotice==ability.PlacementFailureMessage,"actual monster HUD displays placement failure");yield return CaptureView("TrapBlockedNotice");
        obstacle.transform.position=new Vector3(0,.6f,1000.7f);obstacle.transform.localScale=new Vector3(2,1.2f,.06f);Physics.SyncTransforms();
        Check(!ability.TryPlaceTrap()&&ability.PlacementFailureMessage.Contains("obstáculo"),"thin obstacle between monster and target cannot be skipped");
        UnityEngine.Object.DestroyImmediate(obstacle);obstacle=null;Physics.SyncTransforms();
        Check(ability.TryPlaceTrap()&&ability.IsTrapPlacing&&ability.PlacementFailureMessage=="","clear surface still begins placement and clears stale failure");yield return Wait(1.8f);
        Check(ability.ActiveTraps==1&&ability.TrapRemaining>0,"valid trap completes with existing timing/cooldown");
        session.Observe(session.State.SurvivorPlayer);yield return Wait(.1f);
    }
    static IEnumerator CaptureView(string name)
    {
        var ui=MansionRoundUI.Instance;var canvas=ui.GetComponentInChildren<Canvas>();var camera=Camera.main;
        var original=camera.targetTexture;var mode=canvas.renderMode;var worldCamera=canvas.worldCamera;float scale=Time.timeScale;Time.timeScale=0;
        try
        {
            foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)})
            {
                var rt=new RenderTexture(size.x,size.y,24);var active=RenderTexture.active;
                try
                {
                    camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.001f;
                    yield return null;Canvas.ForceUpdateCanvases();camera.Render();
                    var labels=canvas.GetComponentsInChildren<TMPro.TMP_Text>().Where(t=>t.gameObject.activeInHierarchy).ToArray();foreach(var label in labels)label.ForceMeshUpdate();
                    Check(labels.All(t=>!t.isTextOverflowing),name+" text fits "+size);
                    Check(labels.All(t=>{var corners=new Vector3[4];t.rectTransform.GetWorldCorners(corners);return corners.All(c=>{var q=RectTransformUtility.WorldToScreenPoint(camera,c);return q.x>=-1&&q.y>=-1&&q.x<=size.x+1&&q.y<=size.y+1;});}),name+" HUD stays in viewport "+size);
                    if(size.x==1920)
                    {
                        RenderTexture.active=rt;var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();File.WriteAllBytes("Logs/Healing/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);
                    }
                }
                finally{RenderTexture.active=active;camera.targetTexture=original;rt.Release();UnityEngine.Object.Destroy(rt);}
            }
        }
        finally{canvas.renderMode=mode;canvas.worldCamera=worldCamera;camera.targetTexture=original;Time.timeScale=scale;}
    }
    static void Tick(){try{if(stack.Count==0){Finish();return;}var it=stack.Peek();if(!it.MoveNext())stack.Pop();else if(it.Current is IEnumerator nested)stack.Push(nested);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void Finish(){File.WriteAllText("Logs/Healing/Checks.txt",report.ToString());Debug.Log(report);Cleanup();EditorApplication.isPlaying=false;}
    static void Cleanup(){EditorApplication.update-=Tick;Application.logMessageReceived-=Log;stack.Clear();if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);mouse=null;keyboard=null;if(obstacle!=null)UnityEngine.Object.DestroyImmediate(obstacle);if(testFloor!=null)UnityEngine.Object.DestroyImmediate(testFloor);obstacle=testFloor=null;}
}
