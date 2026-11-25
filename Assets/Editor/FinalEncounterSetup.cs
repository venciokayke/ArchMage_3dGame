using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class FinalEncounterSetup
{
    public const string Folder="Assets/Generated/FinalEncounters";
    public static void PrepareBatch()
    {
        if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-underdog-confirm-final-encounters"))throw new InvalidOperationException("Batch requer confirmacao explicita.");
        EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);Prepare();
    }
    [MenuItem("Tools/Underdog/Progression/5 - Prepare Final Encounters")]
    public static void Prepare()
    {
        if(Application.unityVersion!="2022.3.62f3"||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty||PrefabStageUtility.GetCurrentPrefabStage()!=null)
            throw new InvalidOperationException("Saia de Play/Prefab Mode e salve a unica cena aberta. Requer2022.3.62f3.");
        if(Application.isBatchMode)
        {if(!Environment.GetCommandLineArgs().Contains("-underdog-confirm-final-encounters"))throw new InvalidOperationException("Batch requer -underdog-confirm-final-encounters.");}
        else if(!EditorUtility.DisplayDialog("Preparar elites e conclusao das fases?","Backup das tres cenas atuais antes de adicionar encontros: elites nas primeiras duas fases, preparacao de boss/teste na terceira. Metas15/30/50 e mapas preservados; coracoes passam para10%,mantendo25HP. Chave existente garantida apos elite, independente do coracao. Nao gera mapas nem boss.","Backup e preparar","Cancelar"))return;
        string previous=SceneManager.GetActiveScene().path;
        string backup="UserSettings/UnderdogBackups/FinalEncounters_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);
        foreach(string path in GameplayBalanceSetup.Scenes){File.Copy(path,backup+"/"+Path.GetFileName(path));File.Copy(path+".meta",backup+"/"+Path.GetFileName(path)+".meta");}
        try
        {
            for(int i=0;i<GameplayBalanceSetup.Scenes.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(GameplayBalanceSetup.Scenes[i]);var w=Objects<WaveManager>(scene).Single();
                if(!w.Continuo||!w.encontro.Validar(out _)||w.coracaoPrefab==null)throw new InvalidOperationException("Prepare CP27/29 antes: "+scene.path);
                if(i<2&&(w.saida==null||!w.saida.Configurada))throw new InvalidOperationException("Passagem existente incompleta: "+scene.path);
                if(i==2&&w.saida!=null)throw new InvalidOperationException("Patio com saida personalizada; preservada para revisao.");
                if(Objects<ArenaNavigation>(scene).Single(n=>n.enabled).dados==null)throw new InvalidOperationException("NavMesh ausente: "+scene.path);
            }
            var sourceScene=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);var source=Objects<WaveManager>(sourceScene).Single().basico;
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Generated","FinalEncounters");
            var material=Gold();Warning(material);Elite(source,"EliteTutorial",true,material);Elite(source,"EliteGuarnicao",false,material);
            var report=new System.Text.StringBuilder("# Encontros de conclusao — configuracao\n\nUnity2022.3.62f3, cenas atuais, sem geracao/rebake.\n");
            for(int i=0;i<GameplayBalanceSetup.Scenes.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(GameplayBalanceSetup.Scenes[i]);var w=Objects<WaveManager>(scene).Single();var existing=w.GetComponent<FinalEncounter>();
                if(existing!=null)
                {
                    if(existing.partida!=w||existing.prepararBatalhaFinal!=(i==2)||(!existing.prepararBatalhaFinal&&existing.elitePrefab==null))throw new InvalidOperationException("Encontro personalizado incompleto; preservado: "+scene.path);
                    report.AppendLine("- Configuracao existente preservada: "+scene.path);continue;
                }
                Undo.RecordObject(w,"Configure final encounter");var final=Undo.AddComponent<FinalEncounter>(w.gameObject);final.partida=w;final.prepararBatalhaFinal=i==2;final.avisoPrefab=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/EliteArrival.prefab");
                final.elitePrefab=i==2?null:AssetDatabase.LoadAssetAtPath<EnemyAI>(Folder+(i==0?"/EliteTutorial.prefab":"/EliteGuarnicao.prefab"));final.nomeElite=i==0?"Sentinela da Entrada":"Guardiao da Guarnicao";
                if(i<2)
                {
                    var navigation=Objects<ArenaNavigation>(scene).Single(n=>n.enabled);var instance=NavMesh.AddNavMeshData(navigation.dados);
                    try
                    {
                        var director=Objects<DungeonSpawnDirector>(scene).FirstOrDefault();var points=director!=null?director.pontos:w.spawnPoints;
                        if(!NavMesh.SamplePosition(w.jogador.transform.position,out var player,2,NavMesh.AllAreas))throw new InvalidOperationException("Jogador fora do NavMesh: "+scene.path);
                        var path=new NavMeshPath();
                        final.pontosPreferidos=points.Where(p=>p!=null&&NavMesh.SamplePosition(p.position,out var hit,.8f,NavMesh.AllAreas)&&NavMesh.FindClosestEdge(hit.position,out var edge,NavMesh.AllAreas)&&edge.distance>=1.8f&&NavMesh.CalculatePath(player.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete).ToArray();
                        if(final.pontosPreferidos.Length==0)throw new InvalidOperationException("Nenhum ponto de area aberta conectado; nao salvar: "+scene.path);
                    }
                    finally{instance.Remove();}
                    Undo.RecordObject(w.saida,"Require elite key");w.saida.liberarAoConcluirObjetivo=false;
                }
                w.chanceCoracao=.1f;EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Nao salvou "+scene.path);
                report.AppendLine($"- {scene.path}: meta{w.Meta},coracao{w.chanceCoracao},"+(i==2?"preparacao final sem elite/chave/vitoria automatica.":$"{final.nomeElite},{final.pontosPreferidos.Length} pontos amplos,HP{final.elitePrefab.GetComponent<Vida>().vidaMaxima},dano{final.elitePrefab.dano},prefab{AssetDatabase.GetAssetPath(final.elitePrefab)}. Porta existente mantida; Animators={w.saida.porta.GetComponentsInChildren<Animator>(true).Length}."));
            }
            AssetDatabase.SaveAssets();Directory.CreateDirectory("Docs/LevelDesign");File.WriteAllText("Docs/LevelDesign/FinalEncounterSetup.md",report.ToString());
            Debug.Log("PASS Final encounters: mapas preservados,elites/chaves/preparacao final conectados; backup="+backup);
        }
        catch
        {
            foreach(string path in GameplayBalanceSetup.Scenes){File.Copy(backup+"/"+Path.GetFileName(path),path,true);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);}
            throw;
        }
        finally{if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
    }
    static T[] Objects<T>(Scene scene)where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static Material Gold()
    {
        string path=Folder+"/EliteGold.mat";var result=AssetDatabase.LoadAssetAtPath<Material>(path);if(result!=null)return result;
        var source=AssetDatabase.LoadAssetAtPath<Material>(HealingSetup.Folder+"/HealGreen.mat");if(source==null)throw new InvalidOperationException("Material CP29 ausente.");
        result=new Material(source);result.SetColor("_BaseColor",new Color(1,.65f,.13f));result.SetColor("_EmissionColor",new Color(1,.6f,.1f)*1.5f);AssetDatabase.CreateAsset(result,path);return result;
    }
    static GameObject Warning(Material material)
    {
        string path=Folder+"/EliteArrival.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        var root=new GameObject("EliteArrival");
        try{Ring(root.transform,material,1,0.12f);return PrefabUtility.SaveAsPrefabAsset(root,path);}
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static EnemyAI Elite(EnemyAI source,string name,bool tutorial,Material material)
    {
        string path=Folder+"/"+name+".prefab";var existing=AssetDatabase.LoadAssetAtPath<EnemyAI>(path);if(existing!=null)return existing;
        var scene=EditorSceneManager.NewPreviewScene();
        try
        {
            var root=(GameObject)PrefabUtility.InstantiatePrefab(source.gameObject,scene);root.name=name;root.transform.localScale*=tutorial?1.1f:1.18f;
            var ai=root.GetComponent<EnemyAI>();var life=root.GetComponent<Vida>();life.vidaMaxima=Mathf.Round(life.vidaMaxima*(tutorial?2:2.5f));
            ai.dano=Mathf.RoundToInt(ai.dano*(tutorial?1.15f:1.3f));ai.velocidade=tutorial?2.2f:2.8f;ai.intervaloAtaque=tutorial?1.7f:1.4f;
            ai.raioDeteccao=Mathf.Max(ai.raioDeteccao,30);ai.raioPerderAlvo=Mathf.Max(ai.raioPerderAlvo,40);
            var agent=root.GetComponent<NavMeshAgent>();float size=tutorial?1.1f:1.18f;agent.radius*=size;agent.height*=size;
            var special=root.GetComponent<EnemySpecialAttack>();if(special==null)throw new InvalidOperationException("Fonte sem especial existente.");
            special.habilitado=true;special.pesado.ondaMinima=1;special.pesado.cooldown=tutorial?8:5.5f;special.pesado.preparo=tutorial?1.2f:1;
            special.pesado.dano=tutorial?20:special.pesado.dano*1.3f;special.pesado.alcance=tutorial?2.8f:3.1f;
            Ring(root.transform,material,.55f,2.1f);
            return PrefabUtility.SaveAsPrefabAsset(root,path).GetComponent<EnemyAI>();
        }
        finally{EditorSceneManager.ClosePreviewScene(scene);}
    }
    static void Ring(Transform parent,Material material,float radius,float height)
    {
        var go=new GameObject("Elite gold marker");go.transform.SetParent(parent,false);go.transform.localPosition=Vector3.up*height;go.layer=2;
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=true;main.duration=2;main.startLifetime=.8f;main.startSpeed=.03f;main.startSize=.1f;main.maxParticles=24;main.startColor=new Color(1,.8f,.25f);
        var emission=ps.emission;emission.rateOverTime=16;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=radius;shape.radiusThickness=0;shape.rotation=Vector3.right*90;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
}
