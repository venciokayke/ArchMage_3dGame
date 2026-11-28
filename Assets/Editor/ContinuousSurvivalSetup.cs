using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class ContinuousSurvivalSetup
{
    public const string Folder="Assets/Generated/ContinuousSurvival";
    public static SurvivalEncounter ObterConfiguracao(WaveManager.PerfilMapa perfil)
    {
        if(perfil==WaveManager.PerfilMapa.Personalizado)throw new InvalidOperationException("Escolha o perfil real do mapa.");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Generated","ContinuousSurvival");
        string path=Folder+"/"+perfil+".asset";var existing=AssetDatabase.LoadAssetAtPath<SurvivalEncounter>(path);
        if(existing!=null)return existing;
        var config=ScriptableObject.CreateInstance<SurvivalEncounter>();
        if(perfil==WaveManager.PerfilMapa.Tutorial)
        {
            config.nomeFase="Tutorial";config.metaEliminacoes=15;config.quantidadeInicial=2;config.atrasoInicial=2.5f;
            config.maxInicio=2;config.maxMeio=3;config.maxFinal=4;config.intervaloInicial=2.4f;config.intervaloMinimo=1.2f;
            config.misturaInicio=new Vector3(1,0,0);config.misturaMeio=new Vector3(6,1,0);config.misturaFinal=new Vector3(5,2,0);
            config.especialWarrior=config.especialRogue=config.especialMage=-1;config.marcosBuff=new[]{10};
        }
        else if(perfil==WaveManager.PerfilMapa.Patio)
        {
            config.nomeFase="Pátio das Ruínas";config.metaEliminacoes=50;config.quantidadeInicial=4;
            config.maxInicio=6;config.maxMeio=12;config.maxFinal=20;config.intervaloInicial=1.4f;config.intervaloMinimo=.4f;
            config.misturaInicio=new Vector3(5,3,2);config.misturaMeio=new Vector3(4,3,3);config.misturaFinal=new Vector3(3,4,4);
            config.especialWarrior=10;config.especialRogue=18;config.especialMage=28;config.marcosBuff=new[]{15,30,45};
        }
        else
        {
            config.nomeFase="Masmorra da Guarnição";config.metaEliminacoes=30;config.marcosBuff=new[]{10,20};
            config.misturaInicio=new Vector3(7,2,0);config.misturaMeio=new Vector3(5,3,0);config.misturaFinal=new Vector3(4,3,0);config.especialMage=-1;
        }
        if(!config.Validar(out var error))throw new InvalidOperationException(error);
        AssetDatabase.CreateAsset(config,path);return config;
    }
    [MenuItem("Tools/Underdog/Gameplay/Prepare Continuous Survival")]
    public static void Prepare()
    {
        if(Application.unityVersion!="2022.3.62f3"||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Salve a unica cena aberta e saia de Play. Requer Unity2022.3.62f3.");
        if(Application.isBatchMode)
        {if(!Environment.GetCommandLineArgs().Contains("-underdog-confirm-continuous"))throw new InvalidOperationException("Batch requer -underdog-confirm-continuous.");}
        else if(!EditorUtility.DisplayDialog("Preparar combate contínuo?","Conectar configurações independentes às três cenas existentes: metas15/30/50, magos somente no Pátio e recompensas por eliminações. Backup antes de salvar. Não reconstruirá mapas nem mudará câmera/prefabs. O Pátio aguardará o encontro final após atingir a meta, sem vitória automática.","Backup e preparar","Cancelar"))return;
        string previous=SceneManager.GetActiveScene().path;
        string folder="UserSettings/UnderdogBackups/Continuous_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(folder);
        foreach(string path in GameplayBalanceSetup.Scenes) {File.Copy(path,folder+"/"+Path.GetFileName(path));File.Copy(path+".meta",folder+"/"+Path.GetFileName(path)+".meta");}
        try
        {
            // Validate all existing exits before saving the first scene.
            for(int i=0;i<GameplayBalanceSetup.Scenes.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(GameplayBalanceSetup.Scenes[i]);var waves=Manager(scene);
                if(i<2&&(waves.saida==null||!waves.saida.Configurada))throw new InvalidOperationException("Configure as passagens existentes primeiro (Progression/3): "+scene.path);
                var config=waves.encontro!=null?waves.encontro:ObterConfiguracao((WaveManager.PerfilMapa)(i+1));
                if(!config.Validar(out var error))throw new InvalidOperationException(scene.path+": "+error);
            }
            for(int i=0;i<GameplayBalanceSetup.Scenes.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(GameplayBalanceSetup.Scenes[i]);var waves=Manager(scene);
                if(waves.encontro!=null)continue;
                Undo.RecordObject(waves,"Configure continuous encounter");waves.encontro=ObterConfiguracao((WaveManager.PerfilMapa)(i+1));
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Falha ao salvar "+scene.path);
            }
            Debug.Log("PASS Continuous survival: UnderdogSurvival15,DungeonGuarnicao30,PatioRuinas50;configurações existentes preservadas.");
        }
        finally {if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
    }
    static WaveManager Manager(Scene scene)=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>(true)).Single(w=>w.gameObject.activeInHierarchy);
    [MenuItem("Tools/Underdog/Gameplay/Finish Objective Test (Play Mode)")]
    public static void FinishTest()
    {
        if(!Application.isPlaying)throw new InvalidOperationException("Entre em Play; use somente após atingir a meta para testar a futura integração final.");
        var waves=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
        var final=waves!=null?waves.GetComponent<FinalEncounter>():null;
        if(final!=null)
        {
            if(!final.EncerrarTesteFinal())throw new InvalidOperationException("Preparacao final de teste ainda pendente.");
            return;
        }
        if(waves==null||!waves.FinalizarPartida())throw new InvalidOperationException("Objetivo ainda pendente, jogador morto ou encontro especial ativo.");
        Debug.Log("Finalização EXPLÍCITA de teste; não representa boss/encontro final implementado.");
    }
}
