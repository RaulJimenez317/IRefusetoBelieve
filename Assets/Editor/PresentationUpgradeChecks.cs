using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using TMPro;

[InitializeOnLoad]
public static class PresentationUpgradeChecks
{
    const string Pending="PresentationUpgradeChecks.Pending";
    static readonly StringBuilder report=new();static readonly Stack<IEnumerator> stack=new();
    static LocalSeriesSession session;static MansionPuzzleWorld world;static GameObject floor,wall,speaker;static Mouse mouse;static Keyboard keyboard;
    static AudioClip probe;static int errors;static float originalVolume,originalLook;static bool hadVolume,hadLook;
    static PresentationUpgradeChecks()
    {EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool(Pending,false)){SessionState.SetBool(Pending,false);EditorApplication.delayCall+=Begin;}if(s==PlayModeStateChange.ExitingPlayMode)Cleanup();};AssemblyReloadEvents.beforeAssemblyReload+=Cleanup;}
    [MenuItem("Tools/Presentation Upgrade/4 Run Integrated Checks")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Save scene work and exit Play first");
        Directory.CreateDirectory("Logs/PresentationUpgrade");report.Clear();report.AppendLine("Automated actual local rounds, virtual controls and isolated physical fixtures; not human headphone evaluation or online testing.");
        ResourcesCheck();SessionState.SetString(Pending+".Report",report.ToString());EditorSceneManager.OpenScene(MansionEscapeSetup.ScenePath);SessionState.SetBool(Pending,true);EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string label){report.AppendLine((ok?"PASS ":"FAIL ")+label);File.WriteAllText("Logs/PresentationUpgrade/Checks.txt",report.ToString());if(!ok)throw new InvalidOperationException(label);}
    static void ResourcesCheck()
    {
        var library=Resources.Load<GameAudioLibrary>("GameAudio");Check(library!=null&&library.sounds.Length==Enum.GetValues(typeof(GameSound)).Length,"all thirty actual Music files have explicit semantic mappings");
        foreach(var sound in library.sounds)
        {
            Check(sound.clip!=null,"real audio reference "+sound.cue);
            var importer=(AudioImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sound.clip));
            Check(importer.forceToMono==sound.spatial,"mono spatial / stereo presentation import "+sound.cue);
            if(sound.clip.length>30)Check(importer.defaultSampleSettings.loadType==AudioClipLoadType.Streaming,"long resource streams "+sound.cue);
            if(sound.cue is GameSound.SurvivorSteps or GameSound.MonsterSteps)Check(sound.steps.Length>1&&sound.steps.All(p=>p.start>=0&&p.duration>0&&p.start+p.duration<=sound.clip.length+.01f),"actual isolated footfall regions "+sound.cue);
        }
        Check(library.Get(GameSound.UI).volume<=.12f,"button click mix is reduced");
        Check(library.Get(GameSound.RoleMusic).startOffset>=2&&library.Get(GameSound.Portal).startOffset>=.9f,"measured low-level introductions are skipped without editing MP3s");
        foreach(var cue in new[]{GameSound.Ambient1,GameSound.Ambient2}){var e=library.Get(cue);Check(e.excerpts!=null&&e.excerpts.Length>=2&&e.excerpts.All(p=>p.start>=0&&p.start+p.duration<=e.clip.length+.01f),"audible bounded ambience excerpts "+cue);}
        var art=Resources.Load<PauseMenuTheme>("PauseMenu");Check(art!=null&&art.normal.Length==3&&art.hover.Length==3&&art.normal.All(s=>s!=null)&&art.hover.All(s=>s!=null),"pause reuses real normal/hover sprite pairs");
        foreach(var sprite in new[]{art.normal[0],art.hover[0]})
        {
            var t=new Texture2D(2,2);t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(sprite)));var c=t.GetPixels32();Check(t.width==880&&t.height==540&&c.Any(x=>x.a==0)&&c.Any(x=>x.a>220),"aligned genuine RGBA CONTINUAR "+sprite.name);UnityEngine.Object.DestroyImmediate(t);
        }
        var medicine=Resources.Load<HealingPickupDefinition>("HealingPickup");Check(AssetDatabase.GetAssetPath(medicine.icon)=="Assets/Images/UI/Icons/IconoCuracion.png"&&File.Exists("Assets/Images/UI/Icons/IconoCuracion.svg"),"medical inventory icon uses approved editable ceremonial plate style");
    }
    static void Begin()
    {
        report.Clear();report.Append(SessionState.GetString(Pending+".Report",""));errors=0;Application.logMessageReceived+=Log;
        originalVolume=LocalGamePreferences.Volume;originalLook=LocalGamePreferences.LookMultiplier;hadVolume=PlayerPrefs.HasKey("irtb.volume");hadLook=PlayerPrefs.HasKey("irtb.look");
        keyboard=InputSystem.AddDevice<Keyboard>("PresentationCheckKeyboard");mouse=InputSystem.AddDevice<Mouse>("PresentationCheckMouse");
        session=UnityEngine.Object.FindAnyObjectByType<LocalSeriesSession>();stack.Clear();stack.Push(Suite());EditorApplication.update+=Tick;
        EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
    }
    static void Log(string message,string trace,LogType type){if(type is LogType.Error or LogType.Exception or LogType.Assert)errors++;}
    static IEnumerator Wait(float seconds){double end=Time.timeAsDouble+seconds;while(Time.timeAsDouble<end)yield return null;}
    static void Keys(params Key[] keys)=>InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
    static IEnumerator Press(Key key){Keys(key);yield return Wait(.08f);Keys();yield return Wait(.08f);}
    static void Click(bool held)=>InputSystem.QueueStateEvent(mouse,new MouseState{position=new Vector2(8,8)}.WithButton(MouseButton.Left,held));
    static void Arena()
    {
        var s=world.player.GetComponent<Rigidbody>();var m=session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>();
        var sc=s.GetComponent<CapsuleCollider>();var mc=m.GetComponent<CapsuleCollider>();s.position=new Vector3(0,sc.height*.5f-sc.center.y+.04f,1000);m.position=new Vector3(0,mc.height*.5f-mc.center.y+.04f,1001.2f);s.linearVelocity=m.linearVelocity=Vector3.zero;
        var follow=Camera.main.GetComponent<FollowCamera>();follow.enabled=false;Camera.main.transform.SetPositionAndRotation(new Vector3(0,3,995),Quaternion.Euler(15,0,0));Physics.SyncTransforms();
    }
    static IEnumerator Suite()
    {
        Check(session.Advance()&&session.Advance()&&session.Advance(),"new local series enters unchanged playable mansion");world=session.Puzzles;session.Observe(session.State.SurvivorPlayer);yield return Wait(3.5f);
        Check(!GameAudio.MusicPlaying,"active mansion has no continuous background music");Check(UnityEngine.Object.FindObjectsByType<AudioListener>().Count(x=>x.enabled)==1,"exactly one active local listening point");
        var cap=world.player.GetComponent<CapsuleCollider>();var head=world.player.transform.TransformPoint(cap.center+Vector3.up*(cap.height*.5f-.18f));Check(Vector3.Distance(GameAudio.ListenerPosition,head)<.1f,"sound is heard from the observed body, not behind a wall with the camera");
        int ambient=GameAudio.Count(GameSound.Ambient1)+GameAudio.Count(GameSound.Ambient2),vocal=GameAudio.Count(GameSound.MonsterOccasional);
        typeof(GameAudio).GetField("nextAmbient",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(GameAudio.Instance,Time.unscaledTimeAsDouble-.1);
        typeof(GameAudio).GetField("nextMonster",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(GameAudio.Instance,Time.unscaledTimeAsDouble-.1);
        yield return Wait(.3f);Check(GameAudio.Count(GameSound.Ambient1)+GameAudio.Count(GameSound.Ambient2)==ambient+1&&GameAudio.Count(GameSound.MonsterOccasional)==vocal+1,"occasional ambience and monster voice are individual world-positioned events");yield return Wait(.3f);
        Check(GameAudio.Count(GameSound.Ambient1)+GameAudio.Count(GameSound.Ambient2)==ambient+1,"occasional cue does not loop or repeat every frame");
        typeof(GameAudio).GetField("nextAmbient",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(GameAudio.Instance,Time.unscaledTimeAsDouble-.1);yield return Wait(.3f);
        Check(GameAudio.Count(GameSound.Ambient1)>0&&GameAudio.Count(GameSound.Ambient2)>0,"both occasional tracks participate in alternating isolated events");
        foreach(var cue in new[]{GameSound.Ambient1,GameSound.Ambient2})Check(Vector3.Distance(GameAudio.LastPosition(cue),GameAudio.ListenerPosition)<9,"ambient emitter remains within audible local room range "+cue);
        InGameMenu.Instance.Open();yield return Capture(InGameMenu.Instance.MenuCanvas,"InGameMenu");InGameMenu.Instance.Resume();
        floor=GameObject.CreatePrimitive(PrimitiveType.Cube);floor.name="Runtime presentation audit floor";floor.transform.position=new Vector3(0,-.1f,1000);floor.transform.localScale=new Vector3(36,.2f,36);Arena();yield return Wait(.2f);
        yield return Footsteps();yield return Spatial();yield return Melee();yield return Menus();yield return ActionAudio();yield return Puzzles();
        int results=session.State.Results.Count;yield return Wait(.2f);Check(session.State.Results.Count==results,"presentation does not record a second result");
        Check(GameAudio.Count(GameSound.Finish)>0,"real round result triggers finish audio after the outcome");
        Check(session.Advance()&&session.Advance()&&session.Advance(),"next round uses existing role exchange");world=session.Puzzles;session.Observe(session.State.SurvivorPlayer);yield return Wait(3.5f);
        var menu=InGameMenu.Instance;menu.Open();menu.ConfirmLeave();menu.LeaveMatch();yield return Wait(.7f);
        Check(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="MainMenuScene"&&!InGameMenu.BlocksGameplay,"confirmed leave returns to original main menu and releases input gate");
        Check(GameAudio.MusicCue==GameSound.MenuMusic,"main menu music restarts only in the menu");
        var options=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Opciones");int uiClicks=GameAudio.Count(GameSound.UI);
        UnityEngine.EventSystems.ExecuteEvents.Execute(options.gameObject,new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current),UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
        options.Select();yield return Wait(.12f);Check(GameAudio.Count(GameSound.UI)==uiClicks,"main menu hover and keyboard focus are silent");options.onClick.Invoke();yield return Wait(.1f);Check(GameAudio.Count(GameSound.UI)==uiClicks+1,"main menu press plays exactly one quiet click");
        var settings=UnityEngine.Object.FindObjectsByType<Slider>();Check(settings.Length==2,"original main menu opens shared two-setting panel");settings.Single(s=>s.name=="Volumen general").value=.27f;Check(Mathf.Abs(LocalGamePreferences.Volume-.27f)<.01f,"original menu shared volume still updates preferences");
        yield return Press(Key.Escape);Check(UnityEngine.Object.FindObjectsByType<Slider>().Length==0,"original menu Escape still closes Options");
        LocalGamePreferences.SetVolume(originalVolume);LocalGamePreferences.SetLookMultiplier(originalLook);
        UnityEngine.SceneManagement.SceneManager.LoadScene("RoleAssignmentScene");yield return Wait(.6f);
        var ceremony=UnityEngine.Object.FindAnyObjectByType<RoleAssignmentView>();int clicks=GameAudio.Count(GameSound.UI);int bells=GameAudio.Count(GameSound.RoleBell);
        Check(ceremony.ShowAssignment(1),"real role scene starts supplied assignment");yield return Wait(.2f);
        var music=GameAudio.Instance.GetComponent<AudioSource>();Check(GameAudio.MusicCue==GameSound.RoleMusic&&music.isPlaying&&music.time>=3,"actual role roulette plays audible-offset music during animation");
        yield return Wait(2.7f);Check(GameAudio.MusicPlaying&&GameAudio.Count(GameSound.RoleBell)==bells+1,"actual role reveal keeps preparation music and rings once");
        var exchange=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Intercambiar");
        UnityEngine.EventSystems.ExecuteEvents.Execute(exchange.gameObject,new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current),UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);exchange.Select();yield return Wait(.12f);Check(GameAudio.Count(GameSound.UI)==clicks,"role hover and focus are silent");
        exchange.onClick.Invoke();yield return Wait(.1f);Check(GameAudio.Count(GameSound.UI)==clicks+1&&GameAudio.MusicCue==GameSound.RoleMusic,"role exchange press clicks once and keeps ceremony music");yield return Wait(1.1f);Check(GameAudio.MusicPlaying&&ceremony.RevealedSurvivorSeat==2,"exchange ends with correct supplied roles and preparation music");
        int starts=GameAudio.Count(GameSound.RoleMusic);float musicBefore=music.time;
        UnityEngine.SceneManagement.SceneManager.LoadScene("MonsterBriefingScene");yield return Wait(.8f);
        Check(GameAudio.MusicCue==GameSound.RoleMusic&&music.isPlaying&&GameAudio.Count(GameSound.RoleMusic)==starts,"music continues into monster briefing without a restart");
        Check(music.time>musicBefore,"music playback advances while monster reads the role");
        var ready=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="ESTOY LISTO");ready.onClick.Invoke();yield return Wait(.1f);Check(!ready.interactable&&music.isPlaying&&GameAudio.Count(GameSound.RoleMusic)==starts,"monster ready confirmation keeps the same background track");
        UnityEngine.SceneManagement.SceneManager.LoadScene("SurvivorSelectionScene");yield return Wait(.8f);
        Check(GameAudio.MusicCue==GameSound.RoleMusic&&music.isPlaying&&GameAudio.Count(GameSound.RoleMusic)==starts,"music continues into survivor selection without a restart");
        var confirm=UnityEngine.Object.FindObjectsByType<Button>().Single(b=>b.name=="Confirmar selección");confirm.onClick.Invoke();yield return Wait(.1f);Check(UnityEngine.Object.FindAnyObjectByType<SurvivorSelectionView>().IsConfirmed&&music.isPlaying&&GameAudio.Count(GameSound.RoleMusic)==starts,"survivor ready confirmation keeps the same background track");
        UnityEngine.SceneManagement.SceneManager.LoadScene("MansionEscapeScene");yield return Wait(.8f);Check(!GameAudio.MusicPlaying,"preparation music stops on entering the mansion");
        UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenuScene");yield return Wait(.5f);Check(GameAudio.MusicCue==GameSound.MenuMusic,"cancelling preparation restores only main menu music");
        Check(errors==0,"no runtime errors in integrated presentation audit");
    }
    static IEnumerator Footsteps()
    {
        session.RoundInstance.GetComponentInChildren<MonsterMotor>().GetComponent<Rigidbody>().position+=Vector3.right*10;Physics.SyncTransforms();var actor=world.player.GetComponent<CharacterAudio>();int before=actor.StepsPlayed;Keys(Key.W);yield return Wait(.75f);float walk=actor.StepVolume;Check(actor.StepsPlayed>before&&walk>0,"survivor walking emits actual grounded displacement footsteps");
        before=actor.StepsPlayed;Keys(Key.W,Key.LeftShift);yield return Wait(.75f);Check(actor.StepVolume>walk*2&&actor.StepsPlayed>before,"survivor running uses same clip louder and faster (walk="+walk+", run="+actor.StepVolume+", running="+world.player.IsRunning+", steps="+actor.StepsPlayed+" / "+before+")");Keys();yield return Wait(.15f);Check(!actor.Stepping,"stationary survivor stops footsteps");
        session.Observe(3-session.State.SurvivorPlayer);var monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var sound=monster.GetComponent<CharacterAudio>();before=sound.StepsPlayed;Keys(Key.W);yield return Wait(.75f);walk=sound.StepVolume;Check(sound.StepsPlayed>before,"monster grounded walking emits positional footsteps");before=sound.StepsPlayed;Keys(Key.W,Key.LeftShift);yield return Wait(.75f);Check(sound.StepVolume>walk*2&&sound.StepsPlayed>before,"monster running raises level and cadence of same source");Keys();yield return Wait(.15f);Check(!sound.Stepping,"stationary monster stops footsteps");session.Observe(session.State.SurvivorPlayer);Arena();yield return Wait(.2f);
    }
    static IEnumerator Spatial()
    {
        speaker=new GameObject("Runtime directional audio probe");var audio=speaker.AddComponent<AudioSource>();audio.playOnAwake=false;audio.spatialBlend=1;audio.loop=true;audio.rolloffMode=AudioRolloffMode.Logarithmic;audio.minDistance=1;audio.maxDistance=10;var spatial=speaker.AddComponent<SpatialGameSound>();spatial.BaseVolume=.015f;
        probe=AudioClip.Create("Temporary mono panning probe",22050,1,22050,false);var samples=new float[22050];for(int i=0;i<samples.Length;i++)samples[i]=.1f*Mathf.Sin(i*2*Mathf.PI*440/22050);probe.SetData(samples,0);audio.clip=probe;
        speaker.transform.position=GameAudio.ListenerPosition+Camera.main.transform.right*3;audio.Play();yield return Wait(.3f);Check(spatial.OcclusionFactor==1&&spatial.DistanceFactor>0,"unobstructed spatial path remains open");
        var left=new float[1024];var right=new float[1024];AudioListener.GetOutputData(left,0);AudioListener.GetOutputData(right,1);float l=left.Sum(x=>x*x),r=right.Sum(x=>x*x);
        if(l+r>1e-9f)Check(r>l*1.1f,"native audio output is stronger on the right for right-hand emitter");else report.AppendLine("SKIP native stereo output silent/muted on this editor device; headphone direction still requires human review");
        speaker.transform.position=GameAudio.ListenerPosition-Camera.main.transform.right*3;yield return Wait(.3f);AudioListener.GetOutputData(left,0);AudioListener.GetOutputData(right,1);l=left.Sum(x=>x*x);r=right.Sum(x=>x*x);if(l+r>1e-9f)Check(l>r*1.1f,"native audio output follows emitter to the left");
        wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.name="Runtime sound obstruction";wall.transform.position=(GameAudio.ListenerPosition+speaker.transform.position)*.5f;wall.transform.localScale=new Vector3(.3f,4,3);Physics.SyncTransforms();yield return Wait(.3f);Check(spatial.OcclusionFactor<.3f&&speaker.GetComponent<AudioLowPassFilter>().enabled,"wall muffles and attenuates without changing combat physics");
        UnityEngine.Object.DestroyImmediate(wall);wall=null;speaker.transform.position=GameAudio.ListenerPosition+Vector3.right*12;yield return Wait(.3f);Check(spatial.DistanceFactor==0&&audio.volume==0,"sound cannot reveal its source outside configured hearing radius");
        UnityEngine.Object.DestroyImmediate(speaker);speaker=null;UnityEngine.Object.Destroy(probe);probe=null;
        for(int i=0;i<48;i++)GameAudio.Play(GameSound.MonsterAttack,new Vector3(0,1,1100));yield return null;Check(GameAudio.Instance.ActiveVoices<=16,"one-shot voices remain bounded during bursts");
    }
    static IEnumerator Melee()
    {
        Arena();var monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var attack=monster.GetComponent<MonsterAttack>();var animator=monster.GetComponentInChildren<Animator>();
        int requests=attack.Requests,swings=GameAudio.Count(GameSound.MonsterAttack),impacts=GameAudio.Count(GameSound.MacheteHit);animator.speed=.55f;
        Check(attack.TryAttack()&&!attack.TryAttack(),"same-frame duplicate swing request is rejected");Check(GameAudio.Count(GameSound.MonsterAttack)==swings,"raising the arm does not play forward-swing sound early");yield return Wait(.2f);Check(GameAudio.Count(GameSound.MonsterAttack)==swings,"wind-up stays silent until actual forward phase");double end=Time.timeAsDouble+3.3;while(Time.timeAsDouble<end){for(int i=0;i<5;i++)Check(!attack.TryAttack(),"spam request rejected during actual swing");yield return Wait(.05f);}
        Check(attack.Requests==requests+1&&attack.Presenting&&world.combat.State.HitsToday==1,"slow actual animator outlives old wall deadline without a second hit or restart");Check(GameAudio.Count(GameSound.MonsterAttack)==swings+1&&GameAudio.Count(GameSound.MacheteHit)==impacts+1,"one accepted swing and confirmed contact produce one sound each");
        animator.speed=1;double timeout=Time.timeAsDouble+4;while(attack.Presenting&&Time.timeAsDouble<timeout)yield return null;yield return Wait(.15f);
        Check(attack.TryAttack(),"new attack accepted only after full swing and recovery");attack.enabled=false;
        var ability=world.player.GetComponent<SurvivorAbilities>();Check(ability.TryActivate(),"existing Duelist parry activates");int parry=GameAudio.Count(GameSound.Parry),stun=GameAudio.Count(GameSound.Stunned);impacts=GameAudio.Count(GameSound.MacheteHit);yield return Wait(.04f);world.combat.TryAttack(true);yield return Wait(.1f);
        Check(world.combat.State.HitsToday==1&&GameAudio.Count(GameSound.MacheteHit)==impacts&&GameAudio.Count(GameSound.Parry)==parry+1&&GameAudio.Count(GameSound.Stunned)==stun+1,"successful defense has parry/stun but no false impact sound");
        monster.GetComponent<LocalMonsterStatus>().Stun(6);Check(GameAudio.Count(GameSound.Stunned)==stun+1,"repeated stun does not stack vocal cues");yield return Wait(6.1f);attack.enabled=true;
    }
    static IEnumerator Menus()
    {
        Arena();var menu=InGameMenu.Instance;int player=session.ObservedPlayer;yield return Press(Key.F1);Check(!menu.IsOpen&&Cursor.lockState==CursorLockMode.None&&session.ObservedPlayer==player,"F1 releases testing cursor without changing the observed player");yield return Press(Key.F1);Check(Cursor.lockState==CursorLockMode.Locked,"F1 restores captured testing controls");
        yield return Press(Key.Escape);Check(menu.MenuCanvas.GetComponentsInChildren<UIAudioFeedback>().Length==0,"in-game menu has no global button click sounds");Check(menu.IsOpen&&Cursor.visible&&Cursor.lockState==CursorLockMode.None&&Time.timeScale==1,"Escape opens overlay without pausing world time");double before=Time.timeAsDouble;Keys(Key.W,Key.Q,Key.F);var start=world.player.GetComponent<Rigidbody>().position;Click(true);yield return Wait(.25f);Keys();Click(false);yield return Wait(.08f);
        Check(menu.IsOpen&&Time.timeAsDouble>before+.2&&Vector3.Distance(start,world.player.GetComponent<Rigidbody>().position)<.05f,"menu blocks local gameplay while simulation continues");
        menu.MenuCanvas.GetComponentsInChildren<Button>().Single(b=>b.name=="Continuar action").Select();yield return Press(Key.Tab);Check(UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject!=null&&UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject.name=="Opciones action","Tab navigates to menu Options");yield return Press(Key.Enter);Check(menu.OptionsOpen,"keyboard submit opens real Options action");var sliders=menu.MenuCanvas.GetComponentsInChildren<Slider>();sliders.Single(s=>s.name=="Volumen general").value=.31f;sliders.Single(s=>s.name=="Sensibilidad de cámara").value=1.35f;
        Check(Mathf.Abs(LocalGamePreferences.Volume-.31f)<.01f&&Mathf.Abs(AudioListener.volume-.31f)<.01f&&Mathf.Abs(LocalGamePreferences.LookMultiplier-1.35f)<.01f,"pause uses same live settings as main menu");LocalGamePreferences.SetVolume(originalVolume);LocalGamePreferences.SetLookMultiplier(originalLook);
        yield return Press(Key.Escape);Check(menu.IsOpen&&!menu.OptionsOpen,"Escape closes options before dismissing menu");yield return Capture(menu.MenuCanvas,"ValidationOnly");
        menu.ConfirmLeave();yield return Press(Key.Escape);Check(menu.IsOpen,"leave confirmation can be cancelled without abandoning round");
        // The opponent is not paused: this is a confirmed attack through the existing combat authority.
        int count=world.combat.State.Captures;world.combat.TryAttack(false);Check(world.combat.State.Captures==count+1,"survivor remains vulnerable while local menu is open");
        yield return Wait((float)world.combat.State.DayTransitionRemaining(Time.timeAsDouble)+.25f);Check(world.combat.State.Day==2&&!world.combat.State.Wounded&&menu.IsOpen,"day transition continues behind menu with approved Day 2 mobility");
        menu.Resume();yield return Wait(.1f);Check(!menu.IsOpen&&Cursor.lockState==CursorLockMode.Locked,"Continue restores input without freezing or restarting the round");
    }
    static IEnumerator ActionAudio()
    {
        Arena();var monster=session.RoundInstance.GetComponentInChildren<MonsterMotor>();var abilities=monster.GetComponent<MonsterAbilities>();monster.GetComponent<Rigidbody>().position+=Vector3.right*4;monster.GetComponentInChildren<Animator>().transform.rotation=Quaternion.identity;Physics.SyncTransforms();yield return Wait(.15f);
        int placed=GameAudio.Count(GameSound.TrapPlace);Check(abilities.TryPlaceTrap(),"native trap placement remains valid");yield return Wait(1.8f);Check(GameAudio.Count(GameSound.TrapPlace)==placed+1,"trap creation plays metal cue only after accepted placement");
        int portals=GameAudio.Count(GameSound.Portal);var departure=monster.GetComponent<Rigidbody>().worldCenterOfMass;Check(abilities.TryPortal(2),"authored garden destination remains valid");Check(GameAudio.Count(GameSound.Portal)==portals+1&&Vector3.Distance(GameAudio.LastPosition(GameSound.Portal),departure)<.01f,"portal opening immediately emits from actual departure");yield return Wait(1.3f);Check(GameAudio.Count(GameSound.Portal)==portals+1&&Vector3.Distance(monster.GetComponent<Rigidbody>().worldCenterOfMass,departure)>2,"portal teleports successfully with exactly one opening sound");
        Arena();monster.GetComponent<Rigidbody>().position+=Vector3.right*5;Physics.SyncTransforms();
        var prefab=(BearTrap)new SerializedObject(abilities).FindProperty("trapPrefab").objectReferenceValue;int caught=GameAudio.Count(GameSound.TrapCatch);var trap=UnityEngine.Object.Instantiate(prefab,new Vector3(0,.03f,1000),Quaternion.identity,session.RoundInstance.transform);yield return Wait(.1f);
        trap.TryCatch(world.player.gameObject);yield return Wait(.1f);Check(world.player.IsRestrained&&GameAudio.Count(GameSound.TrapCatch)==caught+1,"accepted foot contact produces one trap capture cue");Check(!trap.TryCatch(world.player.gameObject)&&GameAudio.Count(GameSound.TrapCatch)==caught+1,"holding trap contact cannot duplicate sound");placed=GameAudio.Count(GameSound.TrapPlace);Click(true);yield return Wait(5.2f);Click(false);Check(!world.player.IsRestrained&&GameAudio.Count(GameSound.TrapPlace)==placed+1,"successful five-second release plays disarming cue once");
        foreach(var profile in new[]{"YoungBoy","police"})
        {
            SurvivorCharacterSetup.ApplyVisual(world.player.gameObject,profile);Arena();yield return Wait(.2f);var cue=profile=="YoungBoy"?GameSound.YoungHurt:GameSound.PoliceHurt;int hurt=GameAudio.Count(cue);world.combat.TryAttack(false);Check(GameAudio.Count(cue)==hurt+1,"confirmed hit uses own voice "+profile);yield return Wait(Mathf.Max(1.4f,(float)world.combat.State.DayTransitionRemaining(Time.timeAsDouble)+.2f));
        }
        Arena();var ability=world.player.GetComponent<SurvivorAbilities>();int shots=GameAudio.Count(GameSound.Pistol);var bullet=world.player.GetComponent<PistolShotVisual>();int bursts=bullet.Bursts;Check(ability.TryActivate()&&ability.TryFire(),"Police aiming and accepted shot remain functional");Check(GameAudio.Count(GameSound.Pistol)==shots+1&&!ability.TryFire()&&GameAudio.Count(GameSound.Pistol)==shots+1,"shot sounds once, cooldown clicks remain silent");Check(bullet.Bursts==bursts+1&&bullet.Visible&&Vector3.Distance(bullet.LastEnd,ability.LastShotEnd)<.001f,"one cosmetic bullet follows the resolved shot without a second hit query");yield return Wait(.25f);Check(!bullet.Visible&&bullet.GetComponentsInChildren<LineRenderer>().All(l=>!l.enabled),"bullet and muzzle glint disappear promptly");ability.CancelCurrentAction();
        var medical=world.Pickups.Single(p=>p.item==MansionPuzzleState.Item.Healing);yield return Use(medical);Click(true);yield return Wait(.2f);var healing=world.player.GetComponentsInChildren<AudioSource>().Single(s=>s.name=="Healing spatial audio");Check(world.IsHealing&&healing.isPlaying&&healing.spatialBlend==1&&healing.GetComponent<SpatialGameSound>()!=null,"existing healing channel owns one positional sound");InGameMenu.Instance.Open();yield return Wait(.1f);Check(!world.IsHealing&&!healing.isPlaying&&!world.State.HealingUsed,"opening menu cancels treatment without sound leak or consumption");InGameMenu.Instance.Resume();yield return Wait(.1f);Click(false);yield return Wait(.1f);Click(true);yield return Wait(5.2f);Click(false);Check(world.State.HealingUsed&&!world.combat.State.Wounded,"medical icon/audio changes preserve healing rules");
    }
    static IEnumerator Approach(MansionPuzzleTarget target)
    {
        var point=world.points.FirstOrDefault(p=>p.Occupant==target);var marker=point!=null?point.approach:target.approach!=null?target.approach:target.transform.parent.GetComponent<MansionPuzzleTarget>()?.approach;
        var body=world.player.GetComponent<Rigidbody>();var c=world.player.GetComponent<CapsuleCollider>();body.position=(marker!=null?marker.position:target.transform.position)+Vector3.up*(c.height*.5f-c.center.y+.04f);body.linearVelocity=Vector3.zero;Physics.SyncTransforms();yield return Wait(.12f);Check(world.Reach(target),"valid interaction approach "+target.label);
    }
    static IEnumerator Use(MansionPuzzleTarget target){yield return Approach(target);Check(world.TryUse(target),"actual interaction "+target.label);yield return Wait(target.kind==MansionPuzzleTarget.Kind.Safe?(target.GetComponent<MansionSafePresentation>()?.duration??1)+.1f:.1f);}
    static MansionPuzzleTarget Item(MansionPuzzleState.Item item)=>world.Pickups.Single(p=>p.item==item);
    static MansionPuzzleTarget Mechanism(MansionPuzzleTarget.Kind kind,int index=0)=>world.mechanisms.Single(p=>p.kind==kind&&p.index==index);
    static IEnumerator Puzzles()
    {
        int locked=GameAudio.Count(GameSound.DoorLocked);var boards=Mechanism(MansionPuzzleTarget.Kind.Boards);yield return Approach(boards);Check(!world.TryUse(boards)&&GameAudio.Count(GameSound.DoorLocked)==locked+1,"blocked escape mechanism gives locked-door feedback without progress");
        int safes=GameAudio.Count(GameSound.SafeDoor);yield return Use(Item(MansionPuzzleState.Item.Key1));var frames=(Image[])typeof(MansionRoundUI).GetField("slotFrames",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(UnityEngine.Object.FindAnyObjectByType<MansionRoundUI>());Check(frames.Any(f=>f.color.r>f.color.g*1.5f&&f.color.r>f.color.b*1.5f),"selected inventory frame is red rather than gold");yield return Use(Mechanism(MansionPuzzleTarget.Kind.Safe));yield return Use(Item(MansionPuzzleState.Item.Key2));yield return Use(Mechanism(MansionPuzzleTarget.Kind.Safe,1));yield return Use(Item(MansionPuzzleState.Item.Key3));Check(GameAudio.Count(GameSound.SafeDoor)==safes+2,"both actual safes sound once and retain key chain");
        yield return Use(Item(MansionPuzzleState.Item.Fuse));yield return Use(Mechanism(MansionPuzzleTarget.Kind.Generator));yield return Use(Item(MansionPuzzleState.Item.Hammer));yield return Use(Item(MansionPuzzleState.Item.CodeNote));
        for(int route=0;route<2;route++)
        {
            int wood=GameAudio.Count(GameSound.Boards);yield return Use(Mechanism(MansionPuzzleTarget.Kind.Boards,route));Check(GameAudio.Count(GameSound.Boards)==wood+1,"wood removal sounds at real board position");
            var code=Mechanism(MansionPuzzleTarget.Kind.CodeLock,route);yield return Use(code);int clicks=GameAudio.Count(GameSound.Keypad),denied=GameAudio.Count(GameSound.CodeDenied),accepted=GameAudio.Count(GameSound.CodeAccepted);code.GetComponent<MansionKeypadAudio>().Click();Check(GameAudio.Count(GameSound.Keypad)==clicks+1,"keypad button uses one positional click");Check(!world.SubmitCode(world.State.Code=="0000"?"1111":"0000")&&GameAudio.Count(GameSound.CodeDenied)==denied+1,"incorrect code uses real rejection sound");Check(world.SubmitCode(world.State.Code)&&GameAudio.Count(GameSound.CodeAccepted)==accepted+1,"matching code sounds accepted only on corresponding route");
            int doors=GameAudio.Count(GameSound.Door);yield return Use(Mechanism(MansionPuzzleTarget.Kind.Door,route));Check(GameAudio.Count(GameSound.Door)==doors+1&&world.State.DoorOpened(route),"independent final door produces opening feedback");
        }
        Check(world.State.DoorOpened(0)&&world.State.DoorOpened(1)&&world.State.Powered,"both exits remain independently open from shared power");yield return Use(Mechanism(MansionPuzzleTarget.Kind.Exit));yield return Wait(.2f);Check(world.combat.State.Winner==LocalCombatState.Result.Survivor,"audio does not replace escape/series authority");
    }
    static IEnumerator Capture(Canvas canvas,string name)
    {
        var camera=Camera.main;var target=camera.targetTexture;var mode=canvas.renderMode;var parent=canvas.worldCamera;float scale=Time.timeScale;Time.timeScale=0;
        try{foreach(var size in new[]{new Vector2Int(1280,720),new Vector2Int(1920,1080),new Vector2Int(2560,1440),new Vector2Int(3440,1440)})
        {var rt=new RenderTexture(size.x,size.y,24);var active=RenderTexture.active;try{camera.targetTexture=rt;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=camera.nearClipPlane+.002f;yield return null;Canvas.ForceUpdateCanvases();camera.Render();var labels=canvas.GetComponentsInChildren<TMP_Text>();foreach(var t in labels)t.ForceMeshUpdate();Check(labels.All(t=>!t.isTextOverflowing),"menu text fits "+size);if(size.x==1920&&name!="ValidationOnly"){RenderTexture.active=rt;var image=new Texture2D(size.x,size.y,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,size.x,size.y),0,0);image.Apply();File.WriteAllBytes("Logs/PresentationUpgrade/"+name+".png",image.EncodeToPNG());UnityEngine.Object.Destroy(image);}}finally{RenderTexture.active=active;camera.targetTexture=target;rt.Release();UnityEngine.Object.Destroy(rt);}}}
        finally{canvas.renderMode=mode;canvas.worldCamera=parent;camera.targetTexture=target;Time.timeScale=scale;}
    }
    static void Tick(){try{if(stack.Count==0){Finish();return;}var it=stack.Peek();if(!it.MoveNext())stack.Pop();else if(it.Current is IEnumerator next)stack.Push(next);}catch(Exception ex){report.AppendLine("EXCEPTION "+ex);Finish();}}
    static void Finish(){File.WriteAllText("Logs/PresentationUpgrade/Checks.txt",report.ToString());Debug.Log(report);Cleanup();EditorApplication.isPlaying=false;}
    static void Cleanup()
    {
        EditorApplication.update-=Tick;Application.logMessageReceived-=Log;stack.Clear();Time.timeScale=1;
        if(mouse!=null&&mouse.added)InputSystem.RemoveDevice(mouse);if(keyboard!=null&&keyboard.added)InputSystem.RemoveDevice(keyboard);mouse=null;keyboard=null;
        if(floor!=null)UnityEngine.Object.DestroyImmediate(floor);if(wall!=null)UnityEngine.Object.DestroyImmediate(wall);if(speaker!=null)UnityEngine.Object.DestroyImmediate(speaker);if(probe!=null)UnityEngine.Object.DestroyImmediate(probe);floor=wall=speaker=null;probe=null;
        if(EditorApplication.isPlaying){LocalGamePreferences.SetVolume(originalVolume);LocalGamePreferences.SetLookMultiplier(originalLook);if(!hadVolume)PlayerPrefs.DeleteKey("irtb.volume");if(!hadLook)PlayerPrefs.DeleteKey("irtb.look");PlayerPrefs.Save();}
    }
}
