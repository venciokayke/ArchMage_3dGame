using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class AudioChecks
{
    const string Key="Underdog.AudioChecks";
    static IEnumerator suite;static double deadline;
    [Serializable] class Prefs {public Entry[] entries;}
    [Serializable] class Entry {public string key;public bool exists;public float value;}
    static AudioChecks(){EditorApplication.update+=Tick;}
    public static void Edit()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia isolada.");
        var protectedFiles=GameplayBalanceSetup.Scenes.Concat(new[]{"Assets/Scenes/MainMenu.unity","Assets/Prefabs/Players/Warrior.prefab","ProjectSettings/EditorBuildSettings.asset"}).ToDictionary(p=>p,File.ReadAllBytes);
        AudioSetup.Prepare();var data=AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(AudioSetup.CatalogPath);AudioSetup.Validate(data);RequireMixer(data);
        var files=Directory.GetFiles("Assets/Audio","*",SearchOption.AllDirectories).ToDictionary(p=>p,File.ReadAllBytes);AudioSetup.Prepare();
        Assert(files.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&protectedFiles.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Setup alterou arquivo protegido ou nao e idempotente.");
        Assert(!Directory.GetFiles("Assets/Audio","*.zip",SearchOption.AllDirectories).Any()&&!Directory.GetFiles("Assets/Audio","heavy_dungeon_bpm160.mp3",SearchOption.AllDirectories).Any(),"ZIP/Heavy duplicado importado.");
        foreach(var guid in AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Audio"}))
        {
            var path=AssetDatabase.GUIDToAssetPath(guid);var importer=(AudioImporter)AssetImporter.GetAtPath(path);bool longForm=path.Contains("/Music/")||path.Contains("/Ambience/");
            Assert(importer.defaultSampleSettings.loadType==(longForm?AudioClipLoadType.Streaming:AudioClipLoadType.DecompressOnLoad),"LoadType incorreto: "+path);
            Assert(!longForm||!importer.forceToMono,"Trilha perdeu estereo.");
        }
        Assert(UnderdogAudio.Decibels(0)==-80&&UnderdogAudio.Decibels(1)==0&&Mathf.Abs(UnderdogAudio.Decibels(.5f)+6.0206f)<.001f,"Conversao linear/dB incorreta.");
        File.WriteAllText("Docs/AudioChecks.md","# CP39 — verificacoes de audio\n\nPASS Edit Mode2022.3.62f3: catalogo/40eventos/4cenas/boss,reimportacao streaming/mono,sem ZIP/Heavy duplicado,idempotencia e cenas/prefabs/Warrior/build protegidos. Mixer="+(data.mixer!=null?"conectado":"pendente de criacao manual dos grupos;fallback")+". Nao valida audicao ou desempenho de build.\n");
        Debug.Log("PASS Audio Edit: catalogo,importers,idempotencia,protecao,conversao dB; Mixer="+(data.mixer!=null));
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite encerra Editor;use copia.");
        var keys=new[]{"Underdog.Volume","Underdog.Audio.Music","Underdog.Audio.SFX","Underdog.Audio.Ambience","Underdog.Audio.UI"};
        SessionState.SetString(Key+"Prefs",JsonUtility.ToJson(new Prefs{entries=keys.Select(k=>new Entry{key=k,exists=PlayerPrefs.HasKey(k),value=PlayerPrefs.GetFloat(k)}).ToArray()}));
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorApplication.isPlaying=true;
    }
    public static void Build()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Build de verificacao exclusivo da copia isolada.");
        string project=Path.GetDirectoryName(Application.dataPath);var parent=Directory.GetParent(project);
        if(parent==null||parent.Name!="UserSettings")throw new InvalidOperationException("Use projeto isolado sob UserSettings.");
        string buildRoot=Path.GetFullPath(Path.Combine(parent.Parent.FullName,"Builds"));string folder=Path.GetFullPath(Path.Combine(buildRoot,"CP39AudioVerification"));
        if(!folder.StartsWith(buildRoot+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException("Destino fora do workspace de builds.");
        Directory.CreateDirectory(folder);
        var data=AssetDatabase.LoadAssetAtPath<GameAudioCatalog>(AudioSetup.CatalogPath);AudioSetup.Validate(data);RequireMixer(data);
        long editorMemory=AssetDatabase.FindAssets("t:AudioClip",new[]{"Assets/Audio"}).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).Sum(c=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(c));
        var scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).Distinct().ToArray();
        Assert(new[]{"Assets/Scenes/MainMenu.unity"}.Concat(GameplayBalanceSetup.Scenes).All(scenes.Contains),"Build Settings nao incluem menu e tres mapas.");
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=scenes,target=BuildTarget.StandaloneWindows64,locationPathName=Path.Combine(folder,"Underdog3D.exe"),options=BuildOptions.DetailedBuildReport|BuildOptions.CleanBuildCache});
        if(report==null||report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new InvalidOperationException("Build falhou;veja log de BuildPipeline.");
        ulong packed=0;foreach(var p in report.packedAssets)foreach(var c in p.contents)if(c.sourceAssetPath.StartsWith("Assets/Audio/",StringComparison.Ordinal))packed+=c.packedSize;
        Assert(packed>0,"Build sem inventario de audio: dados precisam ser reconstruidos.");
        File.WriteAllText("Docs/AudioBuild.md",$"# CP39 — build de verificacao Windows64\n\nPASS BuildPipeline2022.3.62f3: menu e tres mapas,resultado={report.summary.result},erros={report.summary.totalErrors},avisos={report.summary.totalWarnings}.\n\n- Build total: {report.summary.totalSize} bytes.\n- Conteudo atribuido a Assets/Audio em PackedAssets: {packed} bytes (nao mede DSP ou memoria residente no Player).\n- Memoria de AudioClips carregados no Editor antes do build: {editorMemory} bytes; nao representa pico de streaming/vozes em dispositivo.\n- Mixer no catalogo: {(data.mixer!=null?"conectado":"fallback,aguarda grupos manuais")}.\n- Saida temporaria: Builds/CP39AudioVerification,fora do commit.\n\nBuild compilado,nao executado/audicionado. ProfilerAudio/DSP/FPS/memoria em Player/hardware e escuta humana continuam pendentes.\n");
        Debug.Log("PASS Audio Build: bytes="+report.summary.totalSize+",audioPacked="+packed+",editorClipMemory="+editorMemory);
        var warnings=new System.Text.StringBuilder("\n## Avisos do BuildReport\n\n");
        foreach(var step in report.steps)foreach(var message in step.messages)if(message.type==LogType.Warning)warnings.AppendLine("- "+step.name+": "+message.content);
        File.AppendAllText("Docs/AudioBuild.md",warnings.ToString());
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(suite==null){suite=Suite();deadline=EditorApplication.timeSinceStartup+90;}
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout de audio.");
            if(suite.MoveNext())return;
            File.AppendAllText("Docs/AudioChecks.md","\nPASS Play guiado: bootstrap menu/cena direta,manager/listener unicos,loop sem reinicio por estado irrelevante,pool24/25solicitacoes/prioridade/variacao,handles cancelados,pausa/recompensa/UI,5sliders/volumes persistidos/mute0,transicao de cena e propriedade do listener proxima ao jogador. DSP audivel/Profiler/build e escuta humana nao verificados.\n");
            Debug.Log("PASS Audio Play: pool,prioridade,pausa/UI,persistencia,5sliders,mute0,musica/listener/cena direta.");Finish(0);
        }
        catch(Exception error){Debug.LogException(error);Finish(1);}
    }
    static IEnumerator Suite()
    {
        int frame=Time.frameCount;while(UnderdogAudio.Instance==null||Time.frameCount<frame+3)yield return null;
        var audio=UnderdogAudio.Instance;RequireMixer(audio.catalog);
        Assert(UnityEngine.Object.FindObjectsOfType<UnderdogAudio>().Length==1&&UnityEngine.Object.FindObjectsOfType<AudioListener>().Count(l=>l.enabled)==1,"Manager/listener duplicado.");
        Assert(audio.RequestedMusic==audio.catalog.scenes[0].music,"Menu sem trilha.");int starts=audio.MusicStarts;
        audio.SetMusic(audio.RequestedMusic);audio.SetMusic(audio.RequestedMusic);Assert(audio.MusicStarts==starts,"Mesma musica reiniciou.");
        var ui=UnityEngine.Object.FindFirstObjectByType<GameInterface>();Assert(ui.GetComponentsInChildren<UnityEngine.UI.Slider>(true).Length==5,"Cinco volumes nao integrados.");
        foreach(AudioBus bus in Enum.GetValues(typeof(AudioBus)))
        {
            UnderdogAudio.SetVolume(bus,.7f);Assert(Mathf.Approximately(UnderdogAudio.GetVolume(bus),.7f),"Volume nao persistiu.");
            if(audio.catalog.mixer!=null)
                Assert(audio.MixerReady&&audio.catalog.mixer.GetFloat(bus+"Volume",out float db)&&Mathf.Abs(db-UnderdogAudio.Decibels(.7f))<.001f,"Parametro do Mixer nao recebeu volume: "+bus);
        }
        if(audio.catalog.mixer!=null)
        {
            Assert(Mathf.Approximately(AudioListener.volume,1),"Master aplicado duas vezes com Mixer.");
            Assert(audio.GetComponentsInChildren<AudioSource>().Where(s=>s.name.StartsWith("Music ")).All(s=>s.outputAudioMixerGroup==audio.catalog.musicGroup),"Musica sem roteamento.");
            Assert(audio.GetComponentsInChildren<AudioSource>().Single(s=>s.name=="Ambience").outputAudioMixerGroup==audio.catalog.ambienceGroup,"Ambiente sem roteamento.");
            foreach(var cue in new[]{AudioCue.Dash,AudioCue.UIError})
            {
                int handle=UnderdogAudio.Play(cue,Vector3.zero);Assert(handle!=0,"Teste de roteamento sem voz.");
                var definition=audio.catalog.effects.Single(e=>e.cue==cue);
                Assert(audio.GetComponentsInChildren<AudioSource>().Any(s=>s.clip!=null&&definition.clips.Contains(s.clip)&&s.outputAudioMixerGroup==audio.catalog.Group(definition.bus)),"Efeito sem roteamento: "+cue);
                UnderdogAudio.Stop(handle);
            }
        }
        var musicSlider=ui.GetComponentsInChildren<UnityEngine.UI.Slider>(true).Single(s=>s.name=="MusicVolume");musicSlider.value=.42f;Assert(Mathf.Approximately(UnderdogAudio.GetVolume(AudioBus.Music),.42f),"Slider nao controla musica.");
        var caster=new GameObject("Player audio priority");caster.AddComponent<PlayerHp>();
        var cast=audio.catalog.effects.Single(d=>d.cue==AudioCue.MageCast);int castLimit=cast.simultaneous;cast.simultaneous=1;
        int enemyCast=UnderdogAudio.Play(AudioCue.MageCast,Vector3.zero),playerCast=UnderdogAudio.Play(AudioCue.MageCast,Vector3.zero,caster.transform);
        Assert(enemyCast!=0&&playerCast!=0,"Som do jogador foi encoberto pelo mesmo evento de um inimigo.");
        UnderdogAudio.Stop(enemyCast);UnderdogAudio.Stop(playerCast);cast.simultaneous=castLimit;UnityEngine.Object.DestroyImmediate(caster);
        var e=audio.catalog.effects.Single(d=>d.cue==AudioCue.EnemyHit);float interval=e.interval;int limit=e.simultaneous;e.interval=0;e.simultaneous=32;
        int[] handles=new int[25];AudioClip previous=null;
        var randomState=UnityEngine.Random.state;float expectedRandom=UnityEngine.Random.value;UnityEngine.Random.state=randomState;
        for(int i=0;i<25;i++){handles[i]=UnderdogAudio.Play(AudioCue.EnemyHit,Vector3.zero);if(handles[i]!=0){Assert(audio.LastSound!=previous,"Variante repetida consecutivamente.");previous=audio.LastSound;}}
        Assert(audio.ActiveVoices<=24&&handles.Count(h=>h!=0)==24,"Pool ultrapassou limite ou perdeu vozes livres.");
        Assert(UnityEngine.Random.value==expectedRandom,"Variacoes de audio alteraram RNG do gameplay.");UnityEngine.Random.state=randomState;
        int warning=UnderdogAudio.Play(AudioCue.WarriorWarning,Vector3.zero);Assert(warning!=0&&audio.ActiveVoices==24,"Aviso prioritario nao substituiu impacto.");
        foreach(var h in handles)UnderdogAudio.Stop(h);UnderdogAudio.Stop(warning);e.interval=interval;e.simultaneous=limit;
        var actor=new GameObject("Audio handle owner");int charge=UnderdogAudio.Play(AudioCue.MageCharge,Vector3.zero,actor.transform,true,true);Assert(charge!=0,"Preparo sem voz.");
        GamePause.Definir(true);yield return null;yield return null;
        Assert(UnderdogAudio.Play(AudioCue.MageCast,Vector3.zero)==0&&UnderdogAudio.Play(AudioCue.UIClick,Vector3.zero)!=0,"Pausa deve bloquear gameplay e permitir UI.");
        UnderdogAudio.StopActor(actor.transform);GamePause.Definir(false);UnderdogAudio.Stop(charge);UnityEngine.Object.DestroyImmediate(actor);yield return null;
        GamePause.Recompensa(true);Assert(UnderdogAudio.Play(AudioCue.EnemySwing,Vector3.zero)==0&&UnderdogAudio.Play(AudioCue.BuffOpen,Vector3.zero)!=0,"Recompensa bloqueou UI ou permitiu combate.");GamePause.Recompensa(false);
        UnderdogAudio.SetVolume(AudioBus.Music,0);frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        Assert(audio.GetComponentsInChildren<AudioSource>().Where(s=>s.name.StartsWith("Music ")).All(s=>s.mute),"Volume0 nao silenciou musica.");UnderdogAudio.SetVolume(AudioBus.Music,.35f);
        var duplicate=new GameObject("Duplicate audio");duplicate.SetActive(false);duplicate.AddComponent<UnderdogAudio>().catalog=audio.catalog;duplicate.SetActive(true);frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        Assert(UnityEngine.Object.FindObjectsOfType<UnderdogAudio>().Length==1,"Manager duplicou.");
        UnityEngine.SceneManagement.SceneManager.LoadScene(MapProgressionSetup.Tutorial);frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        Assert(UnderdogAudio.Instance==audio&&audio.RequestedMusic==audio.catalog.scenes[1].music,"Cena direta perdeu manager/musica.");
        Assert(UnityEngine.Object.FindObjectsOfType<AudioListener>().Count(l=>l.enabled)==1,"Cena direta duplicou listener.");
        var match=UnityEngine.Object.FindFirstObjectByType<WaveManager>();var listener=UnityEngine.Object.FindObjectsOfType<AudioListener>().Single(l=>l.enabled);
        Assert(Vector3.Distance(listener.transform.position,match.jogador.transform.position+Vector3.up)<.1f,"Listener distante do jogador.");
        Assert(Mathf.Approximately(UnderdogAudio.GetVolume(AudioBus.UI),.7f),"Transicao perdeu volume.");
        match.Iniciar();var movement=match.jogador.GetComponent<PlayerMovement>();
        var move=typeof(PlayerMovement).GetMethod("AtualizarMovimento",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        int steps=audio.Count(AudioCue.Footstep);
        for(int i=0;i<4;i++){move.Invoke(movement,new object[]{new Vector2(1,0),false,false,.1f});frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;}
        Assert(audio.Count(AudioCue.Footstep)>steps,"Deslocamento real no piso nao produziu passos.");
        movement.enabled=false;steps=audio.Count(AudioCue.Footstep);float until=Time.unscaledTime+.12f;while(Time.unscaledTime<until)yield return null;
        Assert(audio.Count(AudioCue.Footstep)==steps,"Passos continuaram parado/desativado.");
    }
    static void Finish(int result)
    {
        var prefs=JsonUtility.FromJson<Prefs>(SessionState.GetString(Key+"Prefs","{}"));
        if(prefs.entries!=null)foreach(var p in prefs.entries){if(p.exists)PlayerPrefs.SetFloat(p.key,p.value);else PlayerPrefs.DeleteKey(p.key);}PlayerPrefs.Save();
        SessionState.SetBool(Key,false);GamePause.Limpar();EditorApplication.Exit(result);
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void RequireMixer(GameAudioCatalog data)
    {
        if(Environment.GetCommandLineArgs().Contains("-underdog-require-mixer"))
            Assert(data.mixer!=null,"Esta verificacao exige Mixer conectado;fallback nao aceito.");
    }
}
