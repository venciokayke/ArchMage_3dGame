using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class EnemyDifficultySetup
{
    public static readonly int[] GuardianHealth={750,650,1800};
    static readonly int[] Damage={12,9,10,16,14,13};
    static readonly float[] Intervals={.95f,.75f,1.8f,.9f,.75f,1.8f};
    static readonly float[] AttackRates={1.8f,2,1.3f,1.95f,2.1f,1.4f};
    public static void PrepareBatch()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use o menu no Editor.");
        EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);Prepare();
    }
    [MenuItem("Tools/Underdog/Progression/7 - Balance Enemies and Minibosses")]
    public static void Prepare()
    {
        if(Application.unityVersion!="2022.3.62f3"||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty||PrefabStageUtility.GetCurrentPrefabStage()!=null)
            throw new InvalidOperationException("Saia de Play/Prefab Mode e salve a unica cena aberta. Requer2022.3.62f3.");
        if(Application.isBatchMode)
        {if(!Environment.GetCommandLineArgs().Contains("-underdog-confirm-difficulty"))throw new InvalidOperationException("Batch requer -underdog-confirm-difficulty.");}
        else if(!EditorUtility.DisplayDialog("Balancear inimigos e Mage?","Backup dos prefabs e Controllers atuais. Minibosses750/650/1800HP,melee responsivo,Mage com menos tiros e especial explosivo carregado. Quantidades,metas,mapas e jogadores preservados. Nao salva nem gera cenas.","Backup e balancear","Cancelar"))return;
        string previous=SceneManager.GetActiveScene().path;
        var backups=new Dictionary<string,string>();
        try
        {
            string[] normals=null;var guardians=new List<string>();
            foreach(string path in GameplayBalanceSetup.Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path);var w=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>(true)).Single();
                var final=w.GetComponent<FinalEncounter>();
                if(!w.Continuo||final==null||final.versaoGuardiao<1||final.elitePrefab==null)throw new InvalidOperationException("Execute a ferramenta6 antes: "+path);
                var current=new[]{w.basico,w.rapido,w.distante}.Select(AssetDatabase.GetAssetPath).ToArray();
                if(normals!=null&&!normals.SequenceEqual(current))throw new InvalidOperationException("Prefabs normais diferentes entre cenas; preservar para revisao: "+path);
                normals=current;guardians.Add(AssetDatabase.GetAssetPath(final.elitePrefab));
            }
            var paths=normals.Concat(guardians).ToArray();
            if(paths.Distinct().Count()!=6||paths.Any(p=>!p.StartsWith("Assets/Generated/",StringComparison.Ordinal)))throw new InvalidOperationException("Seis prefabs gerados distintos necessarios; assets personalizados preservados.");
            var controllers=paths.Select(p=>AssetDatabase.LoadAssetAtPath<EnemyAI>(p).GetComponentInChildren<Animator>().runtimeAnimatorController).ToArray();
            if(controllers.Any(c=>!(c is AnimatorController)))throw new InvalidOperationException("Controller personalizado nao suportado; preservado.");
            var controllerPaths=controllers.Select(AssetDatabase.GetAssetPath).ToArray();
            if(controllerPaths.Distinct().Count()!=6||controllerPaths.Any(p=>!p.StartsWith("Assets/Generated/",StringComparison.Ordinal)))throw new InvalidOperationException("Controllers compartilhados ou originais nao serao alterados.");
            string backup="UserSettings/UnderdogBackups/EnemyDifficulty_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
            foreach(string path in paths.Concat(controllerPaths))
            {
                if(AssetDatabase.LoadAllAssetsAtPath(path).Any(EditorUtility.IsDirty))throw new InvalidOperationException("Salve as edicoes do asset antes: "+path);
                foreach(string file in new[]{path,path+".meta"})
                {string copy=backup+"/"+file;Directory.CreateDirectory(Path.GetDirectoryName(copy));File.Copy(file,copy);backups.Add(file,copy);}
            }
            var versions=paths.Select(p=>AssetDatabase.LoadAssetAtPath<EnemyAI>(p).versaoDificuldade).ToArray();
            var report=new System.Text.StringBuilder("# Dificuldade CP35\n\nUnity2022.3.62f3. Prefabs/Controllers existentes; nenhuma cena salva.\n");
            for(int i=0;i<paths.Length;i++)
            {
                // Variants dos guardioes herdam o marcador dos normais; precisam de uma versao propria.
                int version=i==2?2:i==5?3:i<3?1:2;
                if(versions[i]<version)
                {
                    (Projectile shot,GameObject charge) assets=default;
                    if(i==5)assets=MageThreatAssets.Create(AssetDatabase.LoadAssetAtPath<EnemyAI>(paths[i]).projetil);
                    var root=PrefabUtility.LoadPrefabContents(paths[i]);
                    try
                    {
                        var ai=root.GetComponent<EnemyAI>();if(i>=3&&versions[i]<2)root.GetComponent<Vida>().vidaMaxima=GuardianHealth[i-3];
                        ai.dano=Damage[i];ai.intervaloAtaque=Intervals[i];ai.atrasoDoGolpe=Mathf.Min(ai.atrasoDoGolpe,.18f);ai.moverAoAtacar=true;ai.versaoDificuldade=version;
                        if(i==5)
                        {
                            ai.velocidadeProjetil=10;var skill=root.GetComponent<EnemySpecialAttack>();
                            skill.rajada.quantidade=8;skill.rajada.dano=10;skill.rajada.cooldown=8;skill.rajada.preparo=1;skill.rajada.recuperacao=.65f;
                            skill.explosivo.habilitado=true;skill.explosivo.projetil=assets.shot;skill.explosivo.carga=assets.charge;
                            skill.explosivo.dano=20;skill.explosivo.velocidade=8;skill.explosivo.raio=2;skill.explosivo.preparo=1.3f;skill.explosivo.recuperacao=1;skill.explosivo.cooldown=8;
                        }
                        var controller=(AnimatorController)controllers[i];bool found=false;
                        foreach(var layer in controller.layers)foreach(var child in layer.stateMachine.states)
                            if(child.state.name=="Attack"){child.state.speed=AttackRates[i];found=true;}
                        if(!found)throw new InvalidOperationException("Estado Attack ausente: "+controllerPaths[i]);
                        EditorUtility.SetDirty(controller);AssetDatabase.SaveAssetIfDirty(controller);
                        if(PrefabUtility.SaveAsPrefabAsset(root,paths[i])==null)throw new IOException("Nao salvou "+paths[i]);
                    }
                    finally{PrefabUtility.UnloadPrefabContents(root);}
                }
                var saved=AssetDatabase.LoadAssetAtPath<EnemyAI>(paths[i]);
                report.AppendLine($"- {paths[i]}: HP{saved.GetComponent<Vida>().vidaMaxima},dano{saved.dano},intervalo{saved.intervaloAtaque},movimento durante ataque={saved.moverAoAtacar},versao{saved.versaoDificuldade}.");
            }
            File.WriteAllText("Docs/LevelDesign/EnemyDifficultySetup.md",report.ToString());Debug.Log("PASS EnemyDifficulty: prefabs/Controllers balanceados,sem alterar cenas; backup="+backup);
        }
        catch
        {
            foreach(var pair in backups)File.Copy(pair.Value,pair.Key,true);
            foreach(string path in backups.Keys.Where(p=>!p.EndsWith(".meta",StringComparison.Ordinal)))AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);
            throw;
        }
        finally{if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
    }
}
