using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class MansionRoundChecks
{
    private const string Pending="MansionRoundChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly System.Text.StringBuilder report=new();
    private static string captureRun;
    private static Keyboard portalKeys;
    private static LocalSeriesSession session;
    private static MansionPuzzleWorld world;
    private static readonly string[] screens={"1280x720","1920x1080","2560x1440","3440x1440"};
    static MansionRoundChecks()
    {
        EditorApplication.playModeStateChanged+=mode=>
        {
            if(mode==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false)) { SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin; }
            if(mode==PlayModeStateChange.ExitingPlayMode)EditorApplication.update-=Tick;
        };
    }
    [MenuItem("Tools/Local Match/7 Run Mansion Days Inventory and UI Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save scene work before tests.");
        EditorSceneManager.OpenScene("Assets/Scenes/MansionEscapeScene.unity");SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    [MenuItem("Tools/Cemetery/17 Run Complete Local Game Checks")]
    public static void RunCemetery()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount).Any(i=>SceneManager.GetSceneAt(i).isDirty))throw new InvalidOperationException("Save before tests");
        EditorSceneManager.OpenScene(GameMaps.Path(1));SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    private static string ReportPath=>GameMaps.Cemetery?"Logs/TwoMaps/CemeteryLocalChecks.txt":"Logs/MansionRoundChecks.txt";
    private static void Check(bool condition,string label)
    {
        report.AppendLine((condition?"PASS ":"FAIL ")+label);File.WriteAllText(ReportPath,report.ToString());
        if(!condition)throw new InvalidOperationException(label);
    }
    private static IEnumerator Wait(float seconds) { double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null; }
    private static void Begin(){captureRun=DateTime.UtcNow.ToString("yyyyMMdd-HHmmssfff");EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();report.Clear();stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;}
    private static MansionPuzzleTarget Item(MansionPuzzleState.Item item)=>world.Pickups.Single(p=>p.item==item);
    private static MansionPuzzleTarget Mechanism(MansionPuzzleTarget.Kind kind,int route=0)=>world.mechanisms.Single(m=>m.kind==kind && m.index==route);
    private static IEnumerator Approach(MansionPuzzleTarget target)
    {
        var point=world.points.FirstOrDefault(p=>p.Occupant==target);
        var approach=point!=null?point.approach:target.approach!=null?target.approach:target.transform.parent.GetComponent<MansionPuzzleTarget>()?.approach;
        Vector3 floor=approach!=null?approach.position:target.transform.position;
        if(approach==null)
        {
            var hits=Physics.RaycastAll(floor+Vector3.up*.4f,Vector3.down,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Where(h=>!MansionWalkability.Actor(h.collider)).OrderByDescending(h=>h.point.y).ToArray();
            if(hits.Length>0)floor=hits[0].point;
        }
        var rb=world.player.GetComponent<Rigidbody>();var capsule=world.player.GetComponent<CapsuleCollider>();
        rb.position=floor+Vector3.up*(capsule.height/2-capsule.center.y+.06f);rb.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.15f);
        if(!world.Reach(target)&&approach==null)
        {
            report.AppendLine("Dropped-item fixture needs a standing approach beside the item, not on its XZ: "+target.label+" item="+target.Point+" body="+rb.position);
            for(int n=0;n<8&&!world.Reach(target);n++)
            {
                float angle=n*Mathf.PI/4;var candidate=floor+new Vector3(Mathf.Sin(angle)*.75f,0,Mathf.Cos(angle)*.75f);
                if(!MonsterDestination.TryPosition(candidate,capsule,out var position))continue;
                rb.position=position;rb.transform.position=position;rb.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.15f);
            }
        }
        Check(world.Reach(target),"physical approach "+target.label);
    }
    private static IEnumerator Use(MansionPuzzleTarget target)
    { yield return Approach(target);Check(world.TryUse(target),"use "+target.label);yield return Wait(target.kind==MansionPuzzleTarget.Kind.Safe?target.GetComponent<MansionSafePresentation>()?.duration+.05f??.05f:.05f); }
    private static IEnumerator Capture()
    {
        var rb=world.player.GetComponent<Rigidbody>();var monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var mb=monster.GetComponent<Rigidbody>();
        for(int hit=0;hit<2;hit++)
        {
            bool placed=false;
            foreach(var direction in new[]{Vector3.forward,Vector3.back,Vector3.right,Vector3.left})
            {
                var capsule=world.player.GetComponent<CapsuleCollider>();var floor=rb.position+capsule.center-Vector3.up*capsule.height/2;
                if(!MonsterDestination.TryPosition(floor+direction*1.3f,monster.GetComponent<CapsuleCollider>(),out var position))continue;
                mb.position=position;mb.linearVelocity=Vector3.zero;placed=true;break;
            }
            Check(placed,"safe monster test attack placement");Physics.SyncTransforms();yield return Wait(.12f);
            int count=world.combat.State.HitsToday;int captures=world.combat.State.Captures;
            world.combat.TryAttack(false);
            Check(world.combat.State.HitsToday>count || world.combat.State.Captures>captures,"actual unblocked combat hit");
            if(hit==1 && world.combat.State.Transitioning)
            {
                Check(!world.combat.CanSurvivorAct && world.combat.State.PresentedDay==world.combat.State.Captures+1,"capture ceremony blocks gameplay and presents next actual day");
                if(session.State.Round==1 && world.combat.State.Day==1)
                {
                    yield return Wait(world.player.GetComponent<SurvivorAbilities>().AnimationSet.death.length*.75f);
                    Check(!world.combat.State.ShowingDayCard(Time.timeAsDouble)&&world.player.GetComponent<SurvivorAbilityPresentation>().Captured,"mansion exposes death animation before next day card");
                    yield return CaptureUI("CaptureDeath");
                }
                Time.timeScale=0;
                typeof(LocalCombatState).GetField("_resumeAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(world.combat.State,Time.timeAsDouble+.7);
                yield return CaptureUI("Day"+world.combat.State.PresentedDay);Time.timeScale=1;
            }
            if(hit==1 && world.combat.State.Winner==LocalCombatState.Result.Monster)
            {
                yield return Wait(.08f);
                Check(!world.combat.State.CanAct&&world.combat.State.CaptureVisualRemaining(Time.timeAsDouble)>0&&!GameObject.Find("Outcome artwork"),"final capture records winner but exposes death before result card");
            }
            yield return Wait(Mathf.Max(1.4f,(float)world.combat.State.CaptureVisualRemaining(Time.timeAsDouble)+.15f));
        }
        if(world.combat.State.CanAct)
        {
            var abilities=world.player.GetComponent<SurvivorAbilities>();var monsterAbilities=monster.GetComponent<MonsterAbilities>();
            Check(abilities.State.Remaining(Time.timeAsDouble)>8&&monsterAbilities.PortalRemaining>8&&monsterAbilities.TrapRemaining>8,"next day imposes shared ten-second ability start wait");
            Check(!abilities.TryActivate()&&!monsterAbilities.TryPortal(2)&&!monsterAbilities.TryPlaceTrap(),"next day blocks survivor, portal and trap before start cooldown expires");
        }
    }
    private static IEnumerator Suite()
    {
        foreach(string name in new[]{"Dia1","Dia2","Dia3","FallasteMonstruo","SupervivienteMuerto","MoristeSuperviviente","EscapasteSuperviviente"})
        {
            string path="Assets/Images/Processed/Round/"+name+".png";var texture=new Texture2D(2,2);
            texture.LoadImage(File.ReadAllBytes(path));var pixels=texture.GetPixels32();
            var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            Check(pixels.Any(p=>p.a==0)&&pixels.Any(p=>p.a>=250)&&importer.textureType==TextureImporterType.Sprite&&importer.alphaIsTransparency,"real alpha (transparent and near-opaque) and Sprite import "+name);
            UnityEngine.Object.Destroy(texture);
        }
        var dayRules=new LocalCombatState();dayRules.PresentFirstDay(100);
        Check(!dayRules.CanAct && dayRules.PresentedDay==1 && !dayRules.Advance(102.99) && dayRules.Advance(103) && dayRules.Day==1,"one authority deadline presents Day 1 without incrementing day");
        dayRules.TryAttack(104,true);dayRules.TryAttack(105.3,true);
        Check(dayRules.PresentedDay==2 && !dayRules.ShowingDayCard(106.49) && dayRules.ShowingDayCard(106.51) && !dayRules.Advance(109.49) && dayRules.Advance(109.5) && dayRules.Day==2,"capture pause and three-second card share one authority deadline");
        var rules=new MansionPuzzleState("1234");
        Check(rules.Collect(MansionPuzzleState.Item.Key1)&&rules.OpenSafe(0)&&!rules.Has(MansionPuzzleState.Item.Key1),"safe 1 consumes key 1");
        Check(rules.Collect(MansionPuzzleState.Item.Key2)&&rules.OpenSafe(1)&&!rules.Has(MansionPuzzleState.Item.Key2),"safe 2 consumes key 2");
        rules.Collect(MansionPuzzleState.Item.Key3);rules.Collect(MansionPuzzleState.Item.Hammer);rules.Collect(MansionPuzzleState.Item.Fuse);
        Check(rules.Count==3&&!rules.Collect(MansionPuzzleState.Item.CodeNote),"exact capacity three rejects fourth direct collection");
        Check(rules.InsertFuse()&&rules.Collect(MansionPuzzleState.Item.CodeNote)&&rules.Count==3,"consumed fuse frees one slot");
        for(int r=0;r<2;r++)Check(rules.SubmitCode(r,"1234")&&rules.BreakBoards(r)&&rules.OpenDoor(r)&&rules.Has(MansionPuzzleState.Item.Key3),"independent route with nonconsumed final key "+r);
        Check(MansionRoundUI.OutcomeIndex(SeriesState.Role.Monster,false)==0&&MansionRoundUI.OutcomeIndex(SeriesState.Role.Monster,true)==1
            &&MansionRoundUI.OutcomeIndex(SeriesState.Role.Survivor,false)==2&&MansionRoundUI.OutcomeIndex(SeriesState.Role.Survivor,true)==3,"four role-correct outcome mappings");
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();session.Advance();session.Advance();session.Advance();world=session.Puzzles;
        Check(world!=null &&world.Ready,"real mansion initializes with all item and mechanism validations");
        Check(world.combat.State.Day==1&&world.combat.State.Transitioning&&!world.combat.CanSurvivorAct,"Day 1 ceremony uses combat deadline and blocks gameplay");
        // A separate mid-ceremony render fixture freezes the existing authority deadline, not a second game timer.
        Time.timeScale=0;
        typeof(LocalCombatState).GetField("_resumeAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(world.combat.State,Time.timeAsDouble+.7);
        yield return CaptureUI("Day1");Time.timeScale=1;yield return Wait(1.3f);session.Observe(session.State.SurvivorPlayer);
        var startMonster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var startSkills=startMonster.GetComponent<MonsterAbilities>();
        Check(Mathf.Abs(startMonster.WalkSpeed-4f)<.001f&&Mathf.Abs(startMonster.RunSpeed-6f)<.001f,"monster original walk/run bases restored without changing survivor speed");
        Check(world.player.GetComponent<SurvivorAbilities>().State.Remaining(Time.timeAsDouble)>8&&startSkills.PortalRemaining>8&&startSkills.TrapRemaining>8,"Day 1 ability wait starts after card instead of being consumed by it");
        Check(world.player.GetComponent<Rigidbody>().position.y>(GameMaps.Cemetery?4:6),"survivor begins in validated upper room");
        var anchors=session.RoundInstance.GetComponentInChildren<RoundDaySpawns>();Check(anchors.survivorPoints.Length>=2,"dedicated upper floor actor anchors exist");
        world.player.GetComponent<Rigidbody>().position=session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>().position;
        Physics.SyncTransforms();Check(anchors.Place() && world.player.GetComponent<Rigidbody>().position.y>(GameMaps.Cemetery?4:6),"atomic daily respawn vacates monster origin safely");
        yield return CaptureUI("SurvivorHUD");
        yield return Use(Item(MansionPuzzleState.Item.Hammer));yield return Use(Item(MansionPuzzleState.Item.Fuse));yield return Use(Item(MansionPuzzleState.Item.CodeNote));
        var key=Item(MansionPuzzleState.Item.Key1);yield return Approach(key);
        Check(!world.TryUse(key)&&world.ReplacementTarget==key&&world.State.Count==3&&key.gameObject.activeSelf,"fourth pickup opens replacement without mutating inventory or target");
        session.Observe(3-session.State.SurvivorPlayer);
        Check(world.ReplacementTarget==null && !world.player.GetComponent<SurvivorInput>().enabled && world.State.Count==3 && key.gameObject.activeSelf,"ownership change cancels replacement without item loss or leaked survivor input");
        session.Observe(session.State.SurvivorPlayer);yield return Wait(.1f);world.TryUse(key);yield return null;
        yield return CaptureUI("Replace");
        var at=world.player.GetComponent<Rigidbody>().position;
        var choose=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Martillo");choose.onClick.Invoke();
        var confirmButton=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="CONFIRMAR");
        Check(confirmButton.interactable&&world.State.Slot(0)==MansionPuzzleState.Item.Hammer,"choosing a replacement does not exchange before confirmation");
        confirmButton.onClick.Invoke();
        Check(world.State.Slot(0)==MansionPuzzleState.Item.Key1,"actual confirm button replaces chosen first slot atomically");
        var hammer=Item(MansionPuzzleState.Item.Hammer);Check(hammer.gameObject.activeSelf&&Mathf.Abs(hammer.transform.position.x-at.x)<.01f&&Mathf.Abs(hammer.transform.position.z-at.z)<.01f,"old object on exact exchange XZ, physically present");
        Check(!world.TryUse(hammer)&&world.ReplacementTarget==hammer,"dropped hammer can be requested again");
        var blocker=GameObject.CreatePrimitive(PrimitiveType.Cube);blocker.name="Unsafe exchange test fixture";blocker.GetComponent<Collider>().isTrigger=true;blocker.transform.position=at-Vector3.up*.8f;blocker.transform.localScale=Vector3.one*.5f;Physics.SyncTransforms();
        Check(!world.ConfirmReplacement(1)&&world.State.Has(MansionPuzzleState.Item.Fuse)&&hammer.gameObject.activeSelf&&!Item(MansionPuzzleState.Item.Fuse).gameObject.activeSelf,"unsafe swap preserves both items and cancels transaction");
        UnityEngine.Object.Destroy(blocker);yield return Wait(.1f);
        world.TryUse(hammer);Check(world.ConfirmReplacement(1)&&world.State.Has(MansionPuzzleState.Item.Hammer),"dropped item recovered with a safe second exchange");
        var fuse=Item(MansionPuzzleState.Item.Fuse);Vector3 drop=fuse.transform.position;string layout=world.Layout;
        yield return Capture();Check(world.combat.State.Day==2&&world.combat.State.Captures==1&&fuse.transform.position==drop&&fuse.gameObject.activeSelf&&world.Layout==layout,"Day 2 retains inventory, dropped pose and original item layout");
        yield return Capture();Check(world.combat.State.Day==3&&world.combat.State.Captures==2&&fuse.transform.position==drop&&world.State.Has(MansionPuzzleState.Item.CodeNote),"Day 3 retains dropped pose and inventory");
        yield return Use(Mechanism(MansionPuzzleTarget.Kind.Safe));yield return Use(Item(MansionPuzzleState.Item.Key2));yield return Use(Mechanism(MansionPuzzleTarget.Kind.Safe,1));yield return Use(Item(MansionPuzzleState.Item.Key3));
        Check(world.State.Count==3&&!world.State.Has(MansionPuzzleState.Item.Key1)&&!world.State.Has(MansionPuzzleState.Item.Key2),"both safe keys consumed without losing open-safe progression");
        for(int r=0;r<2;r++)yield return Use(Mechanism(MansionPuzzleTarget.Kind.Boards,r));
        yield return Approach(fuse);world.TryUse(fuse);int hammerSlot=Enumerable.Range(0,3).First(i=>world.State.Slot(i)==MansionPuzzleState.Item.Hammer);Check(world.ConfirmReplacement(hammerSlot),"retrieve persistent fuse after using hammer");
        yield return Use(Mechanism(MansionPuzzleTarget.Kind.Generator));
        for(int r=0;r<2;r++)
        {
            yield return Use(Mechanism(MansionPuzzleTarget.Kind.CodeLock,r));
            if(r==0)yield return CaptureUI("Keypad");
            Check(world.SubmitCode(world.State.Code),"correct note code route "+r);yield return Use(Mechanism(MansionPuzzleTarget.Kind.Door,r));
            if(r==0)Check(!world.State.CodeAccepted(1)&&!world.State.DoorOpened(1),"main route does not unlock basement");
            yield return CaptureExitRoom(r);

        }
        yield return Use(Mechanism(MansionPuzzleTarget.Kind.Exit));yield return Wait(.1f);
        Check(session.State.Current==SeriesState.Phase.RoundResult&&session.State.Results.Count==1,"escape result recorded once through existing series authority");
        Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[3],"actual survivor victory sprite");
        yield return CaptureUI("SurvivorVictory");
        UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Ver otro jugador").onClick.Invoke();yield return null;Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[0],"actual monster defeat sprite");yield return CaptureUI("MonsterDefeat");
        var old=world;session.Advance();session.Advance();session.Advance();world=session.Puzzles;yield return Wait(3.3f);
        Check(old==null &&world.State.Count==0&&!world.State.Powered&&!world.State.SafeOpened(0)&&world.Pickups.Length==7,"new round discards dropped world and resets inventory/mechanisms");
        session.Observe(3-session.State.SurvivorPlayer);yield return CaptureUI("MonsterHUD");
        var destinationRect=MansionRoundUI.Instance.transform.Find("Mansion round Canvas/Role HUD/Monster HUD/Portal destinations").GetComponent<RectTransform>();
        Check(destinationRect.anchorMin==new Vector2(1,0)&&destinationRect.anchorMax==new Vector2(1,0)&&destinationRect.anchoredPosition.x<0&&destinationRect.anchoredPosition.y>0,"portal destinations remain anchored bottom right like survivor inventory");

        Canvas.ForceUpdateCanvases();
        var glyphs=MansionRoundUI.Instance.GetComponentsInChildren<PortalZoneGlyph>();
        Check(glyphs.Length==4&&glyphs.All(g=>{var mesh=g.canvasRenderer.GetMesh();return mesh!=null&&mesh.vertexCount>0;}),"four destination silhouettes have submitted visible UI geometry");
        var scoreboard=MansionRoundUI.Instance.transform.Find("Mansion round Canvas/Role HUD/Series scoreboard");
        Check(scoreboard!=null&&scoreboard.GetComponentsInChildren<TMP_Text>().Any(t=>t.text==session.State.Wins(1).ToString())&&scoreboard.GetComponentsInChildren<TMP_Text>().Any(t=>t.text==session.State.Wins(2).ToString()),"ceremonial scoreboard reads actual series wins");
        var portal=session.RoundInstance.GetComponentInChildren<MonsterAbilities>();portalKeys=InputSystem.AddDevice<Keyboard>("Portal UI test keyboard");
        for(int zone=0;zone<4;zone++)
        {
            InputSystem.QueueStateEvent(portalKeys,new KeyboardState((Key)((int)Key.Digit1+zone)));yield return Wait(.12f);
            Check(portal.SelectedZone==zone&&MansionRoundUI.Instance.DisplayedPortalZone==zone,"numeric zone selection updates visual tile "+zone);
            InputSystem.QueueStateEvent(portalKeys,new KeyboardState());yield return Wait(.06f);
        }
        InputSystem.QueueStateEvent(portalKeys,new KeyboardState(Key.Digit3));yield return Wait(.12f);InputSystem.QueueStateEvent(portalKeys,new KeyboardState());yield return Wait(.08f);
        while(portal.PortalRemaining>0)yield return null;
        Check(portal.TryPortal(2),"existing garden portal starts after authorized initial cooldown");yield return Wait(.12f);
        InputSystem.QueueStateEvent(portalKeys,new KeyboardState(Key.Digit4));yield return Wait(.12f);InputSystem.QueueStateEvent(portalKeys,new KeyboardState());
        Check(portal.SelectedZone==3&&portal.PendingPortalZone==2&&MansionRoundUI.Instance.DisplayingPortalCast&&MansionRoundUI.Instance.DisplayedPortalZone==2,"cast highlights actual committed arrival even if next selection changes");
        yield return CaptureUI("PortalCast");yield return Wait(1.2f);
        Check(!portal.IsPortalCasting&&portal.PortalRemaining>0&&!MansionRoundUI.Instance.DisplayingPortalCast&&MansionRoundUI.Instance.DisplayedPortalZone==3,"portal arrival resumes selected tile and real cooldown");
        yield return CaptureUI("PortalDestination");InputSystem.RemoveDevice(portalKeys);portalKeys=null;

        for(int i=0;i<3;i++) {yield return Capture();Check(world.combat.State.Day==Math.Min(i+2,3),"no Day 4 after capture "+(i+1));}
        Check(session.State.Current==SeriesState.Phase.RoundResult&&session.State.Results.Count==2,"three captures record one monster victory");
        yield return Wait(.1f);Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[1],"actual monster victory sprite");
        yield return CaptureUI("MonsterVictory");
        UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Ver otro jugador").onClick.Invoke();yield return null;Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[2],"actual survivor defeat sprite");yield return CaptureUI("SurvivorDefeat");
    }
    private static IEnumerator CaptureExitRoom(int route)
    {
        Check(Mechanism(MansionPuzzleTarget.Kind.Door,route).blockers.Length>=2&&Mechanism(MansionPuzzleTarget.Kind.Door,route).blockers.All(g=>!g.activeSelf),"exit "+route+" opened leaf and its explicit lock hardware disappear together");
        var exit=Mechanism(MansionPuzzleTarget.Kind.Exit,route);var outward=Vector3.ProjectOnPlane(exit.Point-exit.approach.position,Vector3.up).normalized;
        var camera=Camera.main;var follow=camera.GetComponent<FollowCamera>();bool enabled=follow.enabled;var position=camera.transform.position;var rotation=camera.transform.rotation;follow.enabled=false;
        Vector3 floor=new Vector3(exit.Point.x,exit.approach.position.y,exit.Point.z);
        camera.transform.position=floor-outward*2.4f+Vector3.Cross(Vector3.up,outward)*.7f+Vector3.up*1.65f;camera.transform.LookAt(floor+outward*2.5f+Vector3.up*1.2f);
        Physics.SyncTransforms();
        foreach(float d in new[]{.5f,2f,4f})
            Check(Physics.Raycast(floor+outward*d+Vector3.up*.3f,Vector3.down,out var support,.5f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&Mathf.Abs(support.point.y-floor.y)<.03f,"exit "+route+" new room continuous physical floor at "+d+"m");
        Check(Physics.Raycast(floor+Vector3.up*1.5f,outward,out var end,GameMaps.Cemetery?UnityEngine.Object.FindAnyObjectByType<CemeteryStructure>().navigationBounds.size.z:6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)&&end.collider.name==(GameMaps.Cemetery?"Antechamber back":"Dark end wall"),"exit "+route+" sightline ends at room wall instead of void");
        yield return CaptureUI(route==0?"AntechamberMain":"AntechamberBasement");camera.transform.SetPositionAndRotation(position,rotation);follow.enabled=enabled;
    }
    private static IEnumerator CaptureUI(string name)
    {
        // Isolated render target. Input buttons remain exercised separately by authority/API checks.
        float oldScale=Time.timeScale;Time.timeScale=0;
        var canvas=MansionRoundUI.Instance.GetComponentInChildren<Canvas>();
        var camera=Camera.main;var originalTarget=camera.targetTexture;
        foreach(var screen in screens)
        {
            var size=screen.Split('x');int w=int.Parse(size[0]),h=int.Parse(size[1]);var rt=new RenderTexture(w,h,24);camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.001f;
            yield return null;Canvas.ForceUpdateCanvases();camera.Render();
            var labels=canvas.GetComponentsInChildren<TMP_Text>().Where(t=>t.gameObject.activeInHierarchy).ToArray();
            foreach(var label in labels)label.ForceMeshUpdate();
            Check(labels.All(t=>!t.isTextOverflowing),name+" text fits "+screen+" "+string.Join(",",labels.Where(t=>t.isTextOverflowing).Select(t=>t.text)));
            Check(labels.All(t=>{var corners=new Vector3[4];t.rectTransform.GetWorldCorners(corners);return corners.All(c=>{var pixel=RectTransformUtility.WorldToScreenPoint(camera,c);return pixel.x>=-1&&pixel.x<=w+1&&pixel.y>=-1&&pixel.y<=h+1;});}),name+" text inside viewport "+screen);
            if(session.State.Current is SeriesState.Phase.RoundResult or SeriesState.Phase.FinalResult)
            {
                var primary=canvas.GetComponentsInChildren<Button>().Single(b=>b.name is "CONTINUAR" or "NUEVA SERIE");
                Check(Mathf.Abs(primary.GetComponent<RectTransform>().anchoredPosition.x)<.01f,name+" primary result action centered "+screen);
                var other=canvas.GetComponentsInChildren<Button>().Single(b=>b.name=="Ver otro jugador");
                Check(Mathf.Abs(other.GetComponent<RectTransform>().anchoredPosition.x)<.01f&&other.GetComponent<RectTransform>().anchoredPosition.y<primary.GetComponent<RectTransform>().anchoredPosition.y-55,"Training secondary action below primary "+screen);
                if(session.State.Winner!=0)Check(GameObject.Find("Series winner").GetComponent<TMP_Text>().text=="GANADOR DE LA SERIE\nJugador "+session.State.Winner,"Correct final training winner identity "+screen);
            }
            Check(Mathf.Abs(canvas.scaleFactor-Mathf.Min(w/1280f,h/720f))<.015f,name+" responsive scaler "+screen);var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
            string path="Docs/UI/Previews/HUDArtFinal-"+name+"-"+screen+".png";
            // Never overwrite a preview that may still be memory-mapped by a viewer.
            if(File.Exists(path))path="Docs/UI/Previews/HUDArtFinal-"+name+"-"+screen+"-"+captureRun+".png";
            if(screen=="1920x1080"&&name is "MonsterVictory" or "SurvivorVictory"){Directory.CreateDirectory("Logs/UIPolish");File.WriteAllBytes("Logs/UIPolish/Training-"+name+".png",image.EncodeToPNG());}
            if(GameplayVerificationMedia.SaveScreenshots){Directory.CreateDirectory("Docs/UI/Previews");File.WriteAllBytes(path,image.EncodeToPNG());}
            RenderTexture.active=previous;UnityEngine.Object.Destroy(image);camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);
        }
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;camera.targetTexture=originalTarget;Time.timeScale=oldScale;
    }
    private static void Tick()
    {
        try {if(stack.Count==0){Finish();return;}var e=stack.Peek();if(!e.MoveNext())stack.Pop();else if(e.Current is IEnumerator nested)stack.Push(nested);}
        catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText(ReportPath,report.ToString());Finish();}
    }
    private static void Finish(){if(portalKeys!=null&&portalKeys.added)InputSystem.RemoveDevice(portalKeys);portalKeys=null;Time.timeScale=1;EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
}
