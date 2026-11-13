using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Bounded native audio presentation. Never applies gameplay outcomes or pauses the world.</summary>
[DefaultExecutionOrder(600)]
public sealed class GameAudio : MonoBehaviour
{
    public static GameAudio Instance {get;private set;}
    public static GameAudioLibrary Library=>Instance!=null?Instance.library:null;
    public static Vector3 ListenerPosition=>Instance!=null?Instance.ear.position:Camera.main!=null?Camera.main.transform.position:Vector3.zero;
    public static bool MusicPlaying=>Instance!=null&&Instance.music.isPlaying;
    public static GameSound? MusicCue=>Instance!=null&&Instance.music.isPlaying?Instance.musicCue:null;
    public static int Count(GameSound cue)=>Instance!=null&&Instance.counts.TryGetValue(cue,out var n)?n:0;
    public static Vector3 LastPosition(GameSound cue)=>Instance!=null&&Instance.positions.TryGetValue(cue,out var p)?p:Vector3.zero;
    public int ActiveVoices=>voices.Count(v=>v.source.isPlaying);
    sealed class Voice { public AudioSource source;public SpatialGameSound spatial;public Transform follow;public Vector3 offset;public bool following;public GameSound cue;public double end,started;public bool ambient;public float volume,max; }
    readonly List<Voice> voices=new();readonly Dictionary<GameSound,int> counts=new();readonly Dictionary<GameSound,Vector3> positions=new();
    readonly System.Random cosmetic=new();
    float Range(float a,float b)=>a+(b-a)*(float)cosmetic.NextDouble();
    int Range(int a,int b)=>cosmetic.Next(a,b);
    GameAudioLibrary library;Transform ear;AudioSource music;GameSound musicCue;
    SurvivorInput fallbackSurvivor;MonsterInput fallbackMonster;
    LocalSeriesSession session;LocalCombat combat;MansionPuzzleWorld world;double nextScan,nextAmbient,nextMonster;int lastDay;bool resultPlayed;GameObject round;int ambientVariant;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(Instance!=null||Resources.Load<GameAudioLibrary>("GameAudio")==null)return;
        new GameObject("Game audio presentation").AddComponent<GameAudio>();
    }
    void Awake()
    {
        if(Instance!=null){Destroy(gameObject);return;}Instance=this;DontDestroyOnLoad(gameObject);library=Resources.Load<GameAudioLibrary>("GameAudio");
        var listener=new GameObject("Local listening point");listener.transform.SetParent(transform,false);ear=listener.transform;listener.AddComponent<AudioListener>();
        music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.spatialBlend=0;music.ignoreListenerPause=false;
        for(int i=0;i<16;i++)
        {
            var go=new GameObject("Spatial voice "+i);go.transform.SetParent(transform,false);var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.dopplerLevel=0;source.spread=0;source.rolloffMode=AudioRolloffMode.Logarithmic;
            voices.Add(new Voice{source=source,spatial=go.AddComponent<SpatialGameSound>()});
        }
        SceneManager.sceneLoaded+=SceneLoaded;
    }
    void SceneLoaded(Scene scene,LoadSceneMode mode)
    {
        bool preparation=scene.name is "RoleAssignmentScene" or "MonsterBriefingScene" or "SurvivorSelectionScene";
        foreach(var v in voices){v.source.Stop();v.follow=null;v.following=false;}if(!preparation)music.Stop();session=null;fallbackSurvivor=null;fallbackMonster=null;combat=null;world=null;round=null;lastDay=0;resultPlayed=false;nextScan=0;
        RefreshListener();
        if(scene.name=="MainMenuScene")Music(GameSound.MenuMusic,true);
        else if(preparation)StartRoleCeremony();
    }
    static double Now=>Time.unscaledTimeAsDouble;
    public static void RefreshListener()
    {if(Instance==null)return;foreach(var listener in FindObjectsByType<AudioListener>())if(listener.transform!=Instance.ear)listener.enabled=false;}
    public static void Stop(GameSound cue,Transform owner)
    {if(Instance==null)return;foreach(var voice in Instance.voices)if(voice.follow==owner&&voice.cue==cue)voice.source.Stop();}
    public static bool Play(GameSound cue,Vector3 position,Transform follow=null)=>Instance!=null&&Instance.Emit(cue,position,follow);
    bool Emit(GameSound cue,Vector3 position,Transform follow)
    {
        var entry=library.Get(cue);if(entry==null||entry.clip==null)return false;
        if(follow!=null && cue is GameSound.CodeAccepted or GameSound.CodeDenied)
            foreach(var old in voices)if(old.follow==follow && old.cue is GameSound.Keypad or GameSound.CodeAccepted or GameSound.CodeDenied)old.source.Stop();
        var voice=voices.FirstOrDefault(v=>!v.source.isPlaying)??voices.OrderBy(v=>v.end).First();
        voice.cue=cue;voice.source.Stop();voice.source.clip=entry.clip;voice.source.loop=false;voice.source.pitch=1;voice.source.spatialBlend=entry.spatial?1:0;voice.source.maxDistance=entry.distance;voice.source.minDistance=1.2f;
        voice.source.priority=cue is GameSound.Ambient1 or GameSound.Ambient2 or GameSound.MonsterOccasional?200:60;
        voice.source.transform.position=position;voice.follow=follow;voice.following=follow!=null;voice.offset=follow!=null?follow.InverseTransformPoint(position):Vector3.zero;
        float start=entry.startOffset;
        if(entry.randomOffset&&entry.excerpts!=null&&entry.excerpts.Length>0)start=entry.excerpts[Range(0,entry.excerpts.Length)].start;
        else if(entry.randomOffset&&entry.maxSeconds>0&&entry.clip.length>entry.maxSeconds+1)start=Range(.1f,entry.clip.length-entry.maxSeconds);
        start=Mathf.Clamp(start,0,Mathf.Max(0,entry.clip.length-.01f));
        voice.source.time=start;voice.max=entry.maxSeconds>0?Mathf.Min(entry.maxSeconds,entry.clip.length-start):entry.clip.length;
        voice.started=Now;voice.ambient=entry.randomOffset;voice.end=Now+voice.max;voice.volume=entry.volume*entry.gain;voice.spatial.BaseVolume=voice.volume;voice.source.volume=voice.volume;voice.source.Play();
        counts[cue]=Count(cue)+1;positions[cue]=position;return true;
    }
    void Music(GameSound cue,bool loop)
    {var entry=library.Get(cue);if(entry?.clip==null)return;music.Stop();music.clip=entry.clip;music.loop=loop;music.volume=entry.volume*entry.gain;musicCue=cue;music.time=Mathf.Clamp(entry.startOffset,0,entry.clip.length-.01f);music.Play();counts[cue]=Count(cue)+1;}
    public static void StartRoleCeremony(){if(Instance!=null && (!Instance.music.isPlaying||Instance.musicCue!=GameSound.RoleMusic))Instance.Music(GameSound.RoleMusic,true);}
    public static void FinishRoleCeremony(){if(Instance==null)return;Play(GameSound.RoleBell,Vector3.zero);}
    void Update()
    {
        foreach(var v in voices)
        {
            if(!v.source.isPlaying)continue;
            if(v.following){if(v.follow==null){v.source.Stop();continue;}v.source.transform.position=v.follow.TransformPoint(v.offset);}
            if(Now>=v.end){v.source.Stop();continue;}
            v.spatial.BaseVolume=v.volume*Mathf.Clamp01((float)((v.end-Now)/Math.Min(.6,v.max*.15)))*(v.ambient?Mathf.Clamp01((float)((Now-v.started)/.5)):1);
        }
        if(Now>=nextScan)
        {
            nextScan=Now+.3;RefreshListener();
            if(session==null)session=FindAnyObjectByType<LocalSeriesSession>();
            if(session==null){fallbackSurvivor=FindAnyObjectByType<SurvivorInput>();fallbackMonster=FindAnyObjectByType<MonsterInput>();}
            if(session!=null)
            {
                if(round!=session.RoundInstance){foreach(var v in voices){v.source.Stop();v.follow=null;v.following=false;}round=session.RoundInstance;lastDay=0;resultPlayed=false;ambientVariant=Range(0,2);nextAmbient=Now+Range(18,28);nextMonster=Now+Range(27,48);}
                combat=session.Combat;world=session.Puzzles;
            }
            foreach(var button in FindObjectsByType<UnityEngine.UI.Button>())if(UIAudioFeedback.SupportsScene(button.gameObject.scene.name)&&button.GetComponent<UIAudioFeedback>()==null)button.gameObject.AddComponent<UIAudioFeedback>();
        }
        if(combat==null||combat.State==null)return;
        var state=combat.State;
        if(state.ShowingDayCard(Time.timeAsDouble)&&state.PresentedDay!=lastDay){lastDay=state.PresentedDay;Play(GameSound.Day,Vector3.zero);}
        if(state.Winner!=LocalCombatState.Result.None&&!resultPlayed&&state.CaptureVisualRemaining(Time.timeAsDouble)<=0){resultPlayed=true;Play(GameSound.Finish,Vector3.zero);}
        if(world==null||!world.Ready||!state.CanAct)return;
        if(Now>=nextAmbient)
        {
            nextAmbient=Now+Range(35,55);
            var candidates=world.points.Select(p=>p.approach.position+Vector3.up*1.3f)
                .Where(p=>Vector3.Distance(p,ear.position)>2&&Vector3.Distance(p,ear.position)<9&&Mathf.Abs(p.y-ear.position.y)<1.8f&&ClearSoundPath(ear.position,p)).OrderBy(p=>(p-ear.position).sqrMagnitude).Take(4).ToArray();
            Vector3 location=Vector3.zero;bool found=candidates.Length>0;
            if(found)location=candidates[Range(0,candidates.Length)];
            else for(int i=0;i<8;i++){float angle=Range(0,Mathf.PI*2);var candidate=ear.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*Range(2.5f,4f);if(ClearSoundPath(ear.position,candidate)){location=candidate;found=true;break;}}
            if(found){Play(ambientVariant++%2==0?GameSound.Ambient1:GameSound.Ambient2,location);}
            else nextAmbient=Now+Range(3,6); // Retry a blocked room; never weaken gameplay walkability.
        }
        if(Now>=nextMonster)
        {
            nextMonster=Now+Range(35,65);var monster=OnlineWorld.Instance!=null?OnlineWorld.Instance.Monster?.GetComponent<MonsterMotor>():round.GetComponentInChildren<MonsterMotor>();
            if(monster!=null&&monster.CanAct&&!monster.GetComponent<MonsterAttack>().Presenting&&!monster.GetComponent<MonsterAbilities>().IsBusy)
            {Play(GameSound.MonsterOccasional,monster.GetComponent<Rigidbody>().worldCenterOfMass,monster.transform);monster.GetComponent<OnlineActor>()?.BroadcastOccasionalSound();}
        }
    }
    static bool ClearSoundPath(Vector3 from,Vector3 to)
    {return !Physics.RaycastAll(from,(to-from).normalized,Vector3.Distance(from,to),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore).Any(h=>!MansionWalkability.Actor(h.collider));}
    public static Transform LocalActorOverride;
    void LateUpdate()
    {
        var camera=Camera.main;Transform actor=null;
        if(session!=null&&session.RoundInstance!=null&&session.RoundInstance.activeInHierarchy&&session.Combat!=null)
            actor=session.State.RoleOf(session.ObservedPlayer)==SeriesState.Role.Survivor?session.Combat.transform:session.RoundInstance.GetComponentInChildren<MonsterMotor>()?.transform;
        if(LocalActorOverride!=null)actor=LocalActorOverride;
        if(actor==null){if(fallbackSurvivor!=null&&fallbackSurvivor.enabled)actor=fallbackSurvivor.transform;else if(fallbackMonster!=null&&fallbackMonster.enabled)actor=fallbackMonster.transform;}
        if(actor!=null){var capsule=actor.GetComponent<CapsuleCollider>();ear.position=actor.TransformPoint(capsule.center+Vector3.up*(capsule.height*.5f-.18f));}
        else ear.position=camera!=null?camera.transform.position:Vector3.zero;
        ear.rotation=camera!=null?camera.transform.rotation:Quaternion.identity;
    }
    void OnDestroy(){SceneManager.sceneLoaded-=SceneLoaded;if(Instance==this)Instance=null;}
}
