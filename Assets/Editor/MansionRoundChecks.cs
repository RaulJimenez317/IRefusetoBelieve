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

[InitializeOnLoad]
public static class MansionRoundChecks
{
    private const string Pending="MansionRoundChecks.Pending";
    private static readonly Stack<IEnumerator> stack=new();
    private static readonly System.Text.StringBuilder report=new();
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
    private static void Check(bool condition,string label)
    {
        report.AppendLine((condition?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/MansionRoundChecks.txt",report.ToString());
        if(!condition)throw new InvalidOperationException(label);
    }
    private static IEnumerator Wait(float seconds) { double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null; }
    private static void Begin(){report.Clear();stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;}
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
        Check(world.Reach(target),"physical approach "+target.label);
    }
    private static IEnumerator Use(MansionPuzzleTarget target)
    { yield return Approach(target);Check(world.TryUse(target),"use "+target.label);yield return Wait(.05f); }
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
                Time.timeScale=0;
                typeof(LocalCombatState).GetField("_resumeAt",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).SetValue(world.combat.State,Time.timeAsDouble+.7);
                yield return CaptureUI("Day"+world.combat.State.PresentedDay);Time.timeScale=1;
            }
            yield return Wait(1.4f);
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
        Check(!dayRules.CanAct && dayRules.PresentedDay==1 && !dayRules.Advance(100.99) && dayRules.Advance(101) && dayRules.Day==1,"one authority deadline presents Day 1 without incrementing day");
        dayRules.TryAttack(102,true);dayRules.TryAttack(103.3,true);
        Check(dayRules.PresentedDay==2 && !dayRules.Advance(104.29) && dayRules.Advance(104.3) && dayRules.Day==2,"capture retains the original one-second authority deadline");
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
        Check(world.player.GetComponent<Rigidbody>().position.y>6,"survivor begins in validated upper room");
        var anchors=session.RoundInstance.GetComponentInChildren<RoundDaySpawns>();Check(anchors.survivorPoints.Length>=2,"dedicated upper floor actor anchors exist");
        world.player.GetComponent<Rigidbody>().position=session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>().position;
        Physics.SyncTransforms();Check(anchors.Place() && world.player.GetComponent<Rigidbody>().position.y>6,"atomic daily respawn vacates monster origin safely");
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
        }
        yield return Use(Mechanism(MansionPuzzleTarget.Kind.Exit));yield return Wait(.1f);
        Check(session.State.Current==SeriesState.Phase.RoundResult&&session.State.Results.Count==1,"escape result recorded once through existing series authority");
        Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[3],"actual survivor victory sprite");
        yield return CaptureUI("SurvivorVictory");
        UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Ver otro jugador").onClick.Invoke();yield return null;Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[0],"actual monster defeat sprite");yield return CaptureUI("MonsterDefeat");
        var old=world;session.Advance();session.Advance();session.Advance();world=session.Puzzles;yield return Wait(1.3f);
        Check(old==null &&world.State.Count==0&&!world.State.Powered&&!world.State.SafeOpened(0)&&world.Pickups.Length==6,"new round discards dropped world and resets inventory/mechanisms");
        session.Observe(3-session.State.SurvivorPlayer);yield return CaptureUI("MonsterHUD");
        for(int i=0;i<3;i++) {yield return Capture();Check(world.combat.State.Day==Math.Min(i+2,3),"no Day 4 after capture "+(i+1));}
        Check(session.State.Current==SeriesState.Phase.RoundResult&&session.State.Results.Count==2,"three captures record one monster victory");
        yield return Wait(.1f);Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[1],"actual monster victory sprite");
        yield return CaptureUI("MonsterVictory");
        UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Ver otro jugador").onClick.Invoke();yield return null;Check(GameObject.Find("Outcome artwork").GetComponent<Image>().sprite==MansionRoundUI.Instance.theme.outcomes[2],"actual survivor defeat sprite");yield return CaptureUI("SurvivorDefeat");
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
            Check(Mathf.Abs(canvas.scaleFactor-Mathf.Min(w/1280f,h/720f))<.015f,name+" responsive scaler "+screen);var previous=RenderTexture.active;RenderTexture.active=rt;
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,w,h),0,0);image.Apply();
            File.WriteAllBytes("Docs/UI/Previews/Round-"+name+"-"+screen+".png",image.EncodeToPNG());
            RenderTexture.active=previous;UnityEngine.Object.Destroy(image);camera.targetTexture=null;rt.Release();UnityEngine.Object.Destroy(rt);
        }
        canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.worldCamera=null;camera.targetTexture=originalTarget;Time.timeScale=oldScale;
    }
    private static void Tick()
    {
        try {if(stack.Count==0){Finish();return;}var e=stack.Peek();if(!e.MoveNext())stack.Pop();else if(e.Current is IEnumerator nested)stack.Push(nested);}
        catch(Exception e){report.AppendLine("FAIL "+e);File.WriteAllText("Logs/MansionRoundChecks.txt",report.ToString());Finish();}
    }
    private static void Finish(){Time.timeScale=1;EditorApplication.update-=Tick;EditorApplication.isPlaying=false;}
}
