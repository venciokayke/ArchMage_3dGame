using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// Real Play Mode/scene loads; deaths, movement and buff choices are driven by the fixture.
[InitializeOnLoad]
public static class MapProgressionPlayChecks
{
    const string Key="Underdog.ProgressionPlay";
    const string Report="Docs/LevelDesign/ProgressionPlayChecks.md";
    static readonly string[] Maps={MapProgressionSetup.Tutorial,DungeonGenerator.Destination,MapProgressionSetup.Courtyard};
    static int classe,map,phase,spawned,buffsApplied;
    static bool initialized;
    static bool movimentouNoCountdown;
    static int[] expectedBuffs;
    static float expectedHP,expectedMax,expectedDamage,expectedSpeed,expectedCooldown,expectedResistance;
    static double deadline;
    static MapProgressionPlayChecks(){EditorApplication.update+=Tick;deadline=EditorApplication.timeSinceStartup+600;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite exclusiva da copia isolada batch; encerra o Editor.");
        SessionState.SetBool(Key,true);File.WriteAllText(Report,"# Progressão — Play Mode automatizado\n\nUnity2022.3.62f3. Entrada via menu, três cenas, duas classes.\n");
        EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false))return;
        try
        {
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout na fase "+phase+", mapa "+map+", classe "+classe);
            if(!Application.isPlaying)return;
            var flow=UnityEngine.Object.FindFirstObjectByType<GameFlow>();if(flow==null)return;
            if(phase==0)
            {
                if(!flow.menu||UnityEngine.Object.FindFirstObjectByType<Canvas>()==null)return;
                Assert(GameFlow.Classe==0,"Voltar ao menu deve limpar a classe anterior.");
                map=0;expectedBuffs=null;initialized=false;phase=1;flow.Jogar(classe);return;
            }
            var waves=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            if(phase==6)
            {
                if(waves==null||waves.Situacao!=WaveManager.Estado.Jogando)return;
                Assert(waves.gameObject.scene.path==Maps[0]&&waves.jogador.GetComponent<PlayerMelee>()!=null,"Reiniciar deve voltar ao tutorial com Guerreiro.");
                Assert(waves.melhorias.EscolhasAplicadas==0&&waves.jogador.Vida.VidaAtual==waves.jogador.Vida.vidaMaxima,"Reiniciar deixou atributos residuais.");
                File.AppendAllText(Report,"\nPASS reinício: tutorial, classe mantida, vida cheia e buffs removidos.\n");
                phase=7;flow.Voltar();return;
            }
            if(phase==7)
            {
                if(!flow.menu)return;
                Assert(GameFlow.Classe==0&&Time.timeScale==1,"Menu deixou estado de partida/pausa.");
                Assert(spawned==250&&buffsApplied==18,"Totais de inimigos/melhorias divergiram.");
                File.AppendAllText(Report,$"\nPASS total: {spawned} eliminações, {buffsApplied} escolhas confirmadas, duas vitórias finais.\n\nTimeScale3, dano/movimento/seleções simulados pela fixture. Valida integração real em Play/SceneManager; não comprova entrada física, beleza, FPS ou balanceamento.\n");
                Debug.Log("PASS MapProgressionPlayChecks: duas classes,tres mapas,250 inimigos,18 buffs,chaves,portas,persistencia,pausa,reinicio e menu.");Finish(0);return;
            }
            if(waves==null||waves.gameObject.scene.path!=Maps[map]||waves.Situacao==WaveManager.Estado.Inicio)return;
            if(!initialized)
            {
                Assert(waves.Situacao==WaveManager.Estado.Jogando,"Partida nao iniciou naturalmente.");
                Assert((waves.jogador.GetComponent<PlayerMelee>()!=null)==(classe==1),"Classe errada na nova cena.");
                Assert(waves.jogador.GetComponent<PlayerMovement>().enabled&&waves.jogador.GetComponent<PlayerCombat>().enabled,"Comandos desabilitados.");
                if(expectedBuffs==null)Assert(waves.melhorias.EscolhasAplicadas==0,"Nova partida reteve buffs.");
                else
                {
                    Assert(expectedBuffs.SequenceEqual(waves.melhorias.ExportarAcumulos()),"Acumulos nao persistiram.");
                    var hp=waves.jogador.Vida;var combat=waves.jogador.GetComponent<PlayerCombat>();
                    Assert(Mathf.Abs(hp.VidaAtual-expectedHP)<.01f&&hp.vidaMaxima==expectedMax,"Vida atual/maxima nao persistiu.");
                    Assert(Mathf.Abs(combat.danoPrimario-expectedDamage)<.01f&&Mathf.Abs(combat.cooldown-expectedCooldown)<.001f&&Mathf.Abs(hp.reducaoDano-expectedResistance)<.001f,"Atributos de combate/resistencia divergem.");
                    Assert(Mathf.Abs(waves.jogador.GetComponent<PlayerMovement>().velocidade-expectedSpeed)<.001f,"Velocidade foi multiplicada novamente.");
                    Assert(waves.jogador.GetComponent<PlayerCombat>().TiroExplosivoHabilitado==(classe==0&&expectedBuffs[6]>0),"Buff de magia nao persistiu corretamente.");
                }
                Time.timeScale=3;waves.intervaloSpawn=.1f;
                waves.jogador.Vida.invulnerabilidade=0;waves.jogador.Vida.ReceberDano(11);waves.jogador.Vida.aceitaDano=false;
                initialized=true;movimentouNoCountdown=false;
            }
            if(phase==1)
            {
                foreach(var enemy in UnityEngine.Object.FindObjectsOfType<EnemyAI>())
                {
                    var life=enemy.GetComponent<Vida>();if(life.EstaMorto)continue;
                    life.invulnerabilidade=0;life.ReceberDano(10000);spawned++;
                }
                if(waves.Situacao==WaveManager.Estado.EscolhendoBuff)
                {
                    var buffs=waves.melhorias;
                    if(buffs.Selecionado<0&&buffs.PodeSelecionar)
                    {int count=buffs.EscolhasAplicadas;int choice=classe==0?Array.FindIndex(buffs.Ofertas.ToArray(),d=>d.tipo==TipoBuff.ProjetilExplosivo):-1;waves.EscolherBuff(choice>=0?choice:0);Assert(buffs.EscolhasAplicadas==count,"Selecao aplicou buff sem confirmar.");}
                    else if(buffs.PodeConfirmar)
                    {
                        waves.ConfirmarBuff();buffsApplied++;
                        Assert(waves.jogador.GetComponent<PlayerMovement>().enabled&&waves.jogador.GetComponent<PlayerCombat>().enabled,"Confirmar nao liberou os comandos.");
                        Assert(GamePause.BloqueiaCombate,"Clique da interface deve continuar protegido.");
                    }
                }
                if(waves.Situacao==WaveManager.Estado.PreparandoOnda&&!movimentouNoCountdown&&!GamePause.BloqueiaComandos&&!GamePause.BloqueiaCombate)
                {
                    var movement=waves.jogador.GetComponent<PlayerMovement>();var before=movement.transform.position;
                    var method=typeof(PlayerMovement).GetMethod("AtualizarMovimento",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                    for(int n=0;n<6;n++)method.Invoke(movement,new object[]{Vector2.right,false,false,.05f});
                    Assert(Vector3.Distance(before,movement.transform.position)>.05f&&waves.Restantes==0&&!waves.Surgindo,"Nao moveu durante countdown ou antecipou spawn.");movimentouNoCountdown=true;
                }
                if(map<2&&waves.Situacao==WaveManager.Estado.Explorando)
                {
                    Assert(waves.Eliminados==(map==0?4:43)&&waves.OndaAtual==(map==0?1:5)&&waves.Restantes==0,"Progressao do mapa divergiu.");
                    Assert(map==0||movimentouNoCountdown,"Countdown nao testou movimento fisico.");
                    Assert(waves.saida.Liberada&&waves.saida.chave.gameObject.activeSelf&&!waves.saida.ComChave,"Chave nao liberou ao concluir.");
                    Assert(!waves.saida.TentarEntrar(),"Entrou sem chave.");
                    Move(waves.jogador,waves.saida.chave.position);phase=2;
                }
                if(map==2&&waves.Situacao==WaveManager.Estado.Vitoria)
                {
                    Assert(waves.Eliminados==78&&waves.melhorias.EscolhasAplicadas==9,"Vitória/buffs do ultimo mapa incorretos.");
                    Assert(movimentouNoCountdown,"Patio nao testou movimento no countdown.");
                    File.AppendAllText(Report,$"\nPASS classe {classe}: três mapas/1+5+5 ondas,125 eliminações,9 melhorias,vitória somente no último.\n");
                    if(classe==0){classe=1;phase=0;flow.Voltar();}
                    else {GamePause.Definir(true);phase=6;waves.Reiniciar();}
                }
                return;
            }
            if(phase==2)
            {
                if(!waves.saida.ComChave)return;
                Assert(!waves.saida.chave.gameObject.activeSelf,"Modelo da chave deve ocultar ao recolher.");
                Move(waves.jogador,waves.saida.porta.position+Vector3.back*2);GamePause.Definir(true);
                Assert(!waves.saida.TentarEntrar(),"Porta aceitou entrada durante pausa.");
                GamePause.Definir(false);phase=3;return;
            }
            if(phase==3)
            {
                if(GamePause.BloqueiaComandos)return;
                expectedBuffs=waves.melhorias.ExportarAcumulos();expectedHP=waves.jogador.Vida.VidaAtual;expectedMax=waves.jogador.Vida.vidaMaxima;
                var combat=waves.jogador.GetComponent<PlayerCombat>();expectedDamage=combat.danoPrimario;expectedCooldown=combat.cooldown;expectedResistance=waves.jogador.Vida.reducaoDano;
                expectedSpeed=waves.jogador.GetComponent<PlayerMovement>().velocidade;
                Assert(waves.saida.TentarEntrar(),"Porta com chave nao carregou cena.");
                File.AppendAllText(Report,$"\nPASS classe {classe}, mapa {map}: saída após {waves.ondas.Length} onda(s),coleta,bloqueio sem chave/pausado,SceneManager real.\n");
                map++;initialized=false;phase=1;
            }
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e+"\n");Finish(1);}
    }
    static void Move(PlayerHp player,Vector3 position)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;position.y=.08f;player.transform.position=position;cc.enabled=true;Physics.SyncTransforms();}
    static void Finish(int code){SessionState.SetBool(Key,false);GamePause.Definir(false);EditorApplication.Exit(code);}
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
