using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class HealingChecks
{
    const string Key="Underdog.HealingChecks";
    const string Report="Docs/LevelDesign/HealingChecks.md";
    const BindingFlags Private=BindingFlags.NonPublic|BindingFlags.Instance;
    static IEnumerator suite;
    static int classe,phase;
    static double deadline;
    static HealingChecks(){EditorApplication.update+=Tick;}
    public static void EditChecks()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia batch.");
        var protectedPaths=new[]{"Assets/Prefabs/Warrior.prefab","Assets/Scenes/MainMenu.unity","ProjectSettings/EditorBuildSettings.asset","Assets/Generated/ContinuousSurvival/Guarnicao.asset","Assets/Generated/ContinuousSurvival/Patio.asset"};
        var files=protectedPaths.ToDictionary(p=>p,File.ReadAllBytes);
        var snapshots=GameplayBalanceSetup.Scenes.Select(path=>
        {
            var scene=EditorSceneManager.OpenScene(path);var roots=scene.GetRootGameObjects();var w=roots.SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();var camera=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>()).Single();
            return (path,w.chanceCoracao,goal:w.encontro,poses:roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix),rotation:camera.transform.rotation,lens:JsonUtility.ToJson(camera.m_Lens),enemies:new[]{w.basico,w.rapido,w.distante}.Select(AssetDatabase.GetAssetPath).ToArray(),nav:roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>(true)).Where(n=>n.enabled).Select(n=>AssetDatabase.GetAssetPath(n.dados)).ToArray());
        }).ToArray();
        string heartGuid=AssetDatabase.AssetPathToGUID(HealingSetup.HeartPath);
        HealingSetup.Prepare();
        foreach(var saved in snapshots)
        {
            var scene=EditorSceneManager.OpenScene(saved.path);var roots=scene.GetRootGameObjects();var w=roots.SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();var camera=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>()).Single();
            var poses=roots.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix);
            Assert(w.coracaoPrefab!=null&&w.coracaoPrefab.cura==25&&w.coracaoPrefab.efeitoColeta!=null&&w.chanceCoracao==saved.chanceCoracao&&w.encontro==saved.goal,"Drop/configuracao incorretos.");
            Assert(saved.poses.All(p=>poses.TryGetValue(p.Key,out var value)&&value==p.Value)&&saved.rotation==camera.transform.rotation&&saved.lens==JsonUtility.ToJson(camera.m_Lens),"Mapa/camera alterado.");
            Assert(saved.enemies.SequenceEqual(new[]{w.basico,w.rapido,w.distante}.Select(AssetDatabase.GetAssetPath))&&saved.nav.SequenceEqual(roots.SelectMany(g=>g.GetComponentsInChildren<ArenaNavigation>(true)).Where(n=>n.enabled).Select(n=>AssetDatabase.GetAssetPath(n.dados))),"Prefabs inimigos/NavMesh alterados.");
        }
        var heart=AssetDatabase.LoadAssetAtPath<HealthPickup>(HealingSetup.HeartPath);
        Assert(AssetDatabase.AssetPathToGUID(HealingSetup.HeartPath)==heartGuid&&heart.GetComponentInChildren<ParticleSystem>()!=null&&heart.GetComponentsInChildren<Collider>(true).Length==0&&heart.GetComponent<Projectile>()==null,"GUID,particulas ou colisao incorretos.");
        var after=GameplayBalanceSetup.Scenes.Concat(new[]{HealingSetup.HeartPath,HealingSetup.FeedbackPath}).ToDictionary(p=>p,File.ReadAllBytes);HealingSetup.Prepare();
        Assert(after.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&files.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Idempotencia ou arquivos protegidos alterados.");
        string fixture=HealingSetup.Folder+"/PrefabCheck.unity",actorPath=HealingSetup.Folder+"/ActorCheck.prefab";
        try
        {
            var scene=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);EditorSceneManager.SaveScene(scene,fixture,true);scene=EditorSceneManager.OpenScene(fixture);
            var w=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();var actor=w.jogador;var controller=actor.GetComponent<Animator>().runtimeAnimatorController;
            PrefabUtility.SaveAsPrefabAssetAndConnect(actor.gameObject,actorPath,InteractionMode.AutomatedAction);
            Assert(w.jogador==actor&&PrefabUtility.GetPrefabAssetType(actor)==PrefabAssetType.Variant,"Conexao de prefab quebrou ator.");EditorSceneManager.SaveScene(scene);
            scene=EditorSceneManager.OpenScene(fixture);w=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();var cam=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>()).Single();
            Assert(w.jogador.GetComponent<Animator>().runtimeAnimatorController==controller&&cam.Follow.IsChildOf(w.jogador.transform)&&w.jogador.GetComponent<PlayerCombat>().spellSpawnPoint.IsChildOf(w.jogador.transform),"Prefab perdeu Animator/camera/spawnpoint.");
        }
        finally{EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);AssetDatabase.DeleteAsset(fixture);AssetDatabase.DeleteAsset(actorPath);}
        File.WriteAllText(Report,"# Cura — verificações\n\nPASS Edit Mode2022.3.62f3: conexao3cenas,25HP,particulas/feedback,GUID preservado,sem collider/projetil,mesmos prefabs inimigos/Warrior/mapas/camera/NavMesh/progressao/menu/build e ferramenta idempotente.\n");
        Debug.Log("PASS Healing Edit: referencias,prefabs,progressao,Warrior e idempotencia.");
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite exclusiva de copia batch.");
        File.WriteAllText(Report,"# Cura — Play Mode automatizado\n\nUnity2022.3.62f3. Edit Mode e roundtrip de prefab executados separadamente; resultados no checkpoint CP29.\n");
        SessionState.SetBool(Key,true);EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");EditorApplication.isPlaying=true;
    }
    public static void Capture()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Captura somente na copia batch.");
        var scene=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);var roots=scene.GetRootGameObjects();
        var flow=roots.SelectMany(g=>g.GetComponentsInChildren<GameFlow>()).Single();string prefabPath=AssetDatabase.GetAssetPath(flow.definicao.mago);
        var angle=roots.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>()).Single().transform.rotation;
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=new Color(.4f,.4f,.45f);
        var camera=new GameObject("Preview camera").AddComponent<Camera>();camera.tag="MainCamera";camera.transform.SetPositionAndRotation(Vector3.up-angle*Vector3.forward*15,angle);camera.orthographic=true;camera.orthographicSize=3;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.035f,.05f);
        var light=new GameObject("Preview light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.2f;light.transform.rotation=Quaternion.Euler(40,-30,0);
        var actor=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath));actor.transform.position=Vector3.zero;
        var anim=actor.GetComponent<Animator>();var idle=anim.runtimeAnimatorController.animationClips.FirstOrDefault(c=>c.name.IndexOf("Idle",StringComparison.OrdinalIgnoreCase)>=0);if(idle!=null)idle.SampleAnimation(actor,0);
        var heart=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HealingSetup.HeartPath));heart.transform.position=new Vector3(-1.3f,.8f,0);heart.transform.rotation=angle;
        var feedback=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(HealingSetup.FeedbackPath));feedback.GetComponent<HealingFeedback>().Mostrar(actor.transform,10);feedback.GetComponent<HealingFeedback>().texto.transform.parent.rotation=angle;
        foreach(var ps in UnityEngine.Object.FindObjectsOfType<ParticleSystem>())ps.Simulate(.2f,true,true,true);Canvas.ForceUpdateCanvases();
        var target=new RenderTexture(1440,1000,24);var texture=new Texture2D(1440,1000,TextureFormat.RGB24,false);var old=RenderTexture.active;
        try
        {
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1440,1000),0,0);texture.Apply();
            Directory.CreateDirectory("Docs/LevelDesign/Captures");File.WriteAllBytes("Docs/LevelDesign/Captures/HealingFeedback.png",texture.EncodeToPNG());Debug.Log("PASS Healing capture: angulo existente,prefabs reais e texto parcial10HP.");
        }
        finally{camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(deadline==0)deadline=EditorApplication.timeSinceStartup+120;
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout de cura.");
            var flow=UnityEngine.Object.FindFirstObjectByType<GameFlow>();if(flow==null)return;
            if(phase==0){if(!flow.menu||UnityEngine.Object.FindFirstObjectByType<Canvas>()==null)return;phase=1;flow.Jogar(classe);return;}
            var w=UnityEngine.Object.FindFirstObjectByType<WaveManager>();if(w==null||w.Situacao!=WaveManager.Estado.Jogando)return;
            if(suite==null){w.StopAllCoroutines();suite=Suite(w);}
            if(suite.MoveNext())return;
            if(classe==0){classe=1;phase=0;suite=null;flow.Voltar();return;}
            Debug.Log("PASS Healing Play: duas classes,drops0/100%,cura25/parcial/unica,cheio,morte,parede,HUD,texto,efeitos,pausa e expiracao.");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e);Finish(1);}
    }
    static IEnumerator Suite(WaveManager w)
    {
        while(GamePause.BloqueiaComandos)yield return null;
        var p=w.jogador;p.regeneracaoPorSegundo=0;p.Vida.invulnerabilidade=0;
        Assert(w.coracaoPrefab!=null&&w.coracaoPrefab.efeitoColeta!=null,"Cenas sem prefab conectado.");
        var enemy=UnityEngine.Object.Instantiate(w.basico,w.spawnPoints.First(t=>t!=null).position,Quaternion.identity);Assert(w.RegistrarInimigo(enemy),"Registro ausente.");
        int pickups=UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length;w.chanceCoracao=0;enemy.GetComponent<Vida>().ReceberDano(10000);
        Assert(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length==pickups,"Chance0 soltou item.");
        UnityEngine.Object.DestroyImmediate(enemy.gameObject);
        enemy=UnityEngine.Object.Instantiate(w.basico,w.spawnPoints.First(t=>t!=null).position,Quaternion.identity);w.RegistrarInimigo(enemy);w.chanceCoracao=1;enemy.GetComponent<Vida>().ReceberDano(10000);enemy.GetComponent<Vida>().ReceberDano(10000);
        Assert(UnityEngine.Object.FindObjectsOfType<HealthPickup>().Length==pickups+1,"Drop100% ausente/duplicado.");
        UnityEngine.Object.DestroyImmediate(enemy.gameObject);
        foreach(var item in UnityEngine.Object.FindObjectsOfType<HealthPickup>())UnityEngine.Object.DestroyImmediate(item.gameObject);
        Assert(HealthPickup.PosicaoSegura(p.transform.position,out var safe),"Sem posicao sobre piso.");
        var solid=new GameObject("Blocked drop").AddComponent<BoxCollider>();solid.transform.position=safe;solid.size=Vector3.one*4;Physics.SyncTransforms();
        Assert(!HealthPickup.PosicaoSegura(p.transform.position,out _),"Drop dentro de solido.");UnityEngine.Object.DestroyImmediate(solid.gameObject);
        HealthPickup Heart(){var item=UnityEngine.Object.Instantiate(w.coracaoPrefab,p.transform.position+Vector3.up*.8f,Quaternion.identity);item.Configurar(w);return item;}
        p.Vida.ReceberDano(60);float before=p.Vida.VidaAtual;int heals=0;float amount=0;HealthPickup guarded=null;
        p.Vida.aoCurar.AddListener(value=>{heals++;amount=value;if(guarded!=null)Assert(!guarded.TentarColetar(),"Evento de cura recolheu o mesmo item novamente.");});
        var heart=Heart();guarded=heart;bool collected=heart.TentarColetar();bool repeated=heart.TentarColetar();guarded=null;
        Assert(collected&&!repeated&&p.Vida.VidaAtual==before+25&&heals==1&&amount==25,$"Cura duplicada/incorreta: coletou={collected},repetiu={repeated},hp={before}->{p.Vida.VidaAtual},max={p.Vida.vidaMaxima},cura={heart.cura},eventos={heals},quantidade={amount},bloqueio={GamePause.BloqueiaComandos}.");
        var effect=UnityEngine.Object.FindObjectsOfType<HealingFeedback>().Single();Assert(effect.Recuperado==25&&effect.texto.text=="+25 HP","Texto incorreto.");
        int frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        var ui=UnityEngine.Object.FindFirstObjectByType<GameInterface>();var fill=(UnityEngine.UI.Image)typeof(GameInterface).GetField("hpFill",Private).GetValue(ui);
        Assert(Mathf.Abs(((RectTransform)fill.transform).anchorMax.x-p.Vida.VidaAtual/p.Vida.vidaMaxima)<.001f&&fill.color.g>fill.color.r,"HUD nao atualizou/pulsou cura.");
        var textPosition=effect.texto.transform.parent.position;GamePause.Definir(true);float until=Time.unscaledTime+.15f;while(Time.unscaledTime<until)yield return null;
        Assert(effect!=null&&effect.texto.transform.parent.position==textPosition,"Efeito moveu durante pausa.");GamePause.Definir(false);while(GamePause.BloqueiaComandos)yield return null;
        UnityEngine.Object.DestroyImmediate(effect.gameObject);
        p.Vida.RestaurarVida(p.Vida.vidaMaxima-10);heart=Heart();Assert(heart.TentarColetar()&&p.Vida.VidaAtual==p.Vida.vidaMaxima,"Cura parcial excedeu maximo.");
        effect=UnityEngine.Object.FindObjectsOfType<HealingFeedback>().Single();Assert(effect.Recuperado==10&&effect.texto.text=="+10 HP","Texto parcial incorreto.");UnityEngine.Object.DestroyImmediate(effect.gameObject);
        heart=Heart();Assert(!heart.TentarColetar()&&!heart.Consumido,"Consumiu cheio.");UnityEngine.Object.DestroyImmediate(heart.gameObject);
        p.Vida.RestaurarVida(p.Vida.vidaMaxima-15);heart=Heart();GamePause.Recompensa(true);Assert(!heart.TentarColetar(),"Coletou durante recompensa.");GamePause.Recompensa(false);
        until=Time.time+.2f;while(!heart.Consumido&&Time.time<until)yield return null;
        Assert(p.Vida.VidaAtual==p.Vida.vidaMaxima,"Coleta automatica falhou.");
        foreach(var fx in UnityEngine.Object.FindObjectsOfType<HealingFeedback>())UnityEngine.Object.DestroyImmediate(fx.gameObject);
        p.Vida.RestaurarVida(p.Vida.vidaMaxima-30);heart=Heart();heart.transform.position=p.transform.position+Vector3.right+Vector3.up*.8f;
        var wall=new GameObject("Pickup wall").AddComponent<BoxCollider>();wall.transform.position=p.transform.position+Vector3.right*.5f+Vector3.up;wall.size=new Vector3(.1f,2,2);Physics.SyncTransforms();
        Assert(!heart.TentarColetar(),"Coleta atravessou parede.");UnityEngine.Object.DestroyImmediate(wall.gameObject);Assert(heart.TentarColetar(),"Pickup acessivel nao coletou.");
        until=Time.time+1.2f;while(Time.time<until)yield return null;Assert(UnityEngine.Object.FindObjectsOfType<HealingFeedback>().Length==0,"Efeito temporario vazou.");
        heart=Heart();heart.transform.position+=Vector3.right*8;heart.duracao=.05f;heart.Configurar(w);until=Time.time+.15f;while(Time.time<until)yield return null;Assert(heart==null,"Pickup nao expirou.");
        heart=Heart();p.Vida.ReceberDano(10000);Assert(!heart.TentarColetar()&&p.Vida.VidaAtual==0,"Pickup reviveu morto.");
        File.AppendAllText(Report,$"\nPASS classe{classe}: drops0/100%/unico,posicao protegida,coleta25/parcial10/unica/automatica,evento,HUD imediato/verde,texto25/10,cheio,pausa/recompensa,parede,efeito1s,expiracao e morte.\n");
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Finish(int code){SessionState.SetBool(Key,false);GamePause.Limpar();EditorApplication.Exit(code);}
}
