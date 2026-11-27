using System;
using UnityEngine;
using UnityEngine.Audio;

public enum AudioBus { Master, Music, SFX, Ambience, UI }
public enum AudioCue
{
    Footstep,Dash,WarriorSwing,WarriorSpin,WarriorHeavy,BladeImpact,
    MageCharge,MageCast,MageBurst,MageExplosion,MagicImpact,WallImpact,
    PlayerHit,PlayerDeath,EnemySwing,EnemyHit,EnemyDeath,
    WarriorWarning,RogueWarning,MageWarning,RogueDash,HeavyImpact,
    Heal,KeyPickup,DoorUnlock,DoorLocked,DoorOpen,
    BuffAvailable,BuffOpen,BuffSelect,BuffConfirm,Objective,
    UIHover,UIClick,UIBack,UIOpen,UIClose,UIError,Victory,Defeat
}
[Serializable]
public class AudioCueData
{
    public AudioCue cue;
    public AudioClip[] clips;
    public AudioBus bus=AudioBus.SFX;
    [Range(0,1)] public float volume=.4f;
    public Vector2 pitch=new Vector2(.95f,1.05f);
    public bool spatial=true;
    [Range(0,256)] public int priority=160;
    [Min(0)] public float interval=.06f;
    [Min(1)] public int simultaneous=3;
}
[Serializable]
public class AudioSceneData
{
    public string scenePath;
    public AudioClip music,ambience;
    [Range(0,1)] public float ambienceGain=.5f;
    public bool overlapMusicLoop;
}
[CreateAssetMenu(menuName="Underdog/Audio Catalog")]
public class GameAudioCatalog : ScriptableObject
{
    public AudioMixer mixer;
    public AudioMixerGroup musicGroup,sfxGroup,ambienceGroup,uiGroup;
    public AudioSceneData[] scenes;
    public AudioCueData[] effects;
    public AudioClip minibossMusic;
    [Min(.05f)] public float crossfade=1.8f;
    [Range(8,48)] public int voices=24;
    [Range(0,1)] public float pausedMusic=.35f;
    [Min(.1f)] public float minDistance=3,maxDistance=26;
    [Min(.1f)] public float footstepDistance=.9f;
    public AudioMixerGroup Group(AudioBus bus)=>bus==AudioBus.Music?musicGroup:bus==AudioBus.UI?uiGroup:bus==AudioBus.Ambience?ambienceGroup:sfxGroup;
}
