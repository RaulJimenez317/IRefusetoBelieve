using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
public static class GameAudioSetup
{
    [MenuItem("Tools/Presentation Upgrade/2 Configure Existing Audio")]
    public static void Create()
    {
        const string output="Assets/Resources/GameAudio.asset";
        if(AssetDatabase.LoadAssetAtPath<GameAudioLibrary>(output)!=null)throw new InvalidOperationException("Preserve existing audio mix; library already exists");
        var names=new Dictionary<GameSound,string>{
            {GameSound.MenuMusic,"MenuMusic"},{GameSound.RoleMusic,"MusicaDuranteSorteoCambioDeRol"},{GameSound.RoleBell,"CampanaCuandoSeTerminaElSorteoOCambioRol"},
            {GameSound.Day,"CambioDia"},{GameSound.Finish,"FinDePartida"},{GameSound.UI,"SelectbuttonUI"},
            {GameSound.SurvivorSteps,"PasosSurvivor"},{GameSound.MonsterSteps,"PasosMonster"},{GameSound.MonsterAttack,"MonsterAttack"},{GameSound.MacheteHit,"MonsterHitSurvivor"},
            {GameSound.DuelistHurt,"DuelistRecibeDaño"},{GameSound.YoungHurt,"JovenRecibeDaño"},{GameSound.PoliceHurt,"PoliciaRecibeDaño"},
            {GameSound.Stunned,"MonstruoAturdido"},{GameSound.Parry,"Parry"},{GameSound.Pistol,"DisparoPistola"},{GameSound.Portal,"MonstruoTelepor"},
            {GameSound.TrapPlace,"Colocar_DesarmarTrampa"},{GameSound.TrapCatch,"CaerEnTrampa"},{GameSound.SafeDoor,"AbrirCajaFuerte_PuertaFinal"},
            {GameSound.Door,"PuertaAbierta"},{GameSound.DoorLocked,"IntentoAbrirPuertaSinDesbloquearla"},{GameSound.Boards,"RomperTablaMadera"},
            {GameSound.Keypad,"Keypadbutton"},{GameSound.CodeAccepted,"CodigoCorrecto"},{GameSound.CodeDenied,"CodigoIncorrecto"},{GameSound.Healing,"Curacion"},
            {GameSound.Ambient1,"SonidoOcasionalPartida"},{GameSound.Ambient2,"SonidoOcasionalPartida2"},{GameSound.MonsterOccasional,"MonstruoSonidoOcasional"}};
        var list=new List<GameSoundEntry>();
        foreach(var pair in names)
        {
            string path="Assets/Music/"+pair.Value+".mp3";var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);if(clip==null)throw new InvalidOperationException("Missing actual sound: "+path);
            int frames=Mathf.Min(clip.samples,clip.frequency*120);var data=new float[frames*clip.channels];if(!clip.GetData(data,0))throw new InvalidOperationException("Inspect source PCM before import changes: "+path);
            double squares=0;float peak=0;foreach(float sample in data){squares+=sample*sample;peak=Mathf.Max(peak,Mathf.Abs(sample));}float rms=Mathf.Sqrt((float)(squares/Math.Max(1,data.Length)));
            bool music=pair.Key is GameSound.MenuMusic or GameSound.RoleMusic;
            bool twoD=music||pair.Key is GameSound.RoleBell or GameSound.Day or GameSound.Finish or GameSound.UI;
            var entry=new GameSoundEntry{cue=pair.Key,clip=clip,spatial=!twoD,gain=Mathf.Min(Mathf.Clamp(.07f/Mathf.Max(.003f,rms),.25f,2.5f),.75f/Mathf.Max(.01f,peak)),volume=music?.18f:.45f,distance=16};
            if(pair.Key is GameSound.SurvivorSteps or GameSound.MonsterSteps){entry.steps=Steps(data,clip.channels,clip.frequency);entry.volume=.11f;entry.distance=12;}
            if(pair.Key is GameSound.Ambient1 or GameSound.Ambient2){entry.randomOffset=true;entry.maxSeconds=6;entry.volume=.12f;entry.distance=19;}
            if(pair.Key==GameSound.MonsterOccasional){entry.volume=.16f;entry.distance=14;}
            if(pair.Key==GameSound.UI)entry.volume=.24f;
            if(pair.Key==GameSound.Day)entry.maxSeconds=2.8f;
            if(pair.Key==GameSound.Pistol){entry.volume=.5f;entry.distance=32;}
            if(pair.Key==GameSound.Portal){entry.volume=.45f;entry.distance=24;}
            if(pair.Key==GameSound.Healing){entry.volume=.35f;entry.distance=8;}
            list.Add(entry);
            var importer=(AudioImporter)AssetImporter.GetAtPath(path);importer.forceToMono=!twoD;var serialized=new SerializedObject(importer);var normalization=serialized.FindProperty("m_Normalize");if(normalization!=null){normalization.boolValue=false;serialized.ApplyModifiedPropertiesWithoutUndo();}
            var settings=importer.defaultSampleSettings;settings.loadType=clip.length>30?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=.75f;settings.preloadAudioData=clip.length<=30;importer.defaultSampleSettings=settings;importer.loadInBackground=clip.length>30;importer.SaveAndReimport();entry.clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }
        if(Directory.GetFiles("Assets/Music","*.mp3").Length!=names.Count)Debug.LogWarning("Additional Music files need an explicit semantic mapping; originals preserved");
        var library=ScriptableObject.CreateInstance<GameAudioLibrary>();library.sounds=list.ToArray();AssetDatabase.CreateAsset(library,output);AssetDatabase.SaveAssets();
        Directory.CreateDirectory("Logs/PresentationUpgrade");File.WriteAllText("Logs/PresentationUpgrade/AudioMap.txt",string.Join("\n",list.Select(e=>e.cue+" -> "+AssetDatabase.GetAssetPath(e.clip)+" spatial="+e.spatial+" gain="+e.gain+" volume="+e.volume+" slices="+(e.steps?.Length??0))));
    }
    static StepSlice[] Steps(float[] data,int channels,int rate)
    {
        int window=Math.Max(1,rate/100),frames=data.Length/channels;var energy=new List<float>();
        for(int f=0;f<frames;f+=window){double sum=0;int count=0;for(int i=f;i<Math.Min(frames,f+window);i++)for(int c=0;c<channels;c++){float v=data[i*channels+c];sum+=v*v;count++;}energy.Add(Mathf.Sqrt((float)(sum/Math.Max(1,count))));}
        float threshold=Mathf.Max(.002f,energy.Max()*.14f);var slices=new List<StepSlice>();int start=-1,last=-1;
        for(int i=0;i<energy.Count+15;i++)
        {
            bool on=i<energy.Count&&energy[i]>threshold;if(on){if(start<0)start=i;last=i;}
            if(start>=0&&i-last>10){float from=Mathf.Max(0,start*.01f-.025f),end=Mathf.Min(frames/(float)rate,last*.01f+.09f);if(end-from>.055f)slices.Add(new StepSlice{start=from,duration=Mathf.Min(1.1f,end-from)});start=-1;}
        }
        if(slices.Count==0)throw new InvalidOperationException("No audible footfalls found");return slices.ToArray();
    }
}
