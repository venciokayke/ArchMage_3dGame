using System;
using System.Collections;
using System.IO;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class FinalEncounterChecks
{
    const string Key="Underdog.FinalEncounterChecks";
    const string Report="Docs/LevelDesign/FinalEncounterChecks.md";
    static IEnumerator suite;
    static double deadline;
    static FinalEncounterChecks(){EditorApplication.update+=Tick;}
    public static void EditChecks()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Somente copia batch.");
        var protectedPaths=new[]{"Assets/Prefabs/Players/Warrior.prefab","Assets/Scenes/MainMenu.unity","ProjectSettings/EditorBuildSettings.asset",HealingSetup.HeartPath,"Assets/Generated/ContinuousSurvival/Guarnicao.asset","Assets/Generated/ContinuousSurvival/Patio.asset"};
        var files=protectedPaths.ToDictionary(p=>p,File.ReadAllBytes);
        var snapshots=GameplayBalanceSetup.Scenes.Select(path=>
        {
            var scene=EditorSceneManager.OpenScene(path);var roots=scene.GetRootGameObjects();var w=roots.SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();var camera=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>()).Single();
            return(path,meta:w.Meta,poses:roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix),rotation:camera.transform.rotation,lens:JsonUtility.ToJson(camera.m_Lens),nav:roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>(true)).Where(n=>n.enabled).Select(n=>AssetDatabase.GetAssetPath(n.dados)).ToArray(),enemy:new[]{w.basico,w.rapido,w.distante}.Select(AssetDatabase.GetAssetPath).ToArray());
        }).ToArray();
        FinalEncounterSetup.UpgradeGuardians();
        for(int i=0;i<snapshots.Length;i++)
        {
            var saved=snapshots[i];var scene=EditorSceneManager.OpenScene(saved.path);var roots=scene.GetRootGameObjects();var w=roots.SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();var final=w.GetComponent<FinalEncounter>();var camera=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>()).Single();
            var poses=roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix);
            Assert(saved.poses.All(p=>poses.TryGetValue(p.Key,out var value)&&value==p.Value)&&saved.rotation==camera.transform.rotation&&saved.lens==JsonUtility.ToJson(camera.m_Lens),"Geometria/camera alterada.");
            Assert(saved.nav.SequenceEqual(roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>(true)).Where(n=>n.enabled).Select(n=>AssetDatabase.GetAssetPath(n.dados)))&&saved.enemy.SequenceEqual(new[]{w.basico,w.rapido,w.distante}.Select(AssetDatabase.GetAssetPath)),"NavMesh/inimigos normais alterados.");
            Assert(w.Meta==saved.meta&&w.Meta==new[]{15,30,50}[i]&&w.chanceCoracao==.1f&&w.coracaoPrefab.cura==25&&final!=null&&final.partida==w,"Configuracao/meta/cura divergentes.");
            Assert(final.versaoGuardiao>=1&&!final.prepararBatalhaFinal&&final.vitoriaAoDerrotar==(i==2)&&final.elitePrefab.Tipo==new[]{EnemyAI.Comportamento.Guerreiro,EnemyAI.Comportamento.Flanqueador,EnemyAI.Comportamento.Distante}[i],"Arquetipo/final incorreto.");
            if(i<2)Assert(!w.saida.liberarAoConcluirObjetivo,"Chave ainda libera antes do guardiao.");
            {
                Assert(final.elitePrefab!=null&&final.pontosPreferidos.Length>0&&PrefabUtility.GetPrefabAssetType(final.elitePrefab)==PrefabAssetType.Variant,"Elite/chave/pontos invalidos.");
                var original=new[]{w.basico,w.rapido,w.distante}[i].GetComponent<Animator>();var guardian=final.elitePrefab.GetComponent<Animator>();
                Assert(original.runtimeAnimatorController!=guardian.runtimeAnimatorController&&original.avatar==guardian.avatar&&original.runtimeAnimatorController.animationClips.All(c=>guardian.runtimeAnimatorController.animationClips.Contains(c))&&final.elitePrefab.GetComponent<EnemySpecialAttack>().habilitado,"Rig/clipes/especial nao preservados ou Controller normal alterado.");
                var controller=(UnityEditor.Animations.AnimatorController)guardian.runtimeAnimatorController;
                var attack=controller.layers[final.elitePrefab.camadaAtaque].stateMachine.states.Single(s=>s.state.name=="Attack").state;
                Assert(attack.speed>1&&AnimationUtility.GetAnimationEvents((AnimationClip)attack.motion).Count(e=>e.functionName=="AplicarGolpe")==1,"Ritmo/evento unico do ataque nao preservado.");
                var skill=final.elitePrefab.GetComponent<EnemySpecialAttack>();
                Assert(i==0?skill.pesado.circular:i==1?skill.investida.repeticoes==2:skill.rajada.circular&&skill.rajada.quantidade==8&&skill.explosivo.habilitado,"Especial do guardiao ausente.");
                var nav=roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>()).Single(n=>n.enabled);var data=NavMesh.AddNavMeshData(nav.dados);
                try{Physics.SyncTransforms();Assert(final.pontosPreferidos.Any(p=>final.PosicaoValida(p.position,false,out _)),"Sem spawn valido no inicio da fase.");}
                finally{data.Remove();}
            }
            if(i==2)Assert(w.saida==null&&!final.TesteFinalDisponivel,"Patio nao deve criar chave nem oferecer vitoria de teste.");
        }
        var scenes=GameplayBalanceSetup.Scenes.ToDictionary(p=>p,File.ReadAllBytes);FinalEncounterSetup.UpgradeGuardians();
        Assert(scenes.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&files.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Idempotencia/arquivos protegidos divergiram.");
        File.WriteAllText(Report,"# Encontros finais — validacao CP32\n\nPASS Edit Mode2022.3.62f3: Warrior/Rogue/Mage,metas15/30/50,coracao10%/25HP,variants/rig/clipes/Controllers proprios/especiais,pontos conectados,mesma geometria/camera/NavMesh/inimigos normais/Warrior/menu/build/curas e idempotencia.\n");
        Debug.Log("PASS FinalEncounter Edit: mapas,prefabs,nav,progressao,cura e idempotencia.");
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite exclusiva de copia batch.");
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(suite==null){suite=Suite();deadline=EditorApplication.timeSinceStartup+180;}
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout de encontro.");
            if(suite.MoveNext())return;
            Debug.Log("PASS FinalEncounter Play: objetivo,pausa,fallback,spawn unico/recuperacao,chave garantida,coracao independente,normais vivos,reset e vitoria apos Mage real.");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e);Finish(1);}
    }
    static IEnumerator Suite()
    {
        GameFlow flow;
        while((flow=UnityEngine.Object.FindFirstObjectByType<GameFlow>())==null||!flow.menu||UnityEngine.Object.FindFirstObjectByType<Canvas>()==null)yield return null;
        flow.Jogar(0);
        for(int scenario=0;scenario<2;scenario++)
        {
            WaveManager w;
            while((w=UnityEngine.Object.FindFirstObjectByType<WaveManager>())==null||w.Situacao!=WaveManager.Estado.Jogando||GamePause.BloqueiaComandos)yield return null;
            var final=w.GetComponent<FinalEncounter>();Assert(final!=null&&!final.Iniciado&&!w.saida.Liberada&&!w.saida.ComChave&&final.ElitesGerados==0,"Estado residual no reinicio.");
            w.encontro=UnityEngine.Object.Instantiate(w.encontro);w.encontro.metaEliminacoes=2;w.encontro.marcosBuff=Array.Empty<int>();w.encontro.quantidadeInicial=0;w.jogador.Vida.aceitaDano=false;
            final.tempoAviso=.2f;final.intervaloTentativa=.25f;final.recuperarApos=1;
            var points=final.pontosPreferidos;Assert(points.Length>=3,"Fixture precisa de tres pontos reais.");
            var normals=points.Take(3).Select(p=>UnityEngine.Object.Instantiate(w.basico,p.position,Quaternion.identity)).ToArray();
            foreach(var ai in normals)Assert(w.RegistrarInimigo(ai),"Normal nao registrado.");
            int frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
            w.aoConcluirObjetivo.Invoke();Assert(!final.Iniciado&&!w.saida.Liberada,"Iniciou antes da meta.");
            if(scenario==0)final.pontosPreferidos=Array.Empty<Transform>();w.chanceCoracao=0;
            normals[0].GetComponent<Vida>().ReceberDano(10000);normals[1].GetComponent<Vida>().ReceberDano(10000);
            while(!w.ObjetivoAtingido)yield return null;
            Assert(final.Iniciado&&!w.Surgindo&&!w.saida.Liberada&&w.NormaisVivos==1,"Objetivo removeu normais ou liberou chave cedo.");
            w.aoConcluirObjetivo.Invoke();GamePause.Definir(true);float until=Time.unscaledTime+.25f;while(Time.unscaledTime<until)yield return null;
            Assert(final.ElitesGerados==0,"Preparacao ignorou pausa/aviso.");GamePause.Definir(false);
            while(final.EliteAtual==null)yield return null;
            Assert(final.ElitesGerados==1&&w.EspeciaisVivos==1&&!w.saida.Liberada,"Elite duplicado ou chave antecipada.");
            frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
            Assert(NavMesh.SamplePosition(final.EliteAtual.transform.position,out _,.3f,NavMesh.AllAreas)&&final.EliteAtual.GetComponent<NavMeshAgent>().isOnNavMesh,"Elite fora do NavMesh.");
            if(scenario==1)
            {
                UnityEngine.Object.DestroyImmediate(final.EliteAtual.gameObject);
                while(final.EliteAtual==null)yield return null;
                Assert(final.ElitesGerados==2&&w.EspeciaisVivos==1&&!w.saida.Liberada,"Recuperacao duplicou elite/chave.");
                frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
            }
            int generated=final.ElitesGerados;w.aoConcluirObjetivo.Invoke();Assert(final.ElitesGerados==generated&&!w.saida.TentarEntrar(),"Objetivo repetiu/porta aceitou sem chave.");
            BoxCollider wall=null;w.chanceCoracao=scenario==0?0:1;int drops=UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length;
            if(scenario==1){wall=new GameObject("Key nearby obstacle").AddComponent<BoxCollider>();wall.transform.position=final.EliteAtual.transform.position+Vector3.right*.4f+Vector3.up*.8f;wall.size=Vector3.one*.6f;Physics.SyncTransforms();}
            var heartPrefab=w.coracaoPrefab;int choices=w.melhorias.EscolhasAplicadas;float gameplayScale=Time.timeScale;
            if(scenario==0)w.coracaoPrefab=null;
            int keyId=w.saida.chave.GetInstanceID();var life=final.EliteAtual.GetComponent<Vida>();life.ReceberDano(10000);life.aoMorrer.Invoke();
            while(!w.saida.Liberada)yield return null;
            Assert(final.Concluido&&w.Eliminados==2&&w.EliminadosEspeciais==1&&w.NormaisVivos==1&&w.Situacao==WaveManager.Estado.Explorando,"Elite contou meta normal ou exigiu limpar todos.");
            Assert(w.saida.chave.GetInstanceID()==keyId&&w.saida.FaseDaChave==w.gameObject.scene.path,"Chave duplicada/de outra fase.");
            Assert(w.melhorias.EscolhasAplicadas==choices+1&&w.jogador.GetComponent<PlayerCombat>().TiroExplosivoHabilitado&&!GamePause.EmRecompensa,"Guardiao duplicou recompensa ou nao liberou habilidade sem pausa.");
            Assert(Time.timeScale==gameplayScale&&w.jogador.GetComponent<PlayerMovement>().enabled&&w.jogador.GetComponent<PlayerCombat>().enabled&&UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Text>().Any(t=>t.gameObject.activeInHierarchy&&t.text.Contains("melhoria recebida")&&t.text.Contains(w.melhorias.UltimaEscolha)),"Recompensa deve mostrar nome/efeito em aviso ativo sem pausar nem bloquear comandos.");
            if(scenario==0)
            {
                Assert(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length==drops,"Pickup ausente nao deve impedir a chave.");w.coracaoPrefab=heartPrefab;
                float retry=Time.time+2;while(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length<drops+1&&Time.time<retry)yield return null;
            }
            Assert(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length==drops+1&&UnityEngine.Object.FindObjectsOfType<HealthPickup>().Count(p=>p.cura==50)==1&&heartPrefab.cura==25,"Guardiao deve gerar um unico coracao50 independente de chance/prefab atrasado,sem editar original.");
            if(wall!=null)UnityEngine.Object.DestroyImmediate(wall.gameObject);
            var path=new NavMeshPath();Assert(NavMesh.CalculatePath(w.jogador.transform.position,w.saida.chave.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Chave inacessivel.");
            Move(w.jogador,w.saida.chave.position);while(!w.saida.ComChave)yield return null;
            Assert(!w.saida.chave.gameObject.activeSelf,"Chave coletada continuou visivel.");
            frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
            Assert(!UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Text>().Any(t=>t.text=="Elite derrotado • chave disponivel!"),"HUD ainda anuncia chave disponivel apos coleta.");
            File.AppendAllText(Report,$"\nPASS cenario{scenario}: meta real2,normal sobrevivente,pausa,aviso,spawn/fallback,elite/registro,chave unica com chance de coracao{w.chanceCoracao},morte duplicada ignorada,posicao conectada/coleta e recuperacao sem morte quando solicitada.\n");
            if(scenario==0){GamePause.Definir(true);UnityEngine.Object.FindFirstObjectByType<GameFlow>().ReiniciarPartida();yield return null;}
        }
        SceneManager.LoadScene(MapProgressionSetup.Courtyard);yield return null;
        WaveManager last;while((last=UnityEngine.Object.FindFirstObjectByType<WaveManager>())==null||last.Situacao!=WaveManager.Estado.Jogando)yield return null;
        last.encontro=UnityEngine.Object.Instantiate(last.encontro);last.encontro.metaEliminacoes=1;last.encontro.marcosBuff=Array.Empty<int>();last.jogador.Vida.aceitaDano=false;last.chanceCoracao=0;
        var end=last.GetComponent<FinalEncounter>();end.tempoAviso=.2f;int ready=0;end.aoPrepararBatalhaFinal.AddListener(()=>ready++);
        var enemy=UnityEngine.Object.Instantiate(last.basico,last.spawnPoints.First().position,Quaternion.identity);last.RegistrarInimigo(enemy);
        int f=Time.frameCount;while(Time.frameCount<=f+1)yield return null;enemy.GetComponent<Vida>().ReceberDano(10000);
        while(end.EliteAtual==null)yield return null;
        f=Time.frameCount;while(Time.frameCount<=f+1)yield return null;
        last.aoConcluirObjetivo.Invoke();last.aoConcluirObjetivo.Invoke();
        Assert(ready==0&&end.ElitesGerados==1&&end.EliteAtual.Tipo==EnemyAI.Comportamento.Distante&&last.saida==null&&last.Situacao==WaveManager.Estado.ObjetivoConcluido&&!end.TesteFinalDisponivel&&!last.FinalizarPartida(),"Mage final nao protegeu conclusao real.");
        end.EliteAtual.GetComponent<Vida>().ReceberDano(10000);end.EliteAtual.GetComponent<Vida>().aoMorrer.Invoke();
        Assert(last.Situacao==WaveManager.Estado.Vitoria&&last.EliminadosEspeciais==1&&end.Concluido,"Derrotar Mage nao concluiu uma vez.");
        UnityEngine.Object.FindFirstObjectByType<GameFlow>().Voltar();
        yield return null;Assert(UnityEngine.Object.FindFirstObjectByType<GameFlow>().menu&&Time.timeScale==1&&GameFlow.EliminadosAnteriores==0,"Saida de teste deixou estado residual.");
        File.AppendAllText(Report,"\nPASS Mage final unico/vitoria somente apos morte real,sem chave adicional,retorno ao menu e reset. Fixtures conduzem mortes/inputs; nao validam dificuldade humana/FPS.\n");
    }
    static void Move(PlayerHp player,Vector3 position){var cc=player.GetComponent<CharacterController>();cc.enabled=false;position.y=.08f;player.transform.position=position;cc.enabled=true;Physics.SyncTransforms();}
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Finish(int code){SessionState.SetBool(Key,false);GamePause.Limpar();EditorApplication.Exit(code);}
}
