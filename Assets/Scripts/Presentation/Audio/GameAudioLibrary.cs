using System;
using UnityEngine;
public enum GameSound { MenuMusic,RoleMusic,RoleBell,Day,Finish,UI,SurvivorSteps,MonsterSteps,MonsterAttack,MacheteHit,DuelistHurt,YoungHurt,PoliceHurt,Stunned,Parry,Pistol,Portal,TrapPlace,TrapCatch,SafeDoor,Door,DoorLocked,Boards,Keypad,CodeAccepted,CodeDenied,Healing,Ambient1,Ambient2,MonsterOccasional }
[Serializable] public struct StepSlice { public float start,duration; }
[Serializable] public sealed class GameSoundEntry
{
    public GameSound cue;public AudioClip clip;public bool spatial=true,randomOffset;
    public float gain=1,volume=.45f,distance=16,maxSeconds,startOffset;public StepSlice[] steps,excerpts;
}
public sealed class GameAudioLibrary : ScriptableObject
{
    public GameSoundEntry[] sounds;
    public GameSoundEntry Get(GameSound cue)=>Array.Find(sounds,x=>x.cue==cue);
}
