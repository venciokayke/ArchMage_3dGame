using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class InterfacePlayChecks
{
    const string Key="Underdog.InterfacePlay";
    static double deadline;
    static int frames,phase;
    static Vida target;
    static float frozen;
    [Serializable] class BuildBackup {public string[] paths;public bool[] enabled;}
    static InterfacePlayChecks(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Execute fora de Play.");
        var old=EditorBuildSettings.scenes;
        SessionState.SetString(Key+"Build",JsonUtility.ToJson(new BuildBackup{paths=old.Select(s=>s.path).ToArray(),enabled=old.Select(s=>s.enabled).ToArray()}));
        GameInterfaceChecks.Run();
        var definition=AssetDatabase.LoadAssetAtPath<GameDefinition>(File.ReadAllText("Temp/InterfaceClasses/definition.txt"));
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(definition.cenaMenu,true),new EditorBuildSettingsScene(definition.cenaArena,true)};
        EditorSceneManager.OpenScene(definition.cenaMenu);
        SessionState.SetInt(Key,1);EditorApplication.EnterPlaymode();
    }
    static void Next(int step){phase=step;SessionState.SetInt(Key,step);frames=0;deadline=EditorApplication.timeSinceStartup+90;}
    static void Click(string name)
    {
        var button=UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>().First(b=>b.name==name&&b.gameObject.activeInHierarchy);button.onClick.Invoke();
    }
    static void Tick()
    {
        int saved=SessionState.GetInt(Key,0);if(saved==0)return;
        if(saved==99&&!EditorApplication.isPlayingOrWillChangePlaymode){Finish(0);return;}
        if(!EditorApplication.isPlaying)return;
        if(phase==0){phase=saved;deadline=EditorApplication.timeSinceStartup+90;Time.captureDeltaTime=1f/60;}
        try
        {
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout na fase "+phase);
            frames++;if(frames<10)return;
            var manager=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            if(phase==1){Capture("menu");Capture("menu1080",1920,1080);Click("Configurações");Capture("settings");Click("Voltar");Click("Jogar");Click("Guerreiro");Click("Iniciar partida");Next(2);return;}
            if(phase==2)
            {
                if(manager==null||manager.Situacao!=WaveManager.Estado.Jogando)return;
                Assert(manager.jogador.GetComponent<PlayerMelee>()!=null&&manager.jogador.Vida.vidaMaxima==175,"Classe Guerreiro inicializada.");
                Assert(UnityEngine.Object.FindObjectsOfType<PlayerHp>().Length==1,"Somente um jogador.");manager.StopAllCoroutines();manager.jogador.Vida.aceitaDano=false;
                Capture("hud");
                var dummy=new GameObject("Melee target");dummy.AddComponent<CapsuleCollider>().center=Vector3.up;target=dummy.AddComponent<Vida>();target.DefinirMaximo(500,true);
                Next(3);return;
            }
            if(phase>=3&&phase<=5)
            {
                target.transform.position=manager.jogador.transform.position+manager.jogador.transform.forward*1.4f;Physics.SyncTransforms();
                if(frames==10)typeof(PlayerCombat).GetMethod("SolicitarAtaque",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(manager.jogador.GetComponent<PlayerCombat>(),new object[]{phase-3});
                if(phase==4&&frames==20)
                {
                    var life=manager.jogador.Vida;life.aceitaDano=true;life.invulnerabilidade=0;
                    float before=life.VidaAtual;life.ReceberDano(50);Assert(Mathf.Abs(before-life.VidaAtual-20)<0.001f,"Defesa real do giro deve reduzir 50 para 20.");life.aceitaDano=false;
                    Assert(manager.jogador.GetComponent<PlayerMelee>().EmGiro,"Giro precisa continuar durante preparo.");
                }
                if(phase==4&&frames==35)Capture("giro_defesa");
                if(frames<180)return;
                float expected=phase==3?470:phase==4?425:345;
                Assert(Mathf.Approximately(target.VidaAtual,expected),"Evento real da habilidade "+(phase-3)+": HP esperado "+expected+", atual "+target.VidaAtual);
                if(phase==5){GamePause.Definir(true);frozen=Time.time;}Next(phase+1);return;
            }
            if(phase==6)
            {
                Assert(GamePause.Pausado&&Time.time==frozen,"Tempo suspenso.");
                typeof(PlayerCombat).GetMethod("SolicitarAtaque",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(manager.jogador.GetComponent<PlayerCombat>(),new object[]{0});
                Assert(target.VidaAtual==345,"Pausa sem dano.");
                var ui=UnityEngine.Object.FindFirstObjectByType<GameInterface>();
                var panel=(GameObject)typeof(GameInterface).GetField("pause",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(ui);
                typeof(GameInterface).GetMethod("Show",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(ui,new object[]{panel});Capture("pause");Click("Continuar");Assert(!GamePause.Pausado,"Botao Continuar deve restaurar jogo.");
                manager.Reiniciar();Next(7);return;
            }
            if(phase==7)
            {
                Assert(manager.jogador.GetComponent<PlayerMelee>()!=null&&manager.jogador.Vida.VidaAtual==175,"Reinicio mantem classe e restaura vida.");
                Assert(manager.jogador.Vida.ProtecaoAtual==0,"Reinicio limpa defesa.");
                Assert(manager.melhorias.EscolhasAplicadas==0&&manager.Eliminados==0,"Reinicio sem buffs/contadores residuais.");
                UnityEngine.Object.FindFirstObjectByType<GameFlow>().Voltar();Next(8);return;
            }
            if(phase==8){Click("Jogar");Click("Mago");Click("Iniciar partida");Next(9);return;}
            if(phase==9)
            {
                Assert(manager.jogador.GetComponent<PlayerMelee>()==null&&manager.jogador.Vida.vidaMaxima==100,"Troca para Mago sem atributos residuais.");
                manager.jogador.Vida.ReceberDano(10000);Next(10);return;
            }
            if(phase==10)
            {
                Assert(manager.Situacao==WaveManager.Estado.Derrota,"Derrota preservada.");Click("Menu principal");Next(11);return;
            }
            if(phase==11)
            {
                Assert(UnityEngine.Object.FindFirstObjectByType<GameFlow>().menu&&Time.timeScale==1,"Retorno limpo ao menu.");
                Debug.Log("PASS Interface Play: menu/botoes, Guerreiro, eventos reais combo/circular/pesado, pausa, reinicio sem residuos, Mago, derrota e retorno ao menu.");
                foreach(var root in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())UnityEngine.Object.Destroy(root);
                Next(12);return;
            }
            if(phase==12){BuffChecks.Run();Next(13);return;}
            if(phase==13){if(BuffChecks.Running)return;Assert(BuffChecks.Passed,"Regressao de buffs/cinco ondas.");SurvivalChecks.PlayChecks();Next(14);return;}
            if(phase==14){if(SurvivalChecks.Running)return;Assert(SurvivalChecks.Passed,"Regressao de sobrevivencia/Mago.");CombatExpansionChecks.Run();Next(15);return;}
            if(phase==15){if(CombatExpansionChecks.Running)return;Assert(CombatExpansionChecks.Passed,"Regressao de especiais.");EnemyNavigationChecks.Run();Next(16);return;}
            if(phase==16){if(EnemyNavigationChecks.Running)return;Assert(EnemyNavigationChecks.Passed,"Regressao de IA coletiva.");PlayerMovementChecks.Run();Debug.Log("PASS Interface Regressions: buffs/cinco ondas, sobrevivencia, especiais, navegacao e movimentacao/stamina.");Time.captureDeltaTime=0;Next(99);EditorApplication.ExitPlaymode();}
        }
        catch(Exception error){Debug.LogException(error);Finish(1);}
    }
    static void Finish(int code)
    {
        var backup=JsonUtility.FromJson<BuildBackup>(SessionState.GetString(Key+"Build","{}"));
        if(backup.paths!=null)EditorBuildSettings.scenes=backup.paths.Select((p,i)=>new EditorBuildSettingsScene(p,backup.enabled[i])).ToArray();
        SessionState.SetInt(Key,0);GamePause.Definir(false);EditorApplication.Exit(code);
    }
    static void Assert(bool condition,string message){if(!condition)throw new Exception(message);}
    static void Capture(string name,int width=1280,int height=720)
    {
        if(!Environment.GetCommandLineArgs().Contains("-polish-captures"))return;
        var camera=Camera.main;var ui=UnityEngine.Object.FindFirstObjectByType<GameInterface>();if(camera==null||ui==null)return;
        var canvas=ui.GetComponent<Canvas>();var mode=canvas.renderMode;var oldCamera=canvas.worldCamera;float plane=canvas.planeDistance;
        var target=new RenderTexture(width,height,24);var oldTarget=camera.targetTexture;var oldActive=RenderTexture.active;
        var texture=new Texture2D(width,height,TextureFormat.RGB24,false);
        try
        {
            camera.targetTexture=target;canvas.renderMode=RenderMode.ScreenSpaceCamera;canvas.worldCamera=camera;canvas.planeDistance=1;Canvas.ForceUpdateCanvases();
            camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
            Directory.CreateDirectory("ValidationCaptures");File.WriteAllBytes("ValidationCaptures/"+name+".png",texture.EncodeToPNG());
        }
        finally{canvas.renderMode=mode;canvas.worldCamera=oldCamera;canvas.planeDistance=plane;camera.targetTexture=oldTarget;RenderTexture.active=oldActive;UnityEngine.Object.DestroyImmediate(texture);UnityEngine.Object.DestroyImmediate(target);}
    }
}
