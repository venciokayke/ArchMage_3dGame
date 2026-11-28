using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Batch-only integration test: actual components, real frames, accelerated game clock.
[InitializeOnLoad]
public static class DungeonPlayChecks
{
    const string Key="Underdog.DungeonPlay";
    static int frames;
    static float started, groupStarted;
    static double deadline;
    static Vector3[] positions;
    static EnemyAI[] actors;
    [Serializable] class BuildBackup { public string[] paths; public bool[] enabled; }
    static readonly BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static DungeonPlayChecks(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use batch para esta suite; ela encerra o Editor ao terminar.");
        Directory.CreateDirectory("UserSettings/UnderdogBackups");
        File.Copy("ProjectSettings/EditorBuildSettings.asset","UserSettings/UnderdogBackups/BuildSettingsBeforeDungeonPlay.asset",true);
        SessionState.SetString(Key+"Build",JsonUtility.ToJson(new BuildBackup {
            paths=EditorBuildSettings.scenes.Select(s=>s.path).ToArray(),enabled=EditorBuildSettings.scenes.Select(s=>s.enabled).ToArray() }));
        var scenes=EditorBuildSettings.scenes.Where(s=>s.path!=DungeonGenerator.Destination).ToList();
        scenes.Add(new EditorBuildSettingsScene(DungeonGenerator.Destination,true));EditorBuildSettings.scenes=scenes.ToArray();
        EditorSceneManager.OpenScene(DungeonGenerator.Destination);SessionState.SetInt(Key,1);EditorApplication.EnterPlaymode();
    }
    static void Tick()
    {
        int phase=SessionState.GetInt(Key,0);if(phase==0)return;
        try
        {
            if(!Application.isPlaying)return;
            if(deadline==0)deadline=EditorApplication.timeSinceStartup+240;
            if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Timeout da suite; verificar frames/ondas.");
            frames++;if(frames<20)return;
            Application.runInBackground=true;
            var waves=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            if(waves==null||waves.jogador==null)return;
            if(phase==1||phase==4)
            {
                var ui=UnityEngine.Object.FindFirstObjectByType<GameInterface>();
                Assert(ui!=null&&ui.isActiveAndEnabled,"Abertura direta: GameInterface foi arquivada/desativada; HUD e inicio automatico ausentes.");
                Assert(ui.GetComponent<Canvas>()!=null,"HUD deve ser criado naturalmente pelo Start da interface.");
                Assert(waves.Situacao==WaveManager.Estado.Jogando,"A partida deve iniciar automaticamente sem chamar Iniciar no teste.");
                Assert(waves.jogador.GetComponent<PlayerMovement>().isActiveAndEnabled && waves.jogador.GetComponent<PlayerCombat>().isActiveAndEnabled &&
                    waves.jogador.GetComponent<CharacterController>().enabled && !GamePause.BloqueiaComandos,"Inicio automatico deve liberar movimento e mira antes de qualquer ajuste do teste.");
                if(phase==4)Assert(waves.jogador.GetComponent<PlayerMelee>()!=null,"Guerreiro selecionado pelo GameFlow real.");
                waves.jogador.Vida.aceitaDano=false;Time.timeScale=3;
                CheckMovement(waves.jogador);
                started=Time.time;
                if(phase==1)
                {
                    var cc=waves.jogador.GetComponent<CharacterController>();cc.enabled=false;waves.jogador.transform.position=new Vector3(0,.08f,1);cc.enabled=true;
                    var points=UnityEngine.Object.FindFirstObjectByType<DungeonSpawnDirector>().pontos
                        .Where(t=>Vector3.Distance(t.position,waves.jogador.transform.position)>3).OrderBy(t=>Vector3.SqrMagnitude(t.position-waves.jogador.transform.position)).Take(15).ToArray();
                    actors=points.Select((p,i)=>UnityEngine.Object.Instantiate(i%3==0?waves.basico:i%3==1?waves.rapido:waves.distante,p.position,Quaternion.identity)).ToArray();
                    positions=actors.Select(a=>a.transform.position).ToArray();groupStarted=Time.time;
                    SessionState.SetInt(Key,2);
                }
                else SessionState.SetInt(Key,5);
                return;
            }
            if(phase==2)
            {
                if(Time.time-groupStarted<3)return;
                Assert(actors.Where((a,i)=>a!=null&&Vector3.Distance(a.transform.position,positions[i])>.25f).Any(),"Grupo misto precisa avancar no NavMesh.");
                foreach(var a in actors)if(a!=null)a.GetComponent<Vida>().ReceberDano(100000);
                SessionState.SetInt(Key,3);return;
            }
            if(phase==3||phase==5)
            {
                if(Time.time<=started+.1f)return;
                foreach(var a in UnityEngine.Object.FindObjectsOfType<EnemyAI>())if(!a.Inativo)a.GetComponent<Vida>().ReceberDano(100000);
                if(waves.Situacao==WaveManager.Estado.EscolhendoBuff)
                {waves.EscolherBuff(0);waves.ConfirmarBuff();}
                if(waves.Situacao!=WaveManager.Estado.Vitoria&&waves.Situacao!=WaveManager.Estado.Explorando)return;
                Assert(waves.OndaAtual==waves.ondas.Length&&waves.Eliminados==waves.ondas.Sum(w=>w.basicos+w.rapidos+w.distantes)&&waves.melhorias.EscolhasAplicadas==waves.ondas.Length-1,"Composicao atual de ondas e escolhas intermediarias deve ser respeitada.");
                if(phase==3)
                {
                    File.WriteAllText("Docs/LevelDesign/DungeonPlayChecks.md","# Play Mode automatizado\n\nPASS Mago: abertura direta/inicio automatico/HUD/comandos liberados sem Iniciar artificial; frames reais, movimento/dash por entradas simuladas,colisao com parede,projetil80m/s com passo0.1s,grupo15,ondas/inimigos do perfil atual,escolhas intermediarias e conclusao do encontro.\n");
                    SessionState.SetInt(Key,4);frames=0;UnityEngine.Object.FindFirstObjectByType<GameFlow>().Jogar(1);return;
                }
                File.AppendAllText("Docs/LevelDesign/DungeonPlayChecks.md","\nPASS Guerreiro: selecao/troca pelo GameFlow,HUD/comandos liberados sem Iniciar artificial,move/dash/colisao,ondas/inimigos do perfil atual,escolhas intermediarias e conclusao do encontro. TimeScale3 e mortes simuladas; NAO comprova balanceamento,FPS ou jogabilidade humana.\n");
                Debug.Log("PASS DungeonPlayChecks: Mago/Guerreiro,navegacao15,colisao,composicao configurada de spawns/buffs,2 encontros concluidos.");Finish(0);
            }
        }
        catch(Exception e){Debug.LogException(e);Finish(1);}
    }
    static void CheckMovement(PlayerHp player)
    {
        var movement=player.GetComponent<PlayerMovement>();var cc=player.GetComponent<CharacterController>();
        cc.enabled=false;player.transform.position=new Vector3(-6,.08f,-26);cc.enabled=true;
        var method=typeof(PlayerMovement).GetMethod("AtualizarMovimento",Private);
        for(int i=0;i<10;i++)method.Invoke(movement,new object[]{Vector2.up,false,false,.05f});
        Assert(player.transform.position.z>-25,"Movimentacao normal deve deslocar personagem.");
        cc.enabled=false;player.transform.position=new Vector3(-10.5f,.08f,-25);cc.enabled=true;Physics.SyncTransforms();
        for(int i=0;i<6;i++)method.Invoke(movement,new object[]{Vector2.left,false,i==0,.05f});
        Assert(player.transform.position.x>-11.8f,"Dash nao deve cruzar a parede x=-12.");
        if(player.GetComponent<PlayerMelee>()==null)
        {
            var combat=player.GetComponent<PlayerCombat>();
            var projectile=UnityEngine.Object.Instantiate(combat.projectilePrefab,new Vector3(-10.5f,1,-25),Quaternion.LookRotation(Vector3.left)).GetComponent<Projectile>();
            projectile.Configurar(player.transform,25,80);projectile.Avancar(.1f);
            Assert((bool)typeof(Projectile).GetField("consumido",Private).GetValue(projectile),"Projetil rapido deve colidir com a parede.");
        }
        cc.enabled=false;player.transform.position=new Vector3(-6,.08f,-26);cc.enabled=true;
    }
    static void Finish(int code)
    {
        SessionState.SetInt(Key,0);GamePause.Definir(false);
        var backup=JsonUtility.FromJson<BuildBackup>(SessionState.GetString(Key+"Build","{}"));
        EditorBuildSettings.scenes=backup.paths.Select((p,i)=>new EditorBuildSettingsScene(p,backup.enabled[i])).ToArray();
        File.Copy("UserSettings/UnderdogBackups/BuildSettingsBeforeDungeonPlay.asset","ProjectSettings/EditorBuildSettings.asset",true);
        EditorApplication.Exit(code);
    }
    static void Assert(bool value,string message){if(!value)throw new Exception(message);}
}
