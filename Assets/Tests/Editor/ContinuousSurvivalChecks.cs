using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class ContinuousSurvivalChecks
{
    const string Key="Underdog.ContinuousChecks";
    const string Report="Docs/LevelDesign/ContinuousChecks.md";
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static IEnumerator suite;
    static double deadline;
    static NavMeshData data;
    static NavMeshDataInstance nav;
    static GameObject root;
    static readonly Vector3 Origin=new Vector3(500,0,500);
    static ContinuousSurvivalChecks(){EditorApplication.update+=Tick;}
    public static void EditChecks()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia batch para preparar e verificar cenas.");
        var snapshots=GameplayBalanceSetup.Scenes.Select(path=>
        {
            var scene=EditorSceneManager.OpenScene(path);var roots=scene.GetRootGameObjects();var camera=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>(true)).Single();
            return (path,poses:roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix),rotation:camera.transform.rotation,lens:JsonUtility.ToJson(camera.m_Lens),nav:roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>(true)).Where(n=>n.enabled).Select(n=>AssetDatabase.GetAssetPath(n.dados)).ToArray());
        }).ToArray();
        var menu=File.ReadAllBytes("Assets/Scenes/MainMenu.unity");var build=File.ReadAllBytes("ProjectSettings/EditorBuildSettings.asset");
        ContinuousSurvivalSetup.Prepare();
        int[] targets={15,30,50};
        for(int i=0;i<snapshots.Length;i++)
        {
            var saved=snapshots[i];var scene=EditorSceneManager.OpenScene(saved.path);var roots=scene.GetRootGameObjects();var waves=roots.SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();
            var poses=roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix);
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>(true)).Single();
            Assert(saved.poses.All(p=>poses.TryGetValue(p.Key,out var value)&&value==p.Value)&&camera.transform.rotation==saved.rotation&&JsonUtility.ToJson(camera.m_Lens)==saved.lens,"Layout/camera alterados.");
            Assert(saved.nav.SequenceEqual(roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>(true)).Where(n=>n.enabled).Select(n=>AssetDatabase.GetAssetPath(n.dados))),"NavMesh alterado.");
            Assert(waves.Continuo&&waves.Meta==targets[i]&&waves.encontro.Validar(out _),"Meta/configuracao incorreta.");
            if(i==1)Assert(waves.encontro.misturaInicio.z==0&&waves.encontro.misturaMeio.z==0&&waves.encontro.misturaFinal.z==0&&waves.encontro.especialMage==-1&&waves.encontro.marcosBuff.SequenceEqual(new[]{10,20}),"Guarnicao ainda permite magos ou marco na meta.");
        }
        var files=GameplayBalanceSetup.Scenes.ToDictionary(p=>p,File.ReadAllBytes);ContinuousSurvivalSetup.Prepare();
        Assert(files.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&menu.SequenceEqual(File.ReadAllBytes("Assets/Scenes/MainMenu.unity"))&&build.SequenceEqual(File.ReadAllBytes("ProjectSettings/EditorBuildSettings.asset")),"Ferramenta nao idempotente ou menu/build alterado.");
        var invalid=ScriptableObject.CreateInstance<SurvivalEncounter>();invalid.marcosBuff=new[]{20,10};Assert(!invalid.Validar(out _),"Marcos desordenados aceitos.");invalid.marcosBuff=new[]{10,20,30};invalid.intervaloMinimo=0;Assert(!invalid.Validar(out _),"Intervalo zero aceito.");UnityEngine.Object.DestroyImmediate(invalid);
        MapProgressionChecks.Run();PlayerCombatSelfCheck.Run();BuffInputChecks.Run();PlayerMeleeChecks.Run();
        File.WriteAllText(Report,"# Combate contínuo — verificações\n\nPASS Edit Mode2022.3.62f3: metas15/30/50,configurações válidas,invalidações,poses/câmeras/NavMesh/menu/build preservados e aplicação idempotente.\n");
        Debug.Log("PASS ContinuousSurvival Edit:15/30/50,preservacao de cenas e idempotencia.");
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite exclusiva de copia batch.");
        var scene=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);var waves=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();
        var flow=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GameFlow>()).Single();
        SessionState.SetString(Key+"Player",AssetDatabase.GetAssetPath(flow.definicao.mago));
        foreach(var pair in new[]{("Basic",waves.basico),("Rogue",waves.rapido),("Mage",waves.distante)})SessionState.SetString(Key+pair.Item1,AssetDatabase.GetAssetPath(pair.Item2));
        SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(suite==null){suite=Suite();deadline=EditorApplication.timeSinceStartup+180;}
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout de combate continuo.");
            if(suite.MoveNext())return;
            Debug.Log("PASS ContinuousSurvival Play:25 ativos,reposicao,contadores,especiais,marcos agrupados,pausa/recompensas e objetivo sem vitoria automatica.");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e+"\n");Finish(1);}
    }
    static WaveManager Fixture(int goal,int[] marks,int max)
    {
        if(root!=null)UnityEngine.Object.DestroyImmediate(root);GamePause.Limpar();
        root=new GameObject("Continuous fixture");
        var player=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PlayerHp>(SessionState.GetString(Key+"Player","")),Origin+Vector3.up*.08f,Quaternion.identity);player.transform.SetParent(root.transform);
        var go=new GameObject("Manager");go.transform.SetParent(root.transform);go.SetActive(false);var manager=go.AddComponent<WaveManager>();manager.jogador=player;
        manager.basico=AssetDatabase.LoadAssetAtPath<EnemyAI>(SessionState.GetString(Key+"Basic",""));manager.rapido=AssetDatabase.LoadAssetAtPath<EnemyAI>(SessionState.GetString(Key+"Rogue",""));manager.distante=AssetDatabase.LoadAssetAtPath<EnemyAI>(SessionState.GetString(Key+"Mage",""));
        var config=ScriptableObject.CreateInstance<SurvivalEncounter>();config.metaEliminacoes=goal;config.quantidadeInicial=max;config.maxInicio=config.maxMeio=config.maxFinal=max;config.intervaloInicial=config.intervaloMinimo=.1f;config.atrasoInicial=0;config.marcosBuff=marks;
        config.misturaInicio=config.misturaMeio=config.misturaFinal=Vector3.one;config.especialWarrior=2;config.especialRogue=config.especialMage=-1;manager.encontro=config;manager.avisoOndaConcluida=.05f;
        var points=new List<Transform>();
        for(int x=-14;x<=14;x+=4)for(int z=-14;z<=14;z+=4)
            if(new Vector2(x,z).magnitude>=8) {var p=new GameObject("Spawn").transform;p.SetParent(root.transform);p.position=Origin+new Vector3(x,.08f,z);points.Add(p);}
        manager.spawnPoints=points.ToArray();go.SetActive(true);return manager;
    }
    static EnemyAI Actor(WaveManager manager,Vector3 point,bool special=false)
    {var ai=UnityEngine.Object.Instantiate(manager.basico,Origin+point,Quaternion.identity);ai.transform.SetParent(root.transform);Assert(manager.RegistrarInimigo(ai,special),"Registro recusou inimigo valido.");return ai;}
    static IEnumerator Suite()
    {
        var floor=new GameObject("Fixture floor").AddComponent<BoxCollider>();floor.transform.position=Origin-Vector3.up*.1f;floor.size=new Vector3(60,.2f,60);
        var sources=new List<NavMeshBuildSource>{new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=floor.size,transform=floor.transform.localToWorldMatrix}};
        data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,new Bounds(Origin,new Vector3(64,8,64)),Vector3.zero,Quaternion.identity);Assert(data!=null,"NavMesh fixture ausente.");nav=NavMesh.AddNavMeshData(data);
        var camera=new GameObject("Fixture camera").AddComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=9;camera.transform.SetPositionAndRotation(Origin+Vector3.up*20,Quaternion.Euler(90,0,0));
        var manager=Fixture(40,Array.Empty<int>(),25);yield return null;manager.Iniciar();manager.jogador.Vida.aceitaDano=false;Time.timeScale=5;
        float timeout=Time.unscaledTime+15;
        while(manager.Restantes<25&&Time.unscaledTime<timeout) {Assert(manager.Restantes<=25,"Ultrapassou limite.");yield return null;}
        Assert(manager.Restantes==25,"Nao preencheu capacidade25.");
        var alive=(List<EnemyAI>)Get(manager,"vivos");Assert(alive.Select(ai=>ai.Tipo).Distinct().Count()==3,"Mistura de arquetipos nao apareceu.");
        var first=alive.First();first.GetComponent<Vida>().ReceberDano(10000);int generated=manager.Gerados;
        timeout=Time.unscaledTime+5;while(manager.Gerados==generated&&Time.unscaledTime<timeout)yield return null;
        Assert(manager.Gerados>generated&&manager.Restantes==25&&manager.Eliminados==1,"Nao repoe com inimigos ainda vivos.");
        var warrior=alive.First(a=>a.Tipo==EnemyAI.Comportamento.Guerreiro);Assert(!warrior.GetComponent<EnemySpecialAttack>().habilitado,"Especial liberou antes do marco.");
        alive.Last().GetComponent<Vida>().ReceberDano(10000);Assert(warrior.GetComponent<Vida>().EstaMorto||warrior.GetComponent<EnemySpecialAttack>().habilitado,"Especial nao liberou por eliminacoes.");
        generated=manager.Gerados;int eliminated=manager.Eliminados;UnityEngine.Object.DestroyImmediate(alive.First(a=>a!=null&&!a.GetComponent<Vida>().EstaMorto).gameObject);
        timeout=Time.unscaledTime+5;while(manager.Gerados<=generated&&Time.unscaledTime<timeout)yield return null;
        Assert(manager.Eliminados==eliminated&&manager.Gerados>generated&&manager.Restantes<=25,"Limpeza contou morte ou impediu reposicao.");
        File.AppendAllText(Report,"\nPASS Play:25 ativos mistos,reposição com24 vivos,cap respeitado,especial no marco,destruição sem progresso.\n");
        manager=Fixture(8,new[]{2,4,6},8);manager.encontro.atrasoInicial=1000;yield return null;manager.Iniciar();
        var actors=new List<EnemyAI>();for(int i=0;i<7;i++)actors.Add(Actor(manager,new Vector3(7+(i%3)*3,.08f,-6+(i/3)*4)));
        Assert(!manager.RegistrarInimigo(actors[0]),"Registro duplicado aceito.");Call(manager,"ContarEliminado",actors[0]);Assert(manager.Eliminados==0,"Alvo vivo contou morte.");
        var encounter=Actor(manager,new Vector3(-8,.08f,0),true);encounter.GetComponent<Vida>().ReceberDano(10000);Assert(manager.Eliminados==0&&manager.EliminadosEspeciais==1,"Encontro especial contou meta normal.");
        for(int i=0;i<6;i++)actors[i].GetComponent<Vida>().ReceberDano(10000);
        Call(manager,"ContarEliminado",actors[0]);Assert(manager.Eliminados==6&&manager.RecompensasPendentes==3,"Multikill perdeu/duplicou marcos.");
        while(manager.Situacao!=WaveManager.Estado.EscolhendoBuff)yield return null;
        var survivor=actors[6];var position=survivor.transform.position;float hp=survivor.GetComponent<Vida>().VidaAtual,playerHP=manager.jogador.Vida.VidaAtual,time=Time.time;
        var shot=new GameObject("Suspended projectile").AddComponent<Projectile>();shot.transform.SetParent(root.transform);shot.transform.position=Origin+Vector3.up*3;var shotPosition=shot.transform.position;shot.Avancar(1);
        survivor.GetComponent<Vida>().ReceberDano(10000);manager.jogador.ReceberDano(10000);
        float until=Time.unscaledTime+.2f;while(Time.unscaledTime<until)yield return null;
        Assert(GamePause.EmRecompensa&&Time.timeScale==0&&Time.time==time&&Vector3.Distance(position,survivor.transform.position)<.001f&&survivor.GetComponent<Vida>().VidaAtual==hp&&manager.jogador.Vida.VidaAtual==playerHP,"Combate nao congelou durante escolha.");
        Assert(shot!=null&&shot.transform.position==shotPosition,"Projetil moveu/consumiu durante recompensa.");UnityEngine.Object.DestroyImmediate(shot.gameObject);
        GamePause.Definir(true);Assert(!manager.melhorias.PodeSelecionar,"Pause manual permitiu escolha.");GamePause.Definir(false);Assert(Time.timeScale==0,"Continuar desfez pausa de recompensa.");
        for(int n=0;n<3;n++)
        {
            while(manager.Situacao!=WaveManager.Estado.EscolhendoBuff||!manager.melhorias.PodeSelecionar)yield return null;
            int before=manager.melhorias.EscolhasAplicadas;manager.EscolherBuff(0);Assert(manager.melhorias.EscolhasAplicadas==before,"Selecionar aplicou melhoria.");
            while(!manager.melhorias.PodeConfirmar)yield return null;manager.ConfirmarBuff();manager.ConfirmarBuff();
            Assert(manager.RecompensasConcluidas==n+1&&GamePause.EmRecompensa==(n<2),"Confirmacao duplicou ou pausa nao respeitou marcos pendentes.");
            if(n==2)Assert(manager.TempoAteProximaOnda==0&&Time.timeScale>0&&manager.jogador.GetComponent<PlayerMovement>().enabled&&GamePause.BloqueiaCombate,"Confirmar deve retomar imediatamente, preservando bloqueio do clique.");
            yield return null;
        }
        while(GamePause.EmRecompensa)yield return null;
        Assert(manager.Situacao==WaveManager.Estado.Jogando&&manager.RecompensasConcluidas==3&&manager.RecompensasPendentes==0,"Nao retomou apos fila.");
        int objectives=0;manager.aoConcluirObjetivo.AddListener(()=>objectives++);
        survivor.GetComponent<Vida>().ReceberDano(10000);Actor(manager,new Vector3(-8,.08f,6)).GetComponent<Vida>().ReceberDano(10000);
        while(!manager.ObjetivoAtingido)yield return null;
        Assert(objectives==1&&manager.Situacao==WaveManager.Estado.ObjetivoConcluido&&manager.Eliminados==8,"Objetivo duplicado,automatico ou meta incorreta.");
        encounter=Actor(manager,new Vector3(-8,.08f,-6),true);Assert(!manager.FinalizarPartida(),"Finalizou com encontro especial ativo.");encounter.GetComponent<Vida>().ReceberDano(10000);
        Assert(manager.Eliminados==8&&manager.EliminadosEspeciais==2&&manager.FinalizarPartida(),"Integracao explicita do objetivo falhou.");
        File.AppendAllText(Report,"\nPASS Play: morte valida/unica/especial,marcos2/4/6 na mesma ação,3 escolhas unicas,leitura/confirmacao,tempo/IA/dano congelados,pausa manual aninhada,retorno,evento objetivo uma vez,sem vitória automática e encerramento explícito.\n");
        manager=Fixture(4,new[]{1},2);manager.encontro.atrasoInicial=1000;yield return null;manager.Iniciar();Actor(manager,new Vector3(8,.08f,0)).GetComponent<Vida>().ReceberDano(10000);
        manager.jogador.Vida.invulnerabilidade=0;manager.jogador.ReceberDano(10000);yield return null;
        Assert(manager.Situacao==WaveManager.Estado.Derrota&&!GamePause.EmRecompensa&&!manager.melhorias.Pendente,"Morte deixou recompensa/pausa pendente.");
        File.AppendAllText(Report,"\nPASS morte antes da oferta cancela transição e restaura relógio. Cenários guiados/clock acelerado; não são controle físico,FPS ou balanceamento humano.\n");
    }
    static object Get(object target,string name)=>target.GetType().GetField(name,Private).GetValue(target);
    static void Call(object target,string name,params object[] args)=>target.GetType().GetMethod(name,Private).Invoke(target,args);
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Finish(int code){SessionState.SetBool(Key,false);if(root!=null)UnityEngine.Object.DestroyImmediate(root);if(nav.valid)nav.Remove();if(data!=null)UnityEngine.Object.DestroyImmediate(data);GamePause.Limpar();EditorApplication.Exit(code);}
}
