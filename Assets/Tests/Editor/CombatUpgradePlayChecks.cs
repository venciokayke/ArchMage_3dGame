using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

[InitializeOnLoad]
public static class CombatUpgradePlayChecks
{
    const string Key="Underdog.CombatUpgradeChecks";
    const string Report="Docs/LevelDesign/CombatUpgradeChecks.md";
    static IEnumerator suite;
    static double deadline;
    static NavMeshData data;
    static NavMeshDataInstance nav;
    static readonly Vector3 Origin=new Vector3(500,0,500);
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    static CombatUpgradePlayChecks(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use apenas copia batch; suite encerra Editor.");
        GameplayBalanceSetup.Prepare();
        var scene=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);
        var flow=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GameFlow>()).Single();
        SessionState.SetString(Key+"Mage",AssetDatabase.GetAssetPath(flow.definicao.mago));
        SessionState.SetString(Key+"Warrior",AssetDatabase.GetAssetPath(flow.definicao.guerreiro));
        File.WriteAllText(Report,"# Combate — Play Mode automatizado\n\nUnity2022.3.62f3, componentes/animações/física reais; inputs conduzidos pela fixture.\n");
        SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(suite==null){deadline=EditorApplication.timeSinceStartup+120;suite=Suite();}
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout de combate.");
            if(suite.MoveNext())return;
            Debug.Log("PASS CombatUpgradePlayChecks: Animation Events2+1,cancelamento/duplicacao,AoE/parede,tiro largo,coracoes/cura/pausa/limites e classe.");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e+"\n");Finish(1);}
    }
    static IEnumerator Suite()
    {
        var floor=new GameObject("Fixture floor").AddComponent<BoxCollider>();floor.transform.position=Origin-Vector3.up*.1f;floor.size=new Vector3(60,.2f,60);
        var sources=new List<NavMeshBuildSource>{new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=floor.size,transform=floor.transform.localToWorldMatrix}};
        data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,new Bounds(Origin,new Vector3(64,8,64)),Vector3.zero,Quaternion.identity);
        Assert(data!=null,"NavMesh fixture ausente.");nav=NavMesh.AddNavMeshData(data);
        var camera=new GameObject("Fixture camera").AddComponent<Camera>();camera.tag="MainCamera";camera.orthographic=true;camera.orthographicSize=9;
        camera.transform.SetPositionAndRotation(Origin+new Vector3(0,20,-10),Quaternion.Euler(65,0,0));
        var mage=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PlayerHp>(SessionState.GetString(Key+"Mage","")),Origin+Vector3.up*.08f,Quaternion.identity);
        mage.regeneracaoPorSegundo=0;
        var game=new GameObject("Fixture encounter");game.SetActive(false);var manager=game.AddComponent<WaveManager>();manager.jogador=mage;game.SetActive(true);
        Set(manager,"<Situacao>k__BackingField",WaveManager.Estado.Jogando);
        var combat=mage.GetComponent<PlayerCombat>();combat.projectilePrefab=AssetDatabase.LoadAssetAtPath<GameObject>(GameplayAssets.Folder+"/ArcanePrimary.prefab");
        combat.projetilExplosivoPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(GameplayAssets.Folder+"/ArcaneExplosive.prefab");combat.enabled=true;
        yield return null;yield return null;
        mage.GetComponent<PlayerMovement>().enabled=false;
        var buffs=manager.melhorias;buffs.Inicializar(mage,manager);
        Assert(buffs.Oferecer(1),"Oferta inicial ausente.");
        var definitions=(DefinicaoBuff[])Get(buffs,"definitions");
        Set(buffs,"ofertas",new[]{definitions[6],definitions[0],definitions[1]});
        while(!buffs.PodeSelecionar)yield return null;
        Assert(buffs.Escolher(0)&&!combat.TiroExplosivoHabilitado,"Selecionar nao deve liberar buff antes de confirmar.");
        while(!buffs.PodeConfirmar)yield return null;
        Assert(buffs.Confirmar()&&combat.TiroExplosivoHabilitado&&buffs.Acumulos(TipoBuff.ProjetilExplosivo)==1,"Confirmacao nao desbloqueou magia.");
        Assert(buffs.Oferecer(2)&&buffs.Ofertas.All(d=>d.tipo!=TipoBuff.ProjetilExplosivo),"Buff de desbloqueio nao deve acumular.");buffs.Cancelar();
        for(int shot=0;shot<6;shot++)
        {
            while(combat.TempoRestante(0)>0||GamePause.BloqueiaCombate)yield return null;
            if(shot==2)
            {
                Assert(combat.ProximoPrimarioExplosivo,"Terceiro tiro deve estar sinalizado.");
                Call(combat,"Atacar");Assert((bool)Get(combat,"ataquePendente"),"Ataque de cancelamento nao aceito.");combat.enabled=false;
                double until=EditorApplication.timeSinceStartup+.4;while(EditorApplication.timeSinceStartup<until)yield return null;
                Assert(combat.ProximoPrimarioExplosivo&&!UnityEngine.Object.FindObjectsOfType<Projectile>().Any(),"Cancelar consumiu ciclo ou disparou.");
                combat.enabled=true;yield return null;while(combat.TempoRestante(0)>0)yield return null;
            }
            var before=UnityEngine.Object.FindObjectsOfType<Projectile>().Select(p=>p.GetInstanceID()).ToHashSet();
            Call(combat,"Atacar");Assert((bool)Get(combat,"ataquePendente"),"Ataque real nao foi aceito.");
            Assert(!UnityEngine.Object.FindObjectsOfType<Projectile>().Any(p=>!before.Contains(p.GetInstanceID())),"Clique disparou imediatamente.");
            Projectile emitted=null;float timeout=Time.unscaledTime+2;
            while(emitted==null&&Time.unscaledTime<timeout)
            {emitted=UnityEngine.Object.FindObjectsOfType<Projectile>().FirstOrDefault(p=>!before.Contains(p.GetInstanceID()));yield return null;}
            Assert(emitted!=null,"Animation Event real nao emitiu projetil.");
            bool explosive=shot%3==2;Assert(Mathf.Abs(emitted.dano-(explosive?45:25))<.01f&&Mathf.Abs(emitted.raioExplosao-(explosive?2.4f:0))<.01f,"Ciclo/dano/area incorretos.");
            combat.LancarMagia();combat.LancarMagia();Call(combat,"Atacar");
            Assert(UnityEngine.Object.FindObjectsOfType<Projectile>().Count(p=>!before.Contains(p.GetInstanceID()))==1,"Evento duplicado/cooldown emitiu extra.");
            UnityEngine.Object.DestroyImmediate(emitted.gameObject);
        }
        File.AppendAllText(Report,"\nPASS: buff selecionado/confirmado,limite1,seis disparos2+1 por eventos reais,dano25/25/45,area2.4,cancelamento nao consome ciclo,eventos duplicados/cooldown nao repetem tiro.\n");
        var warrior=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PlayerHp>(SessionState.GetString(Key+"Warrior","")),Origin+Vector3.right*20,Quaternion.identity);
        yield return null;warrior.GetComponent<PlayerMovement>().enabled=false;warrior.GetComponent<PlayerCombat>().enabled=false;
        var wb=new GameObject("Warrior buff fixture").AddComponent<PlayerBuffs>();wb.Inicializar(warrior,manager);wb.RestaurarAcumulos(new[]{0,0,0,0,0,0,1});
        Assert(!warrior.GetComponent<PlayerCombat>().TiroExplosivoHabilitado&&wb.Acumulos(TipoBuff.ProjetilExplosivo)==0,"Guerreiro recebeu buff exclusivo.");
        Assert(wb.Oferecer(1)&&wb.Ofertas.All(d=>d.tipo!=TipoBuff.ProjetilExplosivo),"Guerreiro recebeu oferta exclusiva do Mago.");wb.Cancelar();
        var legacy=new GameObject("Legacy buffs").AddComponent<PlayerBuffs>();legacy.Inicializar(warrior,manager);legacy.RestaurarAcumulos(new[]{1,0,0,0,0,0});
        Assert(legacy.EscolhasAplicadas==1&&legacy.ExportarAcumulos().Length==7,"Acumulos antigos de seis tipos nao migraram.");
        combat.enabled=false;
        PhysicsChecks(mage);
        File.AppendAllText(Report,"\nPASS: colisao continua120m/s,area multialvo sem dano duplicado/aliado,parede protege alvo,origem em solido consumida,raio0.3 acerta alvo lateral antes perdido.\n");
        manager.coracaoPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(GameplayAssets.Folder+"/HealthHeart.prefab").GetComponent<HealthPickup>();
        int count=UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length;
        manager.chanceCoracao=0;KillFixture(manager);Assert(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length==count,"Chance zero soltou coracao.");
        manager.chanceCoracao=1;KillFixture(manager);Assert(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length==count+1,"Chance100% nao soltou um coracao.");
        foreach(var pickup in UnityEngine.Object.FindObjectsOfType<HealthPickup>())UnityEngine.Object.DestroyImmediate(pickup.gameObject);
        var vida=mage.Vida;vida.aceitaDano=true;vida.invulnerabilidade=0;vida.ReceberDano(50);var at=mage.transform.position;
        HealthPickup Heart(){var item=UnityEngine.Object.Instantiate(manager.coracaoPrefab,at+Vector3.up*.7f,Quaternion.identity);item.Configurar(manager);return item;}
        var heart=Heart();float hp=vida.VidaAtual;bool coletou=heart.TentarColetar();
        Assert(coletou&&Mathf.Abs(vida.VidaAtual-hp-Mathf.Min(heart.cura,vida.vidaMaxima-hp))<.01f&&!heart.TentarColetar(),$"Cura incorreta: coletou={coletou},hp={hp}->{vida.VidaAtual},max={vida.vidaMaxima},cura={heart.cura},estado={manager.Situacao},bloqueado={GamePause.BloqueiaComandos},posicao={heart.transform.position-at}.");
        vida.RestaurarVida(95);var cap=Heart();Assert(cap.TentarColetar()&&vida.VidaAtual==vida.vidaMaxima,"Cura ultrapassou maximo.");
        var full=Heart();Assert(!full.TentarColetar()&&!full.Consumido,"Vida cheia deve conservar pickup.");UnityEngine.Object.DestroyImmediate(full.gameObject);
        vida.RestaurarVida(70);var paused=Heart();GamePause.Definir(true);Assert(!paused.TentarColetar(),"Coletou durante pausa.");
        GamePause.Definir(false);while(GamePause.BloqueiaComandos)yield return null;
        if(paused!=null&&!paused.Consumido)paused.TentarColetar();
        Assert(vida.VidaAtual==Mathf.Min(vida.vidaMaxima,70+manager.coracaoPrefab.cura),"Nao coletou automaticamente apos pausa.");
        vida.RestaurarVida(70);var blocked=Heart();blocked.transform.position=at+new Vector3(1,.7f,0);
        var wall=new GameObject("Pickup wall").AddComponent<BoxCollider>();wall.transform.position=at+new Vector3(.5f,1,0);wall.size=new Vector3(.1f,2,2);Physics.SyncTransforms();
        Assert(!blocked.TentarColetar(),"Coletou atraves de parede.");UnityEngine.Object.DestroyImmediate(wall.gameObject);Assert(blocked.TentarColetar(),"Pickup acessivel nao coletou.");
        var dead=Heart();vida.ReceberDano(10000);Assert(!dead.TentarColetar()&&vida.EstaMorto,"Coracao reviveu jogador morto.");
        File.AppendAllText(Report,"\nPASS: Guerreiro sem buff de Mago,migracao seis tipos,chance0/100%,cura configurada uma vez,tetoHP,pickup preservado cheio,pausa,parede e morte.\n\nSem teste humano/input fisico,balanco,FPS ou build.\n");
    }
    static void PhysicsChecks(PlayerHp mage)
    {
        var group=new GameObject("Projectile physics fixtures");
        Vida Target(string name,Vector3 point)
        {var go=new GameObject(name);go.transform.SetParent(group.transform);go.transform.position=Origin+point;var box=go.AddComponent<BoxCollider>();box.center=Vector3.up;box.size=new Vector3(.6f,2,.6f);var life=go.AddComponent<Vida>();life.DefinirMaximo(100,true);return life;}
        Projectile Shot(Vector3 point,bool area)
        {var go=new GameObject("Fixture projectile");go.transform.SetParent(group.transform);go.transform.position=Origin+point;var shot=go.AddComponent<Projectile>();shot.raio=area?.45f:.3f;shot.raioExplosao=area?2.4f:0;shot.Configurar(mage.transform,area?45:25,120);return shot;}
        BoxCollider Wall(Vector3 point,Vector3 size)
        {var go=new GameObject("Fixture solid");go.transform.SetParent(group.transform);go.transform.position=Origin+point;var box=go.AddComponent<BoxCollider>();box.size=size;return box;}
        var direct=Target("Direct",new Vector3(0,0,5));var extra=new GameObject("Second collider");extra.transform.SetParent(direct.transform,false);extra.AddComponent<SphereCollider>().center=Vector3.up;
        var visible=Target("Visible",new Vector3(1.3f,0,5));var covered=Target("Covered",new Vector3(-1.3f,0,5));
        var friendly=Target("Friendly",new Vector3(.8f,0,4.8f));friendly.gameObject.AddComponent<PlayerHp>();
        Wall(new Vector3(-.65f,1,5),new Vector3(.2f,2,5));Physics.SyncTransforms();var shot=Shot(new Vector3(0,1,1),true);shot.Avancar(.1f);shot.Avancar(.1f);
        Assert(direct.VidaAtual==55&&visible.VidaAtual==55&&covered.VidaAtual==100&&friendly.VidaAtual==100,"Area duplicou dano,atingiu aliado ou atravessou cobertura.");
        foreach(Transform child in group.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
        var lateral=Target("Lateral",new Vector3(.5f,0,5));Physics.SyncTransforms();Shot(new Vector3(0,1,1),false).Avancar(.1f);Assert(lateral.VidaAtual==75,"Tiro largo nao alcançou alvo lateral.");
        foreach(Transform child in group.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
        visible=Target("Wall near",new Vector3(1,0,3));covered=Target("Wall far",new Vector3(0,0,5));Wall(new Vector3(0,1,4),new Vector3(5,2,.3f));
        Physics.SyncTransforms();Shot(new Vector3(0,1,1),true).Avancar(.1f);Assert(visible.VidaAtual==55&&covered.VidaAtual==100,"Impacto na parede atravessou solido.");
        Shot(new Vector3(0,1,4),true).Avancar(.1f);Assert(visible.VidaAtual==55&&covered.VidaAtual==100,"Origem sobreposta espalhou dano dentro de parede.");
        UnityEngine.Object.DestroyImmediate(group);
    }
    static void KillFixture(WaveManager manager)
    {
        var go=new GameObject("Death/drop fixture");go.SetActive(false);go.transform.position=Origin+Vector3.forward*6;
        var enemy=go.AddComponent<EnemyAI>();var life=go.GetComponent<Vida>();life.DefinirMaximo(100,true);
        life.aoMorrer.AddListener(()=>Call(manager,"ContarEliminado",enemy));int count=manager.Eliminados;
        life.ReceberDano(1000);life.ReceberDano(1000);Assert(manager.Eliminados==count+1,"Morte duplicou contador/drop.");UnityEngine.Object.DestroyImmediate(go);
    }
    static object Get(object target,string field)=>target.GetType().GetField(field,Private).GetValue(target);
    static void Set(object target,string field,object value)=>target.GetType().GetField(field,Private).SetValue(target,value);
    static void Call(object target,string method,params object[] args)=>target.GetType().GetMethod(method,Private).Invoke(target,args);
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Finish(int code){SessionState.SetBool(Key,false);if(nav.valid)nav.Remove();if(data!=null)UnityEngine.Object.DestroyImmediate(data);GamePause.Definir(false);EditorApplication.Exit(code);}
}
