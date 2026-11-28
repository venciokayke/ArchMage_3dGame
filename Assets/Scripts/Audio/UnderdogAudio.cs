using System;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1200),DisallowMultipleComponent]
public class UnderdogAudio : MonoBehaviour
{
    public GameAudioCatalog catalog;
    public static UnderdogAudio Instance {get;private set;}
    sealed class Voice
    {
        public AudioSource source;public AudioCue cue;public int id,priority;public float until,gain;
        public Transform owner;public bool interruptible,loop;
    }
    Voice[] voices;
    AudioSource[] music;
    AudioSource ambience;
    AudioListener listener;
    float[] weights=new float[2],nextAllowed;
    int[] lastClip;
    int[] counts;
    int sequence,target=-1;
    readonly System.Random variations=new System.Random();
    AudioCueData[] effects;
    AudioSceneData sceneAudio;
    AudioClip requested;
    bool overlap,paused,finished;
    bool exposedVolumes,started;
    float duck=1,nextContext;
    WaveManager match;FinalEncounter encounter;Camera view;
    public int MusicStarts {get;private set;}
    public int Played {get;private set;}
    public AudioClip LastSound {get;private set;}
    public int Count(AudioCue cue)=>counts!=null?counts[(int)cue]:0;
    public int ActiveVoices {get {int n=0;if(voices!=null)foreach(var v in voices)if(v.id!=0)n++;return n;}}
    public AudioClip RequestedMusic=>requested;
    public bool MixerReady=>exposedVolumes&&catalog!=null&&catalog.mixer!=null&&catalog.musicGroup!=null&&catalog.sfxGroup!=null&&catalog.uiGroup!=null&&catalog.ambienceGroup!=null;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics(){Instance=null;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Bootstrap()
    {
        if(Instance!=null)return;
        var data=Resources.Load<GameAudioCatalog>("UnderdogAudio");if(data==null)return;
        var root=new GameObject("Underdog Audio");root.SetActive(false);root.AddComponent<UnderdogAudio>().catalog=data;root.SetActive(true);
    }
    void Awake()
    {
        if(Instance!=null&&Instance!=this){Destroy(gameObject);return;}
        if(catalog==null){enabled=false;return;}
        Instance=this;DontDestroyOnLoad(gameObject);
        int count=Enum.GetValues(typeof(AudioCue)).Length;effects=new AudioCueData[count];lastClip=new int[count];nextAllowed=new float[count];counts=new int[count];
        for(int i=0;i<count;i++){lastClip[i]=-1;nextAllowed[i]=float.NegativeInfinity;}
        if(catalog.effects!=null)foreach(var e in catalog.effects)if(e!=null&&(int)e.cue<count)effects[(int)e.cue]=e;
        voices=new Voice[Mathf.Clamp(catalog.voices,8,48)];
        for(int i=0;i<voices.Length;i++)voices[i]=new Voice{source=Source("Effect "+i)};
        music=new[]{Source("Music A"),Source("Music B")};ambience=Source("Ambience");ambience.loop=true;
        var ears=new GameObject("Listener");ears.transform.SetParent(transform,false);listener=ears.AddComponent<AudioListener>();
        exposedVolumes=catalog.mixer!=null;
        if(catalog.mixer!=null)foreach(AudioBus bus in Enum.GetValues(typeof(AudioBus)))if(!catalog.mixer.GetFloat(bus+"Volume",out _))exposedVolumes=false;
        RefreshVolumes();SceneManager.sceneLoaded+=SceneLoaded;
    }
    AudioSource Source(string label)
    {
        var item=new GameObject(label);item.transform.SetParent(transform,false);var source=item.AddComponent<AudioSource>();
        source.playOnAwake=false;source.volume=0;source.dopplerLevel=0;source.minDistance=catalog.minDistance;source.maxDistance=catalog.maxDistance;
        source.rolloffMode=AudioRolloffMode.Linear;return source;
    }
    void SceneLoaded(Scene scene,LoadSceneMode mode)
    {
        foreach(var other in FindObjectsOfType<AudioListener>())if(other!=listener)other.enabled=false;
        if(mode!=LoadSceneMode.Single)return;
        foreach(var voice in voices)if(voice.id!=0&&effects[(int)voice.cue].bus!=AudioBus.UI)Release(voice);
        view=Camera.main;match=FindFirstObjectByType<WaveManager>();encounter=match!=null?match.GetComponent<FinalEncounter>():null;finished=false;
        sceneAudio=null;if(catalog.scenes!=null)foreach(var item in catalog.scenes)if(item.scenePath==scene.path){sceneAudio=item;break;}
        ambience.Stop();ambience.clip=sceneAudio!=null?sceneAudio.ambience:null;
        if(ambience.clip!=null){ambience.Play();if(GamePause.Suspenso)ambience.Pause();}
        ChooseMusic();RefreshVolumes();
    }
    void ChooseMusic()
    {
        bool ended=match!=null&&(match.Situacao==WaveManager.Estado.Vitoria||match.Situacao==WaveManager.Estado.Derrota);
        if(ended)
        {
            SetMusic(null,false);
            if(!finished){finished=true;ambience.Stop();foreach(var v in voices)if(v.id!=0&&v.interruptible)Release(v);Play(match.Situacao==WaveManager.Estado.Vitoria?AudioCue.Victory:AudioCue.Defeat,Vector3.zero);}
            return;
        }
        bool boss=encounter!=null&&encounter.Iniciado&&!encounter.Concluido&&!encounter.prepararBatalhaFinal;
        SetMusic(boss?catalog.minibossMusic:sceneAudio!=null?sceneAudio.music:null,boss||(sceneAudio!=null&&sceneAudio.overlapMusicLoop));
    }
    public void SetMusic(AudioClip clip,bool overlapLoop=false)
    {
        if(requested==clip)return;
        requested=clip;overlap=overlapLoop;StartTrack(clip,false);
    }
    public static void RefreshContext(){if(Instance!=null)Instance.ChooseMusic();}
    void Start(){started=true;if(sceneAudio==null)SceneLoaded(SceneManager.GetActiveScene(),LoadSceneMode.Single);RefreshVolumes();}
    void StartTrack(AudioClip clip,bool restart)
    {
        if(clip==null){target=-1;return;}
        int slot=weights[0]<=weights[1]?0:1;
        if(!restart)for(int i=0;i<2;i++)if(music[i].clip==clip&&weights[i]>0){slot=i;break;}
        if(restart||music[slot].clip!=clip||weights[slot]<=0)
        {music[slot].Stop();music[slot].clip=clip;music[slot].loop=!overlap;music[slot].time=0;music[slot].Play();MusicStarts++;}
        target=slot;
    }
    void Update()
    {
        if(Instance!=this)return;
        bool suspended=GamePause.Suspenso||Time.timeScale<=0;
        if(suspended!=paused)
        {
            paused=suspended;
            if(paused){foreach(var v in voices)if(v.id!=0&&effects[(int)v.cue].bus!=AudioBus.UI){if(v.loop)v.source.Pause();else Release(v);}ambience.Pause();}
            else {foreach(var v in voices)if(v.id!=0&&v.loop)v.source.UnPause();if(ambience.clip!=null&&!finished)ambience.UnPause();}
        }
        if(Time.unscaledTime>=nextContext){nextContext=Time.unscaledTime+.1f;ChooseMusic();}
        float dt=Time.unscaledDeltaTime,fade=Mathf.Max(.05f,catalog.crossfade);duck=Mathf.MoveTowards(duck,paused?catalog.pausedMusic:1,dt*2);
        if(target>=0&&overlap&&requested!=null&&music[target].time>=Mathf.Max(0,requested.length-fade))StartTrack(requested,true);
        for(int i=0;i<2;i++)
        {
            weights[i]=Mathf.MoveTowards(weights[i],i==target?1:0,dt/fade);
            music[i].volume=weights[i]*duck*.8f*BusGain(AudioBus.Music);
            music[i].mute=Muted(AudioBus.Music);
            if(weights[i]==0&&i!=target)music[i].Stop();
        }
        ambience.volume=(sceneAudio!=null?sceneAudio.ambienceGain:0)*BusGain(AudioBus.Ambience);
        ambience.mute=Muted(AudioBus.Ambience);
        foreach(var v in voices)
        {
            if(v.id==0)continue;
            if(Time.unscaledTime>=v.until||(v.interruptible&&v.owner==null)){Release(v);continue;}
            if(v.owner!=null&&v.loop)v.source.transform.position=v.owner.position;
            v.source.volume=v.gain*BusGain(effects[(int)v.cue].bus);
            v.source.mute=Muted(effects[(int)v.cue].bus);
        }
        ApplyLevels();
    }
    void ApplyLevels()
    {
        bool warning=false;foreach(var v in voices)if(!paused&&v.id!=0&&v.priority<=20){warning=true;break;}
        float total=(weights[0]+weights[1])*duck*.8f*GetVolume(AudioBus.Music);
        float ambientGain=finished||paused?0:sceneAudio!=null?sceneAudio.ambienceGain:0;
        total+=ambientGain*GetVolume(AudioBus.Ambience);
        foreach(var v in voices)if(v.id!=0&&(!paused||effects[(int)v.cue].bus==AudioBus.UI))total+=v.gain*(warning&&v.priority>80&&effects[(int)v.cue].bus!=AudioBus.UI?.5f:1)*GetVolume(effects[(int)v.cue].bus);
        // Limite conservador da soma de picos; mantem margem mesmo em impactos simultaneos.
        float headroom=Mathf.Min(1,.9f/Mathf.Max(.9f,total));
        for(int i=0;i<2;i++)music[i].volume=weights[i]*duck*.8f*BusGain(AudioBus.Music)*headroom;
        ambience.volume=ambientGain*BusGain(AudioBus.Ambience)*headroom;
        foreach(var v in voices)if(v.id!=0)v.source.volume=v.gain*(warning&&v.priority>80&&effects[(int)v.cue].bus!=AudioBus.UI?.5f:1)*BusGain(effects[(int)v.cue].bus)*headroom;
    }
    void LateUpdate()
    {
        if(listener==null)return;
        if(match!=null&&match.jogador!=null)listener.transform.position=match.jogador.transform.position+Vector3.up;
        else if(view!=null)listener.transform.position=view.transform.position;
        if(view!=null)listener.transform.rotation=view.transform.rotation;
    }
    public static int Play(AudioCue cue,Vector3 point,Transform owner=null,bool interruptible=false,bool loop=false,AudioClip clip=null,float gain=1)
    {return Instance!=null?Instance.Emit(cue,point,owner,interruptible,loop,clip,gain):0;}
    int Emit(AudioCue cue,Vector3 point,Transform owner,bool interruptible,bool loop,AudioClip custom,float gain)
    {
        var e=effects[(int)cue];if(e==null||e.clips==null||e.clips.Length==0)return 0;
        if(e.bus!=AudioBus.UI&&(GamePause.Suspenso||Time.timeScale<=0))return 0;
        bool ownAbility=owner!=null&&owner.GetComponent<PlayerHp>()!=null&&e.bus!=AudioBus.UI;
        int priority=ownAbility?Mathf.Min(35,e.priority):e.priority;
        if(!ownAbility&&Time.unscaledTime<nextAllowed[(int)cue])return 0;
        Voice free=null,replace=null;int active=0;
        foreach(var v in voices)
        {
            if(v.id!=0&&Time.unscaledTime>=v.until)Release(v);
            if(v.id==0){if(free==null)free=v;continue;}
            if(v.cue==cue)active++;
            if(replace==null||v.priority>replace.priority)replace=v;
        }
        if(active>=Mathf.Max(1,e.simultaneous))
        {
            Voice weaker=null;
            if(ownAbility)foreach(var v in voices)if(v.id!=0&&v.cue==cue&&v.priority>priority&&(weaker==null||v.priority>weaker.priority))weaker=v;
            if(weaker==null)return 0;Release(weaker);free=weaker;
        }
        if(free==null){if(replace==null||replace.priority<=priority)return 0;Release(replace);free=replace;}
        int index=variations.Next(Mathf.Max(1,e.clips.Length-1));
        if(e.clips.Length>1&&index>=lastClip[(int)cue])index++;
        index=Mathf.Min(index,e.clips.Length-1);var clip=custom!=null?custom:e.clips[index];if(clip==null)return 0;
        lastClip[(int)cue]=index;nextAllowed[(int)cue]=Time.unscaledTime+e.interval;
        free.id=++sequence;free.cue=cue;free.owner=owner;free.interruptible=interruptible;free.loop=loop;free.priority=priority;
        var s=free.source;s.clip=clip;s.loop=loop;s.spatialBlend=e.spatial?1:0;s.priority=priority;s.pitch=Mathf.Lerp(Mathf.Max(.1f,e.pitch.x),Mathf.Max(.1f,e.pitch.y),(float)variations.NextDouble());
        s.outputAudioMixerGroup=MixerReady?catalog.Group(e.bus):null;s.transform.position=point;
        free.gain=e.volume*Mathf.Clamp01(gain)*Mathf.Lerp(.94f,1,(float)variations.NextDouble());s.volume=free.gain*BusGain(e.bus);s.mute=Muted(e.bus);
        free.until=loop?float.PositiveInfinity:Time.unscaledTime+clip.length/s.pitch;ApplyLevels();s.Play();Played++;counts[(int)cue]++;LastSound=clip;return free.id;
    }
    void Release(Voice v){v.source.Stop();v.source.clip=null;v.id=0;v.owner=null;v.loop=false;}
    public static void Stop(int handle){if(handle==0||Instance==null)return;foreach(var v in Instance.voices)if(v.id==handle){Instance.Release(v);return;}}
    public static void StopActor(Transform actor)
    {if(Instance!=null)foreach(var v in Instance.voices)if(v.id!=0&&v.interruptible&&v.owner==actor)Instance.Release(v);}
    public static float GetVolume(AudioBus bus)
    {
        float fallback=bus==AudioBus.Master?1:bus==AudioBus.Music?.35f:bus==AudioBus.SFX?.75f:bus==AudioBus.Ambience?.25f:.6f;
        float value=PlayerPrefs.GetFloat(Key(bus),fallback);return float.IsNaN(value)||float.IsInfinity(value)?fallback:Mathf.Clamp01(value);
    }
    static string Key(AudioBus bus)=>bus==AudioBus.Master?"Underdog.Volume":"Underdog.Audio."+bus;
    public static float Decibels(float linear)=>linear<=0?-80:Mathf.Clamp(20*Mathf.Log10(linear),-80,0);
    public static void SetVolume(AudioBus bus,float value)
    {
        if(float.IsNaN(value)||float.IsInfinity(value))return;
        PlayerPrefs.SetFloat(Key(bus),Mathf.Clamp01(value));PlayerPrefs.Save();RefreshVolumes();
    }
    public static void RefreshVolumes()
    {
        var self=Instance;bool routed=self!=null&&self.MixerReady;
        AudioListener.volume=routed?1:GetVolume(AudioBus.Master);
        if(!routed||!self.started)return;
        foreach(AudioBus bus in Enum.GetValues(typeof(AudioBus)))self.catalog.mixer.SetFloat(bus+"Volume",Decibels(GetVolume(bus)));
        foreach(var s in self.music)s.outputAudioMixerGroup=self.catalog.musicGroup;
        self.ambience.outputAudioMixerGroup=self.catalog.ambienceGroup;
    }
    float BusGain(AudioBus bus)=>MixerReady?1:GetVolume(bus);
    static bool Muted(AudioBus bus)=>GetVolume(AudioBus.Master)<=0||GetVolume(bus)<=0;
    public static void Attach(GameObject actor)
    {if(Instance!=null&&actor.GetComponent<ActorAudio>()==null)actor.AddComponent<ActorAudio>().Bind();}
    void OnDestroy(){if(Instance!=this)return;SceneManager.sceneLoaded-=SceneLoaded;Instance=null;}
}
