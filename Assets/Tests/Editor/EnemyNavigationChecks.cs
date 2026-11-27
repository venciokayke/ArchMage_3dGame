using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class EnemyNavigationChecks
{
    const string BatchKey="Underdog.MeleeNavigationChecks";
    static double deadline;
    static EnemyNavigationChecks(){EditorApplication.update+=BatchTick;}
    public static void RunBatch()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia batch.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetInt(BatchKey,1);EditorApplication.isPlaying=true;
    }
    static void BatchTick()
    {
        int phase=SessionState.GetInt(BatchKey,0);if(phase==0||!Application.isPlaying)return;
        if(phase==1){GamePause.Limpar();Time.captureDeltaTime=1f/60;Run();SessionState.SetInt(BatchKey,2);deadline=EditorApplication.timeSinceStartup+120;return;}
        if(Running&&EditorApplication.timeSinceStartup<deadline)return;
        SessionState.SetInt(BatchKey,0);Time.captureDeltaTime=0;EditorApplication.Exit(!Running&&Passed?0:1);
    }
    static IEnumerator running;
    static GameObject root;
    static Transform target;
    static NavMeshData data;
    static NavMeshDataInstance mesh;
    static readonly Vector3 Origin = new Vector3(200, 0, 200);
    static readonly List<EnemyAI> actors = new List<EnemyAI>();
    public static bool Running => running != null;
    public static bool Passed { get; private set; }
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    [MenuItem("Tools/Underdog/Check Enemy Navigation (Play Mode)")]
    public static void Run()
    {
        if (!Application.isPlaying || EditorApplication.isPaused || Running)
        { Debug.LogWarning("Execute em Play Mode sem pausa; aguarde a checagem anterior."); return; }
        Passed = false;
        running = Suite();
        EditorApplication.update += Tick;
    }
    static void Tick()
    {
        try
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Play Mode interrompido.");
            if (running.MoveNext()) return;
            Passed = true;
            Debug.Log("PASS Enemy Navigation: individual, melee distribuido, flanco, ranged, parede, cobertura, 25 agentes mistos e alvo em dash.");
        }
        catch (Exception error) { Debug.LogException(error); }
        EditorApplication.update -= Tick;
        running = null;
        Cleanup();
    }
    static void Cleanup()
    {
        actors.Clear();
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
        if (mesh.valid) mesh.Remove();
        if (data != null) UnityEngine.Object.DestroyImmediate(data);
    }
    static GameObject Item(string name, Vector3 position)
    {
        var item = new GameObject(name);
        item.transform.SetParent(root.transform);
        item.transform.position = Origin + position;
        return item;
    }
    static void Fixture(Vector3 player, bool wall = false)
    {
        Cleanup();
        root = new GameObject("Enemy navigation checks (temporary)");
        var sources = new List<NavMeshBuildSource>();
        var floor = Item("Floor", new Vector3(0, -0.1f, 0)).AddComponent<BoxCollider>();
        floor.size = new Vector3(40, 0.2f, 40);
        sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = floor.size,
            transform = floor.transform.localToWorldMatrix, area = 0 });
        if (wall)
        {
            var obstacle = Item("Obstacle", Vector3.up * 1.5f).AddComponent<BoxCollider>();
            obstacle.size = new Vector3(1, 3, 10);
            sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = obstacle.size,
                transform = obstacle.transform.localToWorldMatrix, area = 1 });
        }
        var settings = NavMesh.GetSettingsByIndex(0);
        settings.agentRadius = 0.45f;
        settings.agentHeight = 2;
        settings.overrideVoxelSize = true;
        settings.voxelSize = 0.1f;
        data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Origin, new Vector3(44, 10, 44)), Vector3.zero, Quaternion.identity);
        Assert(data != null, "NavMesh de teste deve ser criado.");
        mesh = NavMesh.AddNavMeshData(data);
        var playerObject = Item("Target", player);
        var box = playerObject.AddComponent<BoxCollider>();
        box.center = Vector3.up;
        box.size = new Vector3(0.8f, 2, 0.8f);
        playerObject.AddComponent<Vida>().aceitaDano = false;
        target = playerObject.transform;
        Physics.SyncTransforms();
    }
    static EnemyAI Actor(Vector3 point, EnemyAI.Comportamento style)
    {
        var item = Item(style.ToString(), point + Vector3.up * 0.05f);
        item.SetActive(false);
        var ai = item.AddComponent<EnemyAI>();
        ai.usarNavMesh = true;
        ai.comportamento = style;
        ai.ataqueDistancia = style == EnemyAI.Comportamento.Distante;
        ai.velocidade = style == EnemyAI.Comportamento.Flanqueador ? 5.5f : 2.5f;
        ai.raioDeteccao = ai.raioPerderAlvo = 70;
        ai.dano = 0;
        ai.alcanceAtaque = ai.ataqueDistancia ? 8 : 1.5f;
        ai.distanciaMinima = 6;
        var body = item.GetComponent<CharacterController>();
        body.height = 2; body.radius = 0.4f; body.center = new Vector3(0, 1.07f, 0);
        var agent = item.AddComponent<NavMeshAgent>();
        agent.radius = 0.4f; agent.height = 2; agent.acceleration = 18;
        item.SetActive(true);
        actors.Add(ai);
        return ai;
    }
    static void Bind()
    {
        foreach (var ai in actors)
        {
            typeof(EnemyAI).GetField("alvo", Private).SetValue(ai, target);
            typeof(EnemyAI).GetField("vidaAlvo", Private).SetValue(ai, target.GetComponent<Vida>());
            typeof(EnemyAI).GetField("hpAlvo", Private).SetValue(ai, null);
        }
    }
    static float Distance(EnemyAI ai) => Vector3.ProjectOnPlane(ai.transform.position - target.position, Vector3.up).magnitude;
    static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
    static IEnumerator Suite()
    {
        foreach(var style in new[]{EnemyAI.Comportamento.Guerreiro,EnemyAI.Comportamento.Flanqueador})
        {
            Fixture(Vector3.zero);var circling=Actor(Vector3.zero,style);circling.velocidade=0;circling.alcanceAtaque=2.5f;circling.usarAnimationEvent=true;circling.intervaloAtaque=.4f;circling.dano=5;
            int ready=Time.frameCount;while(Time.frameCount<=ready+1)yield return null;Bind();target.GetComponent<Vida>().aceitaDano=true;
            int attempts=0;float started=Time.time,stop=Time.time+1.8f;
            while(Time.time<stop)
            {
                float angle=(Time.time-started)*2;target.position=circling.transform.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2.4f;Physics.SyncTransforms();
                if(Pending(circling)>=0){attempts++;circling.AplicarGolpe();circling.AplicarGolpe();}
                yield return null;
            }
            Assert(attempts>=3&&target.GetComponent<Vida>().VidaAtual==100-attempts*5,"Alvo circulando no alcance nao deve depender de chegar ao slot nem receber dano duplicado: "+style+" tentativas="+attempts);
            Debug.Log("PASS: melee ataca alvo circulando antes de chegar ao slot: "+style);

            Fixture(Vector3.zero);var follower=Actor(new Vector3(-1.4f,0,0),style);follower.usarAnimationEvent=true;
            ready=Time.frameCount;while(Time.frameCount<=ready+1)yield return null;Bind();float limit=Time.time+2;
            while(Pending(follower)<0&&Time.time<limit)yield return null;Assert(Pending(follower)>=0,"Ataque pendente ausente na fixture.");
            var initial=follower.transform.position;target.position+=Vector3.right*2;Physics.SyncTransforms();limit=Time.time+.4f;
            while(Time.time<limit)yield return null;
            Assert(Vector3.Distance(initial,follower.transform.position)>.2f&&Pending(follower)>=0&&follower.GetComponent<NavMeshAgent>().isOnNavMesh,"Melee congelou ou cancelou ataque ao acompanhar jogador: "+style);
        }
        foreach(string prefab in new[]{"Assets/Generated/UnderdogSurvival/Melee.prefab","Assets/Generated/UnderdogSurvival/Fast.prefab",FinalEncounterSetup.GuardiansFolder+"/WarriorGuardian.prefab",FinalEncounterSetup.GuardiansFolder+"/RogueGuardian.prefab"})
        {
            Fixture(Vector3.zero);var actual=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyAI>(prefab),Origin+Vector3.left*1.4f+Vector3.up*.06f,Quaternion.identity,root.transform);actors.Add(actual);
            actual.GetComponent<EnemySpecialAttack>().habilitado=false;actual.intervaloAtaque=10;actual.alcanceAtaque=2.5f;
            int ready=Time.frameCount;while(Time.frameCount<=ready+1)yield return null;Bind();target.GetComponent<Vida>().aceitaDano=true;
            int hits=0;target.GetComponent<Vida>().aoReceberDano.AddListener(_=>hits++);float stop=Time.time+1.5f,movedDuringWindup=0;
            while(Time.time<stop)
            {
                float angle=Time.time*2;target.position=actual.transform.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*2.4f;Physics.SyncTransforms();
                bool pending=Pending(actual)>=0;var before=actual.transform.position;yield return null;
                if(pending)movedDuringWindup+=Vector3.ProjectOnPlane(actual.transform.position-before,Vector3.up).magnitude;
            }
            Assert(hits==1&&movedDuringWindup>.01f,"Prefab real precisa de evento unico durante locomocao: "+prefab+" hits="+hits+" movimento="+movedDuringWindup);
            Debug.Log("PASS: Animation Event real unico durante movimento: "+prefab);
        }
        Fixture(Vector3.zero);
        var interrupted=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<EnemyAI>("Assets/Generated/UnderdogSurvival/Melee.prefab"),Origin+Vector3.left*1.4f+Vector3.up*.06f,Quaternion.identity,root.transform);actors.Add(interrupted);
        interrupted.GetComponent<EnemySpecialAttack>().habilitado=false;interrupted.intervaloAtaque=.1f;interrupted.alcanceAtaque=2.5f;
        int initialized=Time.frameCount;while(Time.frameCount<=initialized+1)yield return null;Bind();target.GetComponent<Vida>().aceitaDano=true;
        float attackDeadline=Time.time+2;while(Pending(interrupted)<0&&Time.time<attackDeadline)yield return null;
        Assert(Pending(interrupted)>=0,"Fixture precisa de ataque aceito para interromper.");
        float impactStarted=Time.time;interrupted.Empurrar(Vector3.left,9,.28f);var reaction=interrupted.GetComponent<Animator>();
        while(Time.time<impactStarted+.36f)
        {
            interrupted.AplicarGolpe();yield return null;
            Assert(target.GetComponent<Vida>().VidaAtual==100&&Pending(interrupted)<0&&interrupted.GetComponent<NavMeshAgent>().isStopped&&reaction.GetFloat("Speed")==0,"Impacto deixou ataque/navegacao/animacao de caminhada ativos.");
        }
        Assert(!reaction.GetCurrentAnimatorStateInfo(0).IsName("Attack")&&!(reaction.IsInTransition(0)&&reaction.GetNextAnimatorStateInfo(0).IsName("Attack")),"Animacao basica continuou apos interrupcao.");
        var held=interrupted.transform.position;while(Time.time<impactStarted+.39f)yield return null;
        Assert(Vector3.ProjectOnPlane(interrupted.transform.position-held,Vector3.up).magnitude<.01f,"Navegacao retomou antes de terminar recuperacao.");
        while(Time.time<impactStarted+.75f)yield return null;
        Assert(Vector3.ProjectOnPlane(interrupted.transform.position-held,Vector3.up).magnitude>.05f&&interrupted.GetComponent<NavMeshAgent>().isOnNavMesh,"Inimigo nao retomou navegacao apos afastamento.");
        Debug.Log("PASS impacto real: basico/evento tardio cancelados,sem caminhada/ataque durante afastamento e recuperacao,retorno apos concluir.");
        Fixture(Vector3.zero);
        var single = Actor(new Vector3(-10, 0, 0), EnemyAI.Comportamento.Guerreiro);
        int frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        float end = Time.time + 5;
        while (Time.time < end) yield return null;
        Assert(Distance(single) < 2, "Guerreiro individual precisa alcancar o jogador. " + Diagnostics(single));
        Assert(!single.GetComponent<NavMeshAgent>().updatePosition && !single.GetComponent<NavMeshAgent>().updateRotation, "Agent nao pode disputar o Transform.");
        Debug.Log("PASS: guerreiro individual.");
        single.usarAnimationEvent = true;
        single.dano = 10;
        single.intervaloAtaque = 10;
        Set(single, "momentoDoGolpe", -1f);
        Set(single, "proximoAtaque", -1f);
        target.GetComponent<Vida>().aceitaDano = true;
        end = Time.time + 2;
        while (Time.time < end && Pending(single) < 0) yield return null;
        Assert(Pending(single) >= 0 && Distance(single) <= single.alcanceAtaque,
            "A aproximacao deve terminar em um ataque valido. " + Diagnostics(single));
        end = Time.time + 0.2f;
        while (Time.time < end) yield return null;
        Assert(Pending(single)>=0,"Movimentacao nao deve cancelar o golpe pendente.");
        single.AplicarGolpe();
        single.AplicarGolpe();
        Assert(target.GetComponent<Vida>().VidaAtual == 90, "Evento duplicado nao pode duplicar dano.");
        typeof(EnemyAI).GetMethod("TentarAtacar", Private).Invoke(single, null);
        Assert(Pending(single) < 0, "Cooldown deve rejeitar novo ataque.");
        Set(single, "proximoAtaque", -1f);
        typeof(EnemyAI).GetMethod("TentarAtacar", Private).Invoke(single, null);
        Assert(Pending(single) >= 0, "Ataque deve poder ser aceito apos liberar o cooldown.");
        target.position += Vector3.right * 4;
        Physics.SyncTransforms();
        single.AplicarGolpe();
        Assert(target.GetComponent<Vida>().VidaAtual == 90, "Dash para fora do alcance deve evitar o golpe pendente.");
        Set(single, "momentoDoGolpe", Time.time);
        single.GetComponent<Vida>().ReceberDano(1000);
        single.AplicarGolpe();
        Assert(Pending(single) < 0 && target.GetComponent<Vida>().VidaAtual == 90, "Morte deve cancelar evento pendente.");
        Debug.Log("PASS: alcance final, golpe pendente preservado, evento unico, cooldown, esquiva e cancelamento por morte.");

        Fixture(Vector3.zero);
        for (int i = 0; i < 8; i++) Actor(new Vector3(-10 - i * 0.8f, 0, (i - 3.5f) * 1.1f), EnemyAI.Comportamento.Guerreiro);
        frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        end = Time.time + 9;
        while (Time.time < end) yield return null;
        Assert(actors.Select(a => a.DestinoAtual).Distinct().Count() >= 6, "Melee precisam de destinos distintos.");
        Assert(actors.Count(a => Distance(a) < 3.5f) >= 5, "Grupo melee precisa pressionar o jogador.");
        CheckBodies();
        Debug.Log("PASS: oito melee com destinos distribuidos.");

        Fixture(Vector3.zero);
        var rogue = Actor(new Vector3(-12, 0, 0), EnemyAI.Comportamento.Flanqueador);
        frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        end = Time.time + 1.6f;
        while (Time.time < end) yield return null;
        Assert(Mathf.Abs(rogue.transform.position.z - Origin.z) > 1, "Rogue precisa aproximar lateralmente.");
        end = Time.time + 4;
        while (Time.time < end) yield return null;
        Assert(Distance(rogue) < 2, "Flanco deve terminar em alcance de ataque.");
        Debug.Log("PASS: flanco e aproximacao final.");

        Fixture(Vector3.zero);
        var ranged = Actor(new Vector3(14, 0, 0), EnemyAI.Comportamento.Distante);
        frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        end = Time.time + 5;
        while (Time.time < end) yield return null;
        Assert(Distance(ranged) >= 5.7f && Distance(ranged) <= 9.5f, "Mage deve manter sua faixa ideal.");
        target.position = ranged.transform.position - Vector3.right * 2;
        Physics.SyncTransforms();
        end = Time.time + 2.5f;
        while (Time.time < end) yield return null;
        Assert(Distance(ranged) > 5, "Mage precisa recuar quando o jogador se aproxima.");
        Debug.Log("PASS: distancia e recuo ranged.");

        Fixture(new Vector3(17, 0, 0));
        ranged = Actor(new Vector3(18.5f, 0, 0), EnemyAI.Comportamento.Distante);
        frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        end = Time.time + 4;
        while (Time.time < end) yield return null;
        Assert(Distance(ranged) > 5 && ranged.GetComponent<NavMeshAgent>().isOnNavMesh, "Recuo na borda deve buscar alternativa dentro da arena.");
        Debug.Log("PASS: recuo proximo da borda.");

        Fixture(new Vector3(8, 0, 0), true);
        ranged = Actor(new Vector3(-8, 0, 0), EnemyAI.Comportamento.Distante);
        frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        end = Time.time + 12;
        while (Time.time < end) yield return null;
        Assert((bool)typeof(EnemyAI).GetMethod("LinhaLivre", Private).Invoke(ranged, null),
            $"Mage precisa buscar linha de tiro contornando a cobertura. pos={ranged.transform.position - Origin}, destino={ranged.DestinoAtual - Origin}, estado={ranged.EstadoAtual}, restante={ranged.GetComponent<NavMeshAgent>().remainingDistance}, caminhos={ranged.CaminhosCalculados}");
        Debug.Log("PASS: busca de linha de tiro com obstaculo.");

        Fixture(Vector3.zero);
        for (int i = 0; i < 25; i++)
            Actor(Quaternion.Euler(0, i * 360f / 25, 0) * Vector3.forward * 15,
                i % 3 == 0 ? EnemyAI.Comportamento.Guerreiro : i % 3 == 1 ? EnemyAI.Comportamento.Flanqueador : EnemyAI.Comportamento.Distante);
        frame = Time.frameCount;
        while (Time.frameCount <= frame + 1) yield return null;
        Bind();
        float start = Time.time;
        end = Time.time + 10;
        while (Time.time < end) yield return null;
        CheckBodies();
        Assert(actors.All(a => a.GetComponent<NavMeshAgent>().isOnNavMesh), "Todos os 25 agentes devem permanecer no NavMesh.");
        Assert(actors.Select(a => a.DestinoAtual).Distinct().Count() >= 20, "Grupo misto precisa distribuir destinos.");
        target.position += new Vector3(8, 0, -4);
        Physics.SyncTransforms();
        end = Time.time + 4;
        while (Time.time < end) yield return null;
        Assert(actors.All(a => a.GetComponent<NavMeshAgent>().isOnNavMesh), "Dash do alvo nao pode tirar os agentes da malha.");
        int decisions = actors.Sum(a => a.Decisoes), paths = actors.Sum(a => a.CaminhosCalculados);
        Assert(decisions <= actors.Count * ((Time.time - start) / 0.15f + 5), "Decisoes devem respeitar o intervalo.");
        Assert(paths <= decisions * 16, "Calculo de caminhos precisa ter orcamento limitado.");
        actors[0].GetComponent<Vida>().ReceberDano(1000);
        Assert(!actors[0].GetComponent<NavMeshAgent>().enabled && !actors[0].GetComponent<CharacterController>().enabled, "Morto deve parar de mover e bloquear.");
        var group = (List<EnemyAI>)typeof(EnemyAI).GetField("grupo", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        Assert(!group.Contains(actors[0]), "Morto deve sair imediatamente da separacao/reservas.");
        Debug.Log($"PASS: 25 agentes mistos; {decisions} decisoes, {paths} caminhos em {Time.time - start:F1}s simulados; dash e morte.");
    }
    static void CheckBodies()
    {
        for (int i = 0; i < actors.Count; i++)
            for (int j = i + 1; j < actors.Count; j++)
                Assert(Vector3.ProjectOnPlane(actors[i].transform.position - actors[j].transform.position, Vector3.up).magnitude > 0.55f,
                    "Inimigos nao devem permanecer sobrepostos.");
    }
    static string Diagnostics(EnemyAI ai)
    {
        var agent = ai.GetComponent<NavMeshAgent>();
        return $"pos={ai.transform.position - Origin}, destino={ai.DestinoAtual - Origin}, estado={ai.EstadoAtual}, malha={agent.isOnNavMesh}, restante={agent.remainingDistance}, path={agent.pathStatus}, pending={agent.pathPending}, velocidade={agent.desiredVelocity}, decisoes={ai.Decisoes}, caminhos={ai.CaminhosCalculados}";
    }
    static void Set(EnemyAI ai, string field, object value) => typeof(EnemyAI).GetField(field, Private).SetValue(ai, value);
    static float Pending(EnemyAI ai) => (float)typeof(EnemyAI).GetField("momentoDoGolpe", Private).GetValue(ai);
}
