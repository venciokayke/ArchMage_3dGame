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
    static int classe,map,phase,spawned,buffsApplied,elites;
    static int frameElite=-1;
    static bool initialized;
    static bool congelouNoCountdown;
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
                Assert(waves.melhorias.EscolhasAplicadas==0&&waves.Eliminados==0&&GameFlow.EliminadosAnteriores==0&&!GamePause.EmRecompensa&&Time.timeScale==1&&waves.jogador.Vida.VidaAtual==waves.jogador.Vida.vidaMaxima,"Reiniciar deixou atributos residuais.");
                File.AppendAllText(Report,"\nPASS reinício: tutorial, classe mantida, vida cheia e buffs removidos.\n");
                phase=7;flow.Voltar();return;
            }
            if(phase==7)
            {
                if(!flow.menu)return;
                Assert(GameFlow.Classe==0&&Time.timeScale==1,"Menu deixou estado de partida/pausa.");
                Assert(spawned==190&&buffsApplied==12&&elites==4,"Totais de inimigos/melhorias divergiram.");
                File.AppendAllText(Report,$"\nPASS total: {spawned} eliminações normais+{elites} elites, {buffsApplied} escolhas confirmadas, duas preparações finais sem vitória artificial.\n\nTimeScale3, dano/movimento/seleções simulados pela fixture. Valida integração real em Play/SceneManager; não comprova entrada física, beleza, FPS ou balanceamento.\n");
                Debug.Log("PASS MapProgressionPlayChecks: duas classes,tres mapas,190 normais,4 elites,12 buffs,chaves,portas,persistencia,pausa,reinicio e menu. Sem boss/vitoria artificial.");Finish(0);return;
            }
            if(waves==null||waves.gameObject.scene.path!=Maps[map]||waves.Situacao==WaveManager.Estado.Inicio)return;
            if(!initialized)
            {
                Assert(waves.Situacao==WaveManager.Estado.Jogando,"Partida nao iniciou naturalmente.");
                Assert(waves.GetComponent<FinalEncounter>()!=null,"Prepare os encontros finais antes da suite.");
                Assert(waves.Continuo&&waves.Meta==new[]{15,30,50}[map]&&GameFlow.EliminadosAnteriores==new[]{0,16,47}[map],"Configuracao/progresso de cena incorretos.");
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
                Time.timeScale=3;waves.encontro=UnityEngine.Object.Instantiate(waves.encontro);waves.encontro.intervaloInicial=waves.encontro.intervaloMinimo=.1f;
                waves.jogador.Vida.invulnerabilidade=0;waves.jogador.Vida.ReceberDano(11);waves.jogador.Vida.aceitaDano=false;
                initialized=true;congelouNoCountdown=false;frameElite=-1;
            }
            if(phase==1)
            {
                var final=waves.GetComponent<FinalEncounter>();
                if(map<2&&waves.Situacao==WaveManager.Estado.ObjetivoConcluido)
                {
                    Assert(!waves.saida.Liberada&&!waves.saida.ComChave,"Chave liberou antes do elite.");
                    if(final.EliteAtual!=null&&!final.EliteAtual.GetComponent<Vida>().EstaMorto)
                    {
                        if(frameElite<0)frameElite=Time.frameCount;
                        if(Time.frameCount>frameElite+1)
                        {Assert(final.ElitesGerados==1&&waves.EspeciaisVivos==1,"Elite duplicado/sem registro.");final.EliteAtual.GetComponent<Vida>().ReceberDano(10000);elites++;}
                    }
                }
                if(map<2)Assert(!UnityEngine.Object.FindObjectsOfType<EnemyAI>().Any(e=>e.Tipo==EnemyAI.Comportamento.Distante),"Magos surgiram antes do terceiro mapa.");
                Assert(waves.Restantes<=waves.encontro.Limite(waves.Eliminados),"Capacidade ultrapassada.");
                if(waves.Situacao==WaveManager.Estado.Jogando&&(waves.NormaisVivos>=2||waves.Eliminados+waves.NormaisVivos>=waves.Meta))
                {
                    var enemy=UnityEngine.Object.FindObjectsOfType<EnemyAI>().FirstOrDefault(e=>!e.GetComponent<Vida>().EstaMorto);
                    if(enemy!=null) {var life=enemy.GetComponent<Vida>();life.invulnerabilidade=0;life.ReceberDano(10000);if(life.EstaMorto)spawned++;}
                }
                if(waves.Situacao==WaveManager.Estado.EscolhendoBuff)
                {
                    var buffs=waves.melhorias;
                    if(buffs.Selecionado<0&&buffs.PodeSelecionar)
                    {int count=buffs.EscolhasAplicadas;int choice=classe==0?Array.FindIndex(buffs.Ofertas.ToArray(),d=>d.tipo==TipoBuff.ProjetilExplosivo):-1;waves.EscolherBuff(choice>=0?choice:0);Assert(buffs.EscolhasAplicadas==count,"Selecao aplicou buff sem confirmar.");}
                    else if(buffs.PodeConfirmar)
                    {
                        waves.ConfirmarBuff();buffsApplied++;
                        Assert(!waves.jogador.GetComponent<PlayerMovement>().enabled&&!waves.jogador.GetComponent<PlayerCombat>().enabled&&GamePause.EmRecompensa&&Time.timeScale==0,"Confirmar descongelou antes da contagem.");
                        Assert(GamePause.BloqueiaCombate,"Clique da interface deve continuar protegido.");
                    }
                }
                if(waves.Situacao==WaveManager.Estado.PreparandoOnda)
                {
                    Assert(GamePause.EmRecompensa&&Time.timeScale==0&&waves.Restantes>0&&!waves.Surgindo,"Countdown nao preservou combate suspenso/inimigos vivos.");congelouNoCountdown=true;
                }
                if(map<2&&waves.Situacao==WaveManager.Estado.Explorando)
                {
                    Assert(waves.Eliminados==waves.Meta&&waves.EliminadosEspeciais==1&&final.Concluido&&waves.ObjetivoAtingido&&waves.Restantes==0&&waves.melhorias.EscolhasAplicadas==(map==0?1:3),"Progressao do mapa divergiu.");
                    Assert(congelouNoCountdown,"Countdown congelado nao testado.");
                    Assert(waves.saida.Liberada&&waves.saida.chave.gameObject.activeSelf&&!waves.saida.ComChave,"Chave nao liberou ao concluir.");
                    Assert(!waves.saida.TentarEntrar(),"Entrou sem chave.");
                    Move(waves.jogador,waves.saida.chave.position);phase=2;
                }
                if(map==2&&waves.Situacao==WaveManager.Estado.ObjetivoConcluido)
                {
                    if(final.Estado!=FinalEncounter.Etapa.PreparacaoFinal)return;
                    Assert(waves.Eliminados==50&&waves.melhorias.EscolhasAplicadas==6&&!waves.Surgindo,"Objetivo/buffs do ultimo mapa incorretos.");
                    Assert(congelouNoCountdown,"Patio nao testou countdown congelado.");
                    Assert(final.ElitesGerados==0&&waves.saida==null&&final.TesteFinalDisponivel,"Patio gerou elite/chave ou nao ofereceu saida de teste.");
                    File.AppendAllText(Report,$"\nPASS classe {classe}: três mapas/metas15+30+50,95 eliminações normais+2 elites,6 melhorias,chaves garantidas depois dos elites. Pátio prepara evento final sem elite/chave/vitória automática; saída EXPLÍCITA de teste ao menu.\n");
                    if(classe==0){classe=1;phase=0;Assert(final.EncerrarTesteFinal(),"Modo de teste nao retornou ao menu.");}
                    else {GamePause.Definir(true);phase=6;waves.Reiniciar();}
                }
                return;
            }
            if(phase==2)
            {
                if(!waves.saida.ComChave)return;
                Assert(waves.saida.FaseDaChave==waves.gameObject.scene.path,"Chave pertence a outra fase.");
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
                File.AppendAllText(Report,$"\nPASS classe {classe}, mapa {map}: saída após {waves.Meta} eliminações,coleta,bloqueio sem chave/pausado,SceneManager real.\n");
                map++;initialized=false;phase=1;
            }
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e+"\n");Finish(1);}
    }
    static void Move(PlayerHp player,Vector3 position)
    {var cc=player.GetComponent<CharacterController>();cc.enabled=false;position.y=.08f;player.transform.position=position;cc.enabled=true;Physics.SyncTransforms();}
    static void Finish(int code){SessionState.SetBool(Key,false);GamePause.Limpar();EditorApplication.Exit(code);}
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
