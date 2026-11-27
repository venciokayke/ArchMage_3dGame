using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;

public static class AudioSetup
{
    public const string CatalogPath="Assets/Audio/Data/Resources/UnderdogAudio.asset";
    static AudioClip Clip(string name)
    {
        var paths=AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(name)+" t:AudioClip",new[]{"Assets/Audio"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>Path.GetFileName(p)==name).ToArray();
        if(paths.Length!=1)throw new InvalidOperationException("Audio ausente/ambiguo: "+name);
        return AssetDatabase.LoadAssetAtPath<AudioClip>(paths[0]);
    }
    [MenuItem("Tools/Underdog/Audio/Setup Audio System")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Saia de Play antes de configurar.");
        if(!Application.unityVersion.StartsWith("2022.3."))throw new InvalidOperationException("Ferramenta validada para Unity2022.3.");
        var data=AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(CatalogPath);
        if(data==null)
        {
            var paths=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Audio"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            if(paths.Length==0)throw new InvalidOperationException("Importe os arquivos selecionados em Assets/Audio primeiro; ZIPs permanecem fora de Assets.");
            var metrics=new StringBuilder("# Audio — inventario de importacao\n\nUnity2022.3.62f3. Medidas objetivas; nenhuma avaliacao auditiva/build/Profiler.\n\n|Arquivo|Segundos|Canais importados|Pico|RMS inicio/fim (100ms)|\n|---|---:|---:|---:|---|\n");
            foreach(var path in paths)
            {
                var importer=(AudioImporter)AssetImporter.GetAtPath(path);bool longForm=path.Contains("/Music/")||path.Contains("/Ambience/");
                importer.forceToMono=!longForm&&!path.Contains("/UI/");
                var settings=importer.defaultSampleSettings;settings.loadType=AudioClipLoadType.DecompressOnLoad;settings.compressionFormat=AudioCompressionFormat.Vorbis;settings.quality=longForm?.75f:.8f;
                settings.preloadAudioData=true;importer.defaultSampleSettings=settings;importer.loadInBackground=false;importer.SaveAndReimport();
                var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);clip.LoadAudioData();
                var samples=new float[clip.samples*clip.channels];double start=0,end=0;float peak=0;int window=Mathf.Min(samples.Length,clip.frequency*clip.channels/10);
                if(!clip.GetData(samples,0))throw new InvalidOperationException("PCM indisponivel: "+path);
                for(int i=0;i<samples.Length;i++)peak=Mathf.Max(peak,Mathf.Abs(samples[i]));
                for(int i=0;i<window;i++){start+=samples[i]*samples[i];float value=samples[samples.Length-1-i];end+=value*value;}
                metrics.AppendLine($"|{path}|{clip.length:F3}|{clip.channels}|{peak:F4}|{Math.Sqrt(start/window):F5} / {Math.Sqrt(end/window):F5}|");
                if(longForm){settings.loadType=AudioClipLoadType.Streaming;settings.preloadAudioData=false;importer.defaultSampleSettings=settings;importer.loadInBackground=true;importer.SaveAndReimport();}
            }
            data=ScriptableObject.CreateInstance<GameAudioCatalog>();
            data.scenes=new[]{
                Scene("Assets/Scenes/MainMenu.unity","FantasyOrchestralTheme.mp3",null,0,true),
                Scene(MapProgressionSetup.Tutorial,"whispers_in_the_fog.ogg","dark_cavern_ambient_001.ogg",.35f,false),
                Scene(DungeonGenerator.Destination,"heavy_dungeon_bpm160.ogg","dark_cavern_ambient_002.ogg",.7f,false),
                Scene(MapProgressionSetup.Courtyard,"determined_pursuit_loop.wav","dark_cavern_ambient_002.ogg",.18f,false)
            };
            data.minibossMusic=Clip("the_final_battle.ogg");
            data.effects=new[]{
                Effect(AudioCue.Footstep,.23f,210,.1f,2,"footstep_concrete_000","footstep_concrete_001","footstep_concrete_002","footstep_concrete_003","footstep_concrete_004"),
                Effect(AudioCue.Dash,.4f,70,.12f,2,"cloth1","cloth2"),
                Effect(AudioCue.WarriorSwing,.5f,85,.08f,2,"blade_01","blade_02","blade_03"),
                Effect(AudioCue.WarriorSpin,.65f,60,.3f,1,"knifeSlice2"),Effect(AudioCue.WarriorHeavy,.7f,50,.3f,1,"chop"),
                Effect(AudioCue.BladeImpact,.4f,160,.07f,3,"impactMetal_light_000","impactMetal_light_001","impactMetal_medium_000"),
                Effect(AudioCue.MageCharge,.22f,75,.06f,3,"spell_02"),Effect(AudioCue.MageCast,.44f,95,.06f,3,"spell_01","spell_fire_01"),
                Effect(AudioCue.MageBurst,.4f,65,.1f,3,"spell_fire_03"),Effect(AudioCue.MageExplosion,.65f,55,.16f,2,"spell_fire_05"),
                Effect(AudioCue.MagicImpact,.25f,180,.07f,4,"impactGlass_medium_000","impactGlass_medium_001"),
                Effect(AudioCue.WallImpact,.2f,200,.1f,3,"impactGeneric_light_000","impactGeneric_light_001"),
                Effect(AudioCue.PlayerHit,.65f,20,.12f,1,"impactGeneric_light_000"),Effect(AudioCue.PlayerDeath,.65f,10,.3f,1,"impactMetal_heavy_000"),
                Effect(AudioCue.EnemySwing,.25f,190,.08f,3,"knifeSlice","blade_01"),Effect(AudioCue.EnemyHit,.23f,200,.08f,3,"stones_01","stones_02"),
                Effect(AudioCue.EnemyDeath,.32f,190,.1f,3,"chain_01","chain_02"),
                Effect(AudioCue.WarriorWarning,.75f,15,.06f,3,"metalLatch"),Effect(AudioCue.RogueWarning,.7f,15,.06f,3,"knifeSlice"),
                Effect(AudioCue.MageWarning,.5f,15,.06f,3,"spell_02"),Effect(AudioCue.RogueDash,.5f,60,.06f,3,"cloth2"),
                Effect(AudioCue.HeavyImpact,.65f,60,.1f,2,"impactMetal_heavy_000"),
                Effect(AudioCue.Heal,.6f,40,.1f,2,"item_gem_01","item_gem_02"),Effect(AudioCue.KeyPickup,.55f,45,.1f,1,"metalClick"),
                Effect(AudioCue.DoorUnlock,.4f,80,.15f,1,"metalLatch"),Effect(AudioCue.DoorLocked,.4f,100,.5f,1,"metalClick"),
                Effect(AudioCue.DoorOpen,.5f,80,.2f,1,"doorOpen_1","doorOpen_2"),
                Effect(AudioCue.BuffAvailable,.5f,40,.2f,1,"item_gem_01"),Effect(AudioCue.BuffOpen,.4f,75,.1f,1,"open_001"),
                Effect(AudioCue.BuffSelect,.35f,75,.07f,1,"select_001","select_002","select_003"),Effect(AudioCue.BuffConfirm,.5f,40,.15f,1,"confirmation_001","confirmation_002"),
                Effect(AudioCue.Objective,.5f,40,.2f,1,"item_gem_02"),
                Effect(AudioCue.UIHover,.2f,110,.08f,1,"select_001","select_002"),Effect(AudioCue.UIClick,.3f,100,.07f,2,"click_001","click_002"),
                Effect(AudioCue.UIBack,.3f,100,.1f,1,"back_001"),Effect(AudioCue.UIOpen,.3f,100,.1f,1,"open_001"),
                Effect(AudioCue.UIClose,.3f,100,.1f,1,"close_001"),Effect(AudioCue.UIError,.3f,90,.2f,1,"error_001"),
                Effect(AudioCue.Victory,.5f,15,.3f,1,"item_gem_02"),Effect(AudioCue.Defeat,.4f,15,.3f,1,"creak1")
            };
            Directory.CreateDirectory(Path.GetDirectoryName(CatalogPath));AssetDatabase.Refresh();AssetDatabase.CreateAsset(data,CatalogPath);
            File.WriteAllText("Docs/AudioInventory.md",metrics.ToString());
            Inventory();
        }
        LinkMixer(data);Validate(data);AssetDatabase.SaveAssetIfDirty(data);
        Debug.Log("Audio preparado: catalogo persistente e hooks de runtime; nenhuma cena/prefab salvo. Mixer="+(data.mixer!=null?"conectado":"aguarda grupos/parametros manuais; fallback ativo"));
    }
    static AudioSceneData Scene(string path,string music,string ambient,float gain,bool overlap)
    {
        if(AssetDatabase.LoadAssetAtPath<SceneAsset>(path)==null)throw new InvalidOperationException("Cena ausente: "+path);
        return new AudioSceneData{scenePath=path,music=Clip(music),ambience=ambient==null?null:Clip(ambient),ambienceGain=gain,overlapMusicLoop=overlap};
    }
    static AudioCueData Effect(AudioCue cue,float volume,int priority,float interval,int limit,params string[] names)
    {
        bool ui=(int)cue>=(int)AudioCue.BuffAvailable;
        return new AudioCueData{cue=cue,clips=names.Select(n=>Clip(n+".ogg")).ToArray(),bus=ui?AudioBus.UI:AudioBus.SFX,volume=volume,priority=priority,interval=interval,simultaneous=limit,
            spatial=!ui&&cue!=AudioCue.PlayerHit&&cue!=AudioCue.PlayerDeath&&cue!=AudioCue.Heal&&cue!=AudioCue.DoorOpen};
    }
    static void LinkMixer(GameAudioCatalog data)
    {
        var candidates=data.mixer!=null?new[]{data.mixer}:AssetDatabase.FindAssets("t:AudioMixer").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<AudioMixer>).ToArray();
        foreach(var mixer in candidates)
        {
            AudioMixerGroup Group(AudioBus b)=>mixer.FindMatchingGroups(b.ToString()).FirstOrDefault(g=>g.name==b.ToString());
            if(Enum.GetValues(typeof(AudioBus)).Cast<AudioBus>().Any(b=>Group(b)==null||!mixer.GetFloat(b+"Volume",out _)))continue;
            if(data.mixer==mixer&&data.musicGroup!=null&&data.sfxGroup!=null&&data.ambienceGroup!=null&&data.uiGroup!=null)return;
            string backup="UserSettings/UnderdogBackups/Audio_"+DateTime.Now.ToString("yyyyMMdd_HHmmssfff");Directory.CreateDirectory(backup);
            File.Copy(CatalogPath,backup+"/UnderdogAudio.asset");File.Copy(CatalogPath+".meta",backup+"/UnderdogAudio.asset.meta");
            Undo.RecordObject(data,"Connect audio mixer");data.mixer=mixer;data.musicGroup=Group(AudioBus.Music);data.sfxGroup=Group(AudioBus.SFX);data.ambienceGroup=Group(AudioBus.Ambience);data.uiGroup=Group(AudioBus.UI);EditorUtility.SetDirty(data);break;
        }
    }
    public static void Validate(GameAudioCatalog data)
    {
        if(data==null||data.effects==null||data.effects.Select(e=>e.cue).Distinct().Count()!=Enum.GetValues(typeof(AudioCue)).Length||data.effects.Any(e=>e.clips==null||e.clips.Length==0||e.clips.Any(c=>c==null)))throw new InvalidOperationException("Catalogo incompleto/duplicado.");
        if(data.scenes.Length!=4||data.scenes.Any(s=>s.music==null)||data.minibossMusic==null)throw new InvalidOperationException("Trilhas/cenas ausentes.");
        if(data.mixer!=null&&Enum.GetValues(typeof(AudioBus)).Cast<AudioBus>().Any(b=>!data.mixer.GetFloat(b+"Volume",out _)))throw new InvalidOperationException("Exponha os parametros MasterVolume/MusicVolume/SFXVolume/AmbienceVolume/UIVolume.");
        if(data.mixer!=null&&new[]{data.musicGroup,data.sfxGroup,data.ambienceGroup,data.uiGroup}.Any(g=>g==null||g.audioMixer!=data.mixer))throw new InvalidOperationException("Grupos ausentes/de outro Mixer: execute Setup Audio System.");
    }
    [MenuItem("Tools/Underdog/Audio/Validate Audio References")]
    public static void Check(){Validate(AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(CatalogPath));Debug.Log("PASS Audio references.");}
    public static void Inventory()
    {
        var report=new StringBuilder("\n## Cenas salvas — inventario por APIs Unity\n\n");
        foreach(var path in GameplayBalanceSetup.Scenes.Concat(new[]{"Assets/Scenes/MainMenu.unity"}))
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetSceneByPath(path);bool added=!scene.IsValid()||!scene.isLoaded;
            var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(added)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
            try {var roots=scene.GetRootGameObjects();report.AppendLine($"- {path}: listeners={roots.SelectMany(r=>r.GetComponentsInChildren<AudioListener>(true)).Count()}, fontes={roots.SelectMany(r=>r.GetComponentsInChildren<AudioSource>(true)).Count()}; GUI/runtime nao instanciados em Edit Mode.");}
            finally{if(added)EditorSceneManager.CloseScene(scene,true);if(active.IsValid()&&active.isLoaded)UnityEngine.SceneManagement.SceneManager.SetActiveScene(active);}
        }
        report.AppendLine("\nGrupos de AudioMixer existentes: "+AssetDatabase.FindAssets("t:AudioMixer").Length+". Nao foi criado/editado Mixer por YAML/reflection.\n");File.AppendAllText("Docs/AudioInventory.md",report.ToString());
    }
}
