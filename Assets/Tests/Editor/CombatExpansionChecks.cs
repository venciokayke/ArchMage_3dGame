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
public static class CombatExpansionChecks
{
    const string BatchKey="Underdog.GuardianCombatChecks";
    static double batchDeadline;
    static CombatExpansionChecks(){EditorApplication.update+=BatchTick;}
    public static void RunBatch()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia batch.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetInt(BatchKey,1);EditorApplication.isPlaying=true;
    }
    static void BatchTick()
    {
        int phase=SessionState.GetInt(BatchKey,0);if(phase==0||!Application.isPlaying)return;
        if(phase==1){GamePause.Limpar();Time.captureDeltaTime=1f/60;Run();SessionState.SetInt(BatchKey,2);batchDeadline=EditorApplication.timeSinceStartup+90;return;}
        if(Running&&EditorApplication.timeSinceStartup<batchDeadline)return;
        bool success=!Running&&Passed;SessionState.SetInt(BatchKey,0);
        System.IO.File.WriteAllText("Docs/LevelDesign/GuardianCombatChecks.md",success?"# Especiais CP35 — Play Mode\n\nPASS especiais anteriores e novos: impacto circular/parede,duas investidas com avisos/direcao travada/dano unico,colisao/NavMesh/morte,nova12 legada,primario Guerreiro/intervalo/parede/evento duplicado,Mage explosivo/carga crescente/pausa/mira travada/recuperacao/alternancia nova8/interrupcao/morte,dano direto+area unico e parede protege. Fixtures conduzem posicoes/tempo; nao valida dificuldade humana,FPS ou build.\n":"FAIL: veja log de CombatExpansionChecks.\n");
        Time.captureDeltaTime=0;EditorApplication.Exit(success?0:1);
    }
    static IEnumerator checks;
    static GameObject root;
    static Transform player;
    static EnemyAI enemy;
    static NavMeshData data;
    static NavMeshDataInstance nav;
    static readonly Vector3 Origin = new Vector3(200, 0, 200);
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    public static bool Running => checks != null;
    public static bool Passed { get; private set; }
    [MenuItem("Tools/Underdog/Check Combat Expansion (Play Mode)")]
    public static void Run()
    {
        if (!Application.isPlaying || EditorApplication.isPaused || Running) { Debug.LogWarning("Execute em Play Mode sem pausa."); return; }
        Passed = false; checks = Suite(); EditorApplication.update += Tick;
    }
    static void Tick()
    {
        try
        {
            Assert(Application.isPlaying, "Play Mode interrompido.");
            if (checks.MoveNext()) return;
            Passed = true; Debug.Log("PASS Combat Expansion: pesado/empurrao, aviso/direcao fixa/dano unico/cancelamento, Mage movel/rajada e NavMesh.");
        }
        catch (Exception error) { Debug.LogException(error); }
        EditorApplication.update -= Tick; checks = null; Cleanup();
    }
    static void Cleanup()
    {
        if (enemy != null)
            foreach (var shot in UnityEngine.Object.FindObjectsOfType<Projectile>(true))
                if (shot.dono == enemy.transform) UnityEngine.Object.DestroyImmediate(shot.gameObject);
        if (root != null) UnityEngine.Object.DestroyImmediate(root);
        if (nav.valid) nav.Remove();
        if (data != null) UnityEngine.Object.DestroyImmediate(data);
    }
    static GameObject Item(string name, Vector3 position)
    {
        var item = new GameObject(name); item.transform.SetParent(root.transform); item.transform.position = Origin + position; return item;
    }
    static void Fixture(EnemyAI.Comportamento type, Vector3 start, Vector3 target, bool wall = false)
    {
        Cleanup(); root = new GameObject("Combat expansion checks (temporary)");
        var floor = Item("Floor", new Vector3(0,-0.1f,0)).AddComponent<BoxCollider>(); floor.size = new Vector3(40,0.2f,40);
        var sources = new List<NavMeshBuildSource> { new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = floor.size, transform = floor.transform.localToWorldMatrix } };
        if (wall)
        {
            var block = Item("Wall", new Vector3(0,1.5f,0)).AddComponent<BoxCollider>(); block.size = new Vector3(1,3,8);
            sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Box, size = block.size, transform = block.transform.localToWorldMatrix, area = 1 });
        }
        var settings = NavMesh.GetSettingsByIndex(0); settings.agentRadius = 0.45f; settings.agentHeight = 2;
        settings.overrideVoxelSize = true; settings.voxelSize = 0.1f;
        data = NavMeshBuilder.BuildNavMeshData(settings, sources, new Bounds(Origin, new Vector3(44,8,44)), Vector3.zero, Quaternion.identity);
        Assert(data != null, "NavMesh de teste ausente."); nav = NavMesh.AddNavMeshData(data);
        var targetObject = Item("Target", target + Vector3.up * 0.05f);
        targetObject.AddComponent<Vida>(); targetObject.AddComponent<PlayerHp>().enabled=false; targetObject.AddComponent<PlayerMovement>();
        var body = targetObject.GetComponent<CharacterController>(); body.height=2; body.radius=0.4f; body.center=Vector3.up;
        player = targetObject.transform;
        var actor = Item("Enemy", start + Vector3.up * 0.05f); actor.SetActive(false);
        enemy = actor.AddComponent<EnemyAI>(); enemy.comportamento=type; enemy.ataqueDistancia=type==EnemyAI.Comportamento.Distante;
        enemy.usarNavMesh=true; enemy.usarAnimationEvent=false; enemy.velocidade=2.5f; enemy.dano=0; enemy.raioDeteccao=enemy.raioPerderAlvo=70;
        enemy.alcanceAtaque=enemy.ataqueDistancia ? 8 : 1.5f; enemy.distanciaMinima=6; enemy.ConfigurarOnda(5);
        var cc=actor.GetComponent<CharacterController>(); cc.height=2; cc.radius=0.4f; cc.center=Vector3.up;
        var agent=actor.AddComponent<NavMeshAgent>(); agent.radius=0.4f; agent.height=2; agent.acceleration=18;
        actor.SetActive(true); Physics.SyncTransforms();
    }
    static void Bind()
    {
        Set(enemy,"alvo",player); Set(enemy,"vidaAlvo",player.GetComponent<Vida>()); Set(enemy,"hpAlvo",player.GetComponent<PlayerHp>());
        player.GetComponent<Vida>().invulnerabilidade=0;
        Set(enemy.GetComponent<EnemySpecialAttack>(),"nextUse",-1f);
    }
    static IEnumerator Suite()
    {
        Fixture(EnemyAI.Comportamento.Guerreiro,new Vector3(-2.5f,0,0),Vector3.zero);
        int frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind();
        var skill=enemy.GetComponent<EnemySpecialAttack>();
        float end=Time.time+0.4f; while(!skill.Preparando && Time.time<end) yield return null;
        Assert(skill.Preparando,"Guerreiro precisa preparar golpe pesado.");
        Assert(player.GetComponent<Vida>().VidaAtual==100,"Aviso nao pode causar dano antes da execucao.");
        Vector3 before=player.position; end=Time.time+1.2f; while(Time.time<end) yield return null;
        Assert(player.GetComponent<Vida>().VidaAtual==75,"Pesado deve atingir uma vez por 25.");
        Assert(Vector3.Distance(before,player.position)>0.2f,"Pesado deve empurrar o jogador.");
        Debug.Log("PASS: pesado lento e empurrao.");

        Fixture(EnemyAI.Comportamento.Flanqueador,new Vector3(-3.5f,0,0),Vector3.zero);
        frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind(); skill=enemy.GetComponent<EnemySpecialAttack>();
        end=Time.time+1; while(!skill.Preparando && Time.time<end) yield return null;
        Assert(skill.Preparando,"Rogue precisa mostrar preparo.");
        var warning=(GameObject)Get(skill,"warning"); Assert(warning!=null && warning.activeSelf,"Aviso de trajetoria ausente.");
        end=Time.time+1.3f; while(Time.time<end) yield return null;
        Assert(player.GetComponent<Vida>().VidaAtual==85,"Investida deve causar 15 uma unica vez.");
        Assert(!warning.activeSelf,"Aviso deve desaparecer ao executar.");
        Debug.Log("PASS: aviso de Rogue e dano unico.");

        Fixture(EnemyAI.Comportamento.Flanqueador,new Vector3(-4,0,0),Vector3.zero);
        frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind(); skill=enemy.GetComponent<EnemySpecialAttack>();
        end=Time.time+2; while(Get(skill,"fase").ToString()!="Investida" && Time.time<end) yield return null;
        Assert(Get(skill,"fase").ToString()=="Investida","Rogue precisa iniciar dash apos aviso.");
        Vector3 locked=(Vector3)Get(skill,"direction"); player.position+=Vector3.forward*4; Physics.SyncTransforms();
        end=Time.time+0.5f; while(Time.time<end) yield return null;
        Assert(Vector3.Angle(locked,(Vector3)Get(skill,"direction"))<0.1f,"Rogue nao pode corrigir direcao durante dash.");
        Assert(player.GetComponent<Vida>().VidaAtual==100,"Jogador fora da trajetoria deve desviar.");
        Debug.Log("PASS: direcao travada e esquiva.");

        Fixture(EnemyAI.Comportamento.Flanqueador,new Vector3(-4,0,0),Vector3.zero);
        frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind(); skill=enemy.GetComponent<EnemySpecialAttack>();
        end=Time.time+2; while(!skill.Preparando && Time.time<end) yield return null;
        warning=(GameObject)Get(skill,"warning"); enemy.GetComponent<Vida>().ReceberDano(1000);
        Assert(!skill.Ativo && (warning==null || !warning.activeSelf),"Morte deve cancelar aviso e investida.");
        Debug.Log("PASS: morte cancela preparo.");

        Fixture(EnemyAI.Comportamento.Distante,new Vector3(6.5f,0,0),Vector3.zero);
        frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind(); skill=enemy.GetComponent<EnemySpecialAttack>(); skill.rajada.dano=19;
        var template=Item("Shot template",new Vector3(30,0,30)); template.SetActive(false); enemy.projetil=template.AddComponent<Projectile>();
        end=Time.time+2; while(!skill.Preparando && Time.time<end) yield return null;
        Assert(skill.Preparando,"Mage deve preparar rajada."); before=enemy.transform.position;
        end=Time.time+0.3f; while(Time.time<end) yield return null;
        Assert(Vector3.Distance(before,enemy.transform.position)>0.2f,"Mage deve reposicionar durante preparo.");
        end=Time.time+0.6f; while(Time.time<end) yield return null;
        var shots=UnityEngine.Object.FindObjectsOfType<Projectile>(true).Where(p=>p.dono==enemy.transform && p.dano==19).ToArray();
        Assert(shots.Length==3,"Rajada precisa de tres projeteis exatamente.");
        Assert(Vector3.Angle(shots[0].transform.forward,shots[2].transform.forward)>10,"Rajada precisa formar leque.");
        Debug.Log("PASS: Mage movel e leque de tres projeteis.");

        Fixture(EnemyAI.Comportamento.Guerreiro,new Vector3(-2,0,0),new Vector3(6,0,0),true);
        frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind(); enemy.ConfigurarOnda(1);
        enemy.Empurrar(Vector3.right,20,0.3f); end=Time.time+0.3f; while(Time.time<end) yield return null;
        Assert(enemy.transform.position.x<Origin.x-0.7f,"Empurrao nao pode atravessar parede.");
        Assert(enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Empurrao precisa manter inimigo na malha.");
        before=enemy.transform.position;
        end=Time.time+0.6f; while(Time.time<end) yield return null;
        Assert(!enemy.GetComponent<CombatDisplacement>().Ativo && enemy.GetComponent<NavMeshAgent>().enabled,"IA deve retomar apos empurrao.");
        Assert(Vector3.Distance(before,enemy.transform.position)>0.2f,"IA precisa voltar a contornar o obstaculo apos empurrao.");
        Debug.Log("PASS: empurrao respeita parede/NavMesh e termina.");

        Fixture(EnemyAI.Comportamento.Guerreiro,new Vector3(2,0,0),Vector3.zero);
        frame=Time.frameCount; while(Time.frameCount<=frame+1) yield return null; Bind(); enemy.ConfigurarOnda(1);
        var extra=new GameObject("Second collider");extra.transform.SetParent(enemy.transform,false);extra.AddComponent<SphereCollider>().center=Vector3.up;
        var second=UnityEngine.Object.Instantiate(enemy.gameObject,Origin+Vector3.forward*2+Vector3.up*0.05f,Quaternion.identity,root.transform).GetComponent<EnemyAI>();
        var caster=player.gameObject.AddComponent<PlayerCombat>(); caster.enabled=false;
        Set(caster,"vida",player.GetComponent<Vida>()); before=enemy.transform.position;
        Physics.SyncTransforms(); typeof(PlayerCombat).GetMethod("Explodir",Private).Invoke(caster,null);
        Assert(enemy.GetComponent<Vida>().VidaAtual==50 && second.GetComponent<Vida>().VidaAtual==50,"Explosao deve causar 50 a varios alvos, uma vez por Vida.");
        end=Time.time+0.25f; while(Time.time<end) yield return null;
        Assert(enemy.transform.position.x>before.x+0.5f && second.transform.position.z>Origin.z+2.5f,"Empurrao da explosao deve ser radial.");
        Assert(enemy.GetComponent<NavMeshAgent>().isOnNavMesh && second.GetComponent<NavMeshAgent>().isOnNavMesh,"Explosao precisa manter alvos no NavMesh.");
        Debug.Log("PASS: explosao 50, multiplos alvos, dano unico e empurrao radial.");

        Fixture(EnemyAI.Comportamento.Guerreiro,Vector3.zero,Vector3.forward*2.4f);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();skill=enemy.GetComponent<EnemySpecialAttack>();
        enemy.alcanceAtaque=.1f;enemy.velocidade=0;skill.pesado.circular=true;skill.pesado.alcance=3;skill.pesado.empurrao=0;
        end=Time.time+2;while(!skill.Preparando&&Time.time<end)yield return null;Assert(skill.Preparando,"Impacto circular nao preparou.");
        player.position=Origin-Vector3.forward*2.4f+Vector3.up*.05f;Physics.SyncTransforms();
        end=Time.time+1.1f;while(Time.time<end)yield return null;
        Assert(player.GetComponent<Vida>().VidaAtual==75,"Circular deve atingir atras,uma vez,apos aviso.");
        Debug.Log("PASS guardiao Warrior: impacto360/dano unico.");

        Fixture(EnemyAI.Comportamento.Guerreiro,new Vector3(-2,0,0),Vector3.right,true);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();skill=enemy.GetComponent<EnemySpecialAttack>();skill.pesado.circular=true;skill.pesado.alcance=4;
        end=Time.time+1;while(Time.time<end)yield return null;Assert(!skill.Ativo&&player.GetComponent<Vida>().VidaAtual==100,"Circular atravessou parede.");

        Fixture(EnemyAI.Comportamento.Flanqueador,new Vector3(-4,0,0),Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();skill=enemy.GetComponent<EnemySpecialAttack>();
        enemy.alcanceAtaque=.1f;skill.investida.repeticoes=2;skill.investida.aviso=.6f;skill.investida.velocidade=15;skill.investida.dano=18;
        end=Time.time+2;while(Get(skill,"fase").ToString()!="Investida"&&Time.time<end)yield return null;
        Assert(Get(skill,"fase").ToString()=="Investida","Primeira investida ausente.");locked=(Vector3)Get(skill,"direction");player.position+=Vector3.forward*4;Physics.SyncTransforms();
        while(Get(skill,"fase").ToString()=="Investida") {Assert(Vector3.Angle(locked,(Vector3)Get(skill,"direction"))<.1f,"Dash duplo corrigiu direcao durante execucao.");yield return null;}
        end=Time.time+1;while(!skill.Preparando&&Time.time<end)yield return null;
        warning=(GameObject)Get(skill,"warning");Assert(skill.Preparando&&warning.activeSelf,"Segunda investida precisa de novo aviso.");
        player.position=enemy.transform.position+Vector3.forward*3;Physics.SyncTransforms();
        end=Time.time+2;while(skill.Ativo&&Time.time<end)yield return null;
        Assert(!skill.Ativo&&player.GetComponent<Vida>().VidaAtual==82&&enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Investida dupla: esquiva/dano unico/termino/NavMesh falhou.");
        Debug.Log("PASS guardiao Rogue: dois avisos,direcao fixa,primeiro desviado/segundo18HP uma vez.");

        Fixture(EnemyAI.Comportamento.Flanqueador,new Vector3(-4,0,0),Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();skill=enemy.GetComponent<EnemySpecialAttack>();skill.investida.repeticoes=2;
        end=Time.time+2;while(Get(skill,"fase").ToString()!="Investida"&&Time.time<end)yield return null;
        var obstacle=Item("Charge wall",Vector3.zero).AddComponent<BoxCollider>();obstacle.transform.position=enemy.transform.position+Vector3.right*1.3f+Vector3.up;obstacle.size=new Vector3(.3f,3,6);Physics.SyncTransforms();
        end=Time.time+.5f;while(Time.time<end)yield return null;
        Assert(enemy.transform.position.x<obstacle.transform.position.x&&player.GetComponent<Vida>().VidaAtual==100&&enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Dash atravessou parede ou saiu do NavMesh.");
        enemy.GetComponent<Vida>().ReceberDano(10000);warning=(GameObject)Get(skill,"warning");Assert(!skill.Ativo&&!warning.activeSelf,"Morte nao limpou aviso/segunda investida.");

        Fixture(EnemyAI.Comportamento.Distante,new Vector3(6.5f,0,0),Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();skill=enemy.GetComponent<EnemySpecialAttack>();
        skill.rajada.circular=true;skill.rajada.quantidade=12;skill.rajada.preparo=.85f;skill.rajada.dano=19;
        enemy.projetil=AssetDatabase.LoadAssetAtPath<EnemyAI>(FinalEncounterSetup.GuardiansFolder+"/MageGuardian.prefab").projetil;
        end=Time.time+2;while(!skill.Preparando&&Time.time<end)yield return null;Assert(skill.Preparando,"Nova nao preparou.");
        warning=(GameObject)Get(skill,"warning");Assert(warning!=null&&warning.activeSelf,"Nova sem aviso.");before=enemy.transform.position;
        GamePause.Definir(true);float realEnd=Time.unscaledTime+.2f;while(Time.unscaledTime<realEnd)yield return null;
        Assert(skill.Preparando&&Vector3.Distance(before,enemy.transform.position)<.001f,"Nova ignorou pause.");GamePause.Definir(false);
        end=Time.time+2;while(Get(skill,"fase").ToString()!="Recuperacao"&&Time.time<end)yield return null;
        shots=UnityEngine.Object.FindObjectsOfType<Projectile>().Where(p=>p.dono==enemy.transform&&p.dano==19).ToArray();
        Assert(shots.Length==12&&shots.Any(p=>Vector3.Dot(shots[0].transform.forward,p.transform.forward)<-.99f)&&Vector3.Distance(before,enemy.transform.position)>.1f&&!warning.activeSelf,"Nova precisa12 tiros/360graus,movimento e aviso limpo.");
        Debug.Log("PASS guardiao Mage: nova12/360graus,movimento,preparo/pausa e aviso limpo.");

        Fixture(EnemyAI.Comportamento.Guerreiro,Vector3.forward*2,Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();enemy.velocidade=0;enemy.GetComponent<EnemySpecialAttack>().habilitado=false;
        var meleeCombat=player.gameObject.AddComponent<PlayerCombat>();meleeCombat.enabled=false;meleeCombat.danoPrimario=10;
        var warrior=player.gameObject.AddComponent<PlayerMelee>();warrior.alcance=4;
        int swordSounds=UnderdogAudio.Instance!=null?UnderdogAudio.Instance.Count(AudioCue.WarriorSwing):0;
        Set(enemy,"momentoDoGolpe",Time.time+10);before=enemy.transform.position;EmitMelee(meleeCombat,warrior);
        if(UnderdogAudio.Instance!=null)Assert(UnderdogAudio.Instance.Count(AudioCue.WarriorSwing)==swordSounds+1,"Evento duplicado reproduziu golpe extra.");
        Assert(enemy.GetComponent<Vida>().VidaAtual==90&&enemy.GetComponent<CombatDisplacement>().Ativo&&(float)Get(enemy,"momentoDoGolpe")<0,"Evento primario deve empurrar/cancelar basico uma vez.");
        end=Time.time+.45f;while(Time.time<end)yield return null;
        Assert(enemy.transform.position.z>before.z+.8f&&!enemy.GetComponent<CombatDisplacement>().Ativo&&enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Impacto maior deve abrir espaco,terminar e respeitar NavMesh.");
        Set(enemy,"momentoDoGolpe",Time.time+10);EmitMelee(meleeCombat,warrior);
        Assert(enemy.GetComponent<Vida>().VidaAtual==80&&!enemy.GetComponent<CombatDisplacement>().Ativo&&(float)Get(enemy,"momentoDoGolpe")<0,"Combo durante intervalo precisa cancelar basico mesmo sem novo empurrao.");
        Set(warrior,"proximoEmpurraoPrimario",float.NegativeInfinity);skill=enemy.GetComponent<EnemySpecialAttack>();skill.habilitado=true;
        var phase=typeof(EnemySpecialAttack).GetField("fase",Private);phase.SetValue(skill,Enum.ToObject(phase.FieldType,1));Set(skill,"until",Time.time+1);
        EmitMelee(meleeCombat,warrior);Assert(enemy.GetComponent<Vida>().VidaAtual==70&&skill.Preparando&&!enemy.GetComponent<CombatDisplacement>().Ativo,"Combo nao deve cancelar especial em preparacao.");
        skill.Cancelar();GamePause.Definir(true);EmitMelee(meleeCombat,warrior);Assert(enemy.GetComponent<Vida>().VidaAtual==70,"Pause deve bloquear impacto.");GamePause.Definir(false);
        Debug.Log("PASS Warrior primario: evento duplicado ignorado,basico interrompido,espaco real,intervalo e especial protegido.");

        Fixture(EnemyAI.Comportamento.Guerreiro,Vector3.forward*2,Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();enemy.velocidade=0;enemy.GetComponent<EnemySpecialAttack>().habilitado=false;
        meleeCombat=player.gameObject.AddComponent<PlayerCombat>();meleeCombat.enabled=false;meleeCombat.danoPrimario=10;warrior=player.gameObject.AddComponent<PlayerMelee>();
        var barrier=Item("Primary impact wall",Vector3.forward*2.5f+Vector3.up).AddComponent<BoxCollider>();barrier.size=new Vector3(6,3,.2f);Physics.SyncTransforms();
        EmitMelee(meleeCombat,warrior);end=Time.time+.3f;while(Time.time<end)yield return null;
        Assert(enemy.transform.position.z<barrier.transform.position.z-.3f&&enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Combo empurrou atraves da parede ou para fora do NavMesh.");
        Debug.Log("PASS Warrior primario: parede solida preservada durante empurrao.");

        Fixture(EnemyAI.Comportamento.Guerreiro,Vector3.forward*3,Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();enemy.velocidade=0;enemy.GetComponent<EnemySpecialAttack>().habilitado=false;
        var mageCombat=player.gameObject.AddComponent<PlayerCombat>();mageCombat.enabled=false;mageCombat.danoPrimario=10;
        mageCombat.projectilePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(GameplayAssets.Folder+"/ArcanePrimary.prefab");mageCombat.spellSpawnPoint=Item("Mage cast point",Vector3.up*1.1f).transform;
        int casts=UnderdogAudio.Instance!=null?UnderdogAudio.Instance.Count(AudioCue.MageCast):0;
        int impacts=UnderdogAudio.Instance!=null?UnderdogAudio.Instance.Count(AudioCue.MagicImpact):0;
        Set(enemy,"momentoDoGolpe",Time.time+10);EmitMelee(mageCombat,null);
        if(UnderdogAudio.Instance!=null)Assert(UnderdogAudio.Instance.Count(AudioCue.MageCast)==casts+1,"Disparo real precisa produzir um som,nao dois pelo evento duplicado.");
        var playerShots=UnityEngine.Object.FindObjectsOfType<Projectile>().Where(p=>p.dono==player).ToArray();
        Assert(playerShots.Length==1&&playerShots[0].empurrao==9&&playerShots[0].duracaoEmpurrao==.28f,"Magia precisa configurar mesmo impacto sem duplicar evento.");
        before=enemy.transform.position;playerShots[0].Avancar(1);playerShots[0].Avancar(1);
        if(UnderdogAudio.Instance!=null)Assert(UnderdogAudio.Instance.Count(AudioCue.MagicImpact)==impacts+1,"Colisao/evento repetido duplicou som de impacto.");
        Assert(enemy.GetComponent<Vida>().VidaAtual==90&&enemy.GetComponent<CombatDisplacement>().Ativo&&(float)Get(enemy,"momentoDoGolpe")<0,"Magia deve cancelar basico e aplicar impacto unico.");
        end=Time.time+.45f;while(Time.time<end)yield return null;
        Assert(enemy.transform.position.z>before.z+.8f&&enemy.GetComponent<NavMeshAgent>().isOnNavMesh,"Magia precisa afastar sem sair da malha.");
        Debug.Log("PASS impacto Mago jogador: configuracao por disparo,eventos/dano unicos,cancelamento,afastamento e NavMesh.");

        Fixture(EnemyAI.Comportamento.Distante,new Vector3(6.5f,0,0),Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();skill=enemy.GetComponent<EnemySpecialAttack>();ConfigureExplosive(skill);
        end=Time.time+2;while(!skill.Preparando&&Time.time<end)yield return null;
        var charge=(GameObject)Get(skill,"cargaAtual");Assert(charge!=null&&charge.activeSelf&&skill.BloqueiaMovimento,"Explosivo precisa de carga visivel e Mage parado.");
        before=enemy.transform.position;var scale=charge.transform.localScale;end=Time.time+.3f;while(Time.time<end)yield return null;
        Assert(Vector3.Distance(before,enemy.transform.position)<.02f&&charge.transform.localScale.magnitude>scale.magnitude,"Carga deve crescer sem perseguir durante preparo.");
        Assert(!UnityEngine.Object.FindObjectsOfType<Projectile>().Any(p=>p.dono==enemy.transform&&p.raioExplosao>0),"Explosivo disparou antes de carregar.");
        scale=charge.transform.localScale;GamePause.Definir(true);realEnd=Time.unscaledTime+.2f;while(Time.unscaledTime<realEnd)yield return null;
        Assert(skill.Preparando&&charge.transform.localScale==scale,"Pausa precisa suspender carga.");GamePause.Definir(false);
        while(skill.Preparando&&(float)Get(skill,"until")-Time.time>.3f)yield return null;
        locked=(Vector3)Get(skill,"direction");player.position+=Vector3.forward*2;Physics.SyncTransforms();
        end=Time.time+1;while(skill.Preparando&&Time.time<end)yield return null;
        shots=UnityEngine.Object.FindObjectsOfType<Projectile>().Where(p=>p.dono==enemy.transform&&p.raioExplosao>0).ToArray();
        Assert(shots.Length==1&&shots[0].dano==20&&shots[0].velocidade==8&&shots[0].raioExplosao==2&&Vector3.Angle(locked,shots[0].transform.forward)<.1f&&(charge==null||!charge.activeSelf),"Explosivo precisa de tiro unico20/8/2,mira travada e carga limpa.");
        before=enemy.transform.position;end=Time.time+.35f;while(Time.time<end)yield return null;
        Assert(skill.Ativo&&skill.BloqueiaMovimento&&Vector3.Distance(before,enemy.transform.position)<.02f,"Mage precisa de janela de recuperacao apos explosivo.");
        end=Time.time+2;while(skill.Ativo&&Time.time<end)yield return null;Set(enemy,"momentoDoGolpe",-1f);Set(skill,"nextUse",-1f);
        end=Time.time+2;while(!skill.Preparando&&Time.time<end)yield return null;
        Assert(skill.Preparando&&!(bool)Get(skill,"usandoExplosivo")&&!skill.BloqueiaMovimento,"Especial seguinte precisa alternar para nova movel.");
        end=Time.time+2;while(skill.Preparando&&Time.time<end)yield return null;
        Assert(UnityEngine.Object.FindObjectsOfType<Projectile>().Count(p=>p.dono==enemy.transform&&p.dano==10)==8,"Nova balanceada precisa de8 tiros; confira o projetil basico da fixture.");
        end=Time.time+2;while(skill.Ativo&&Time.time<end)yield return null;Set(enemy,"momentoDoGolpe",-1f);Set(skill,"nextUse",-1f);
        end=Time.time+2;while(!skill.Preparando&&Time.time<end)yield return null;charge=(GameObject)Get(skill,"cargaAtual");
        Assert(charge!=null,"Explosivo deve voltar depois da nova.");enemy.Empurrar(Vector3.right,3,.1f);
        Assert(!skill.Ativo&&(charge==null||!charge.activeSelf),"Interrupcao forte precisa limpar carga.");
        end=Time.time+.2f;while(Time.time<end)yield return null;Set(enemy,"momentoDoGolpe",-1f);Set(skill,"nextUse",-1f);
        end=Time.time+2;while(!skill.Preparando&&Time.time<end)yield return null;charge=(GameObject)Get(skill,"cargaAtual");enemy.GetComponent<Vida>().ReceberDano(10000);
        Assert(!skill.Ativo&&(charge==null||!charge.activeSelf),"Morte precisa cancelar carga sem disparar.");
        Debug.Log("PASS Mage explosivo: carga crescente/pausa,parada e recuperacao,mira travada,tiro unico20/8/2,nova8 alternada,interrupcao e morte.");

        Fixture(EnemyAI.Comportamento.Distante,new Vector3(6.5f,0,0),Vector3.zero);
        frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;Bind();enemy.GetComponent<EnemySpecialAttack>().habilitado=false;
        var explosivePrefab=AssetDatabase.LoadAssetAtPath<Projectile>(MageThreatAssets.Folder+"/EnemyExplosive.prefab");
        var extraCollider=new GameObject("Player second collider");extraCollider.transform.SetParent(player,false);extraCollider.AddComponent<SphereCollider>().center=Vector3.up;
        var explosiveShot=UnityEngine.Object.Instantiate(explosivePrefab,player.position+Vector3.back*4+Vector3.up*1.1f,Quaternion.identity);explosiveShot.Configurar(enemy.transform,20,8,true);Physics.SyncTransforms();explosiveShot.Avancar(1);explosiveShot.Avancar(1);
        Assert(player.GetComponent<Vida>().VidaAtual==80,"Explosivo direto/area/colliders nao podem duplicar dano.");
        player.GetComponent<Vida>().Curar(20);var blastWall=Item("Explosion cover",Vector3.back*1.2f+Vector3.up).AddComponent<BoxCollider>();blastWall.size=new Vector3(5,3,.2f);Physics.SyncTransforms();
        explosiveShot=UnityEngine.Object.Instantiate(explosivePrefab,player.position+Vector3.back*4+Vector3.up*1.1f,Quaternion.identity);explosiveShot.Configurar(enemy.transform,20,8,true);explosiveShot.Avancar(1);
        Assert(player.GetComponent<Vida>().VidaAtual==100,"Parede deve bloquear dano da explosao.");
        Debug.Log("PASS Mage explosivo: dano direto/area unico e parede protege jogador.");
    }
    static void ConfigureExplosive(EnemySpecialAttack skill)
    {
        skill.GetComponent<EnemyAI>().projetil=AssetDatabase.LoadAssetAtPath<EnemyAI>(FinalEncounterSetup.GuardiansFolder+"/MageGuardian.prefab").projetil;
        skill.explosivo.habilitado=true;skill.explosivo.projetil=AssetDatabase.LoadAssetAtPath<Projectile>(MageThreatAssets.Folder+"/EnemyExplosive.prefab");skill.explosivo.carga=AssetDatabase.LoadAssetAtPath<GameObject>(MageThreatAssets.Folder+"/ChargedCast.prefab");
        skill.rajada.circular=true;skill.rajada.quantidade=8;skill.rajada.preparo=1;skill.rajada.recuperacao=.65f;skill.rajada.cooldown=8;skill.rajada.dano=10;
    }
    static void EmitMelee(PlayerCombat combat,PlayerMelee melee)
    {
        combat.enabled=true;Set(combat,"animator",combat.GetComponent<Animator>());Set(combat,"vida",combat.GetComponent<Vida>());Set(combat,"melee",melee);Set(combat,"direcaoMira",Vector3.forward);
        Set(combat,"ataquePendente",true);Set(combat,"tipoPendente",0);combat.LancarMagia();combat.LancarMagia();combat.enabled=false;
    }
    static object Get(object target,string name)=>target.GetType().GetField(name,Private).GetValue(target);
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,Private).SetValue(target,value);
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
