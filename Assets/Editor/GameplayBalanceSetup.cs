using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameplayBalanceSetup
{
    public static readonly string[] Scenes={MapProgressionSetup.Tutorial,DungeonGenerator.Destination,MapProgressionSetup.Courtyard};
    [MenuItem("Tools/Underdog/Gameplay/Prepare Waves and Combat Upgrades")]
    public static void Prepare()
    {
        if(Application.unityVersion!="2022.3.62f3"||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Salve a unica cena aberta e saia de Play. Requer Unity2022.3.62f3.");
        if(Application.isBatchMode)
        {if(!Environment.GetCommandLineArgs().Contains("-underdog-confirm-gameplay"))throw new InvalidOperationException("Batch requer -underdog-confirm-gameplay.");}
        else if(!EditorUtility.DisplayDialog("Atualizar ondas e combate?","Aplicar tutorial de uma onda, dificuldade crescente, coracoes de cura e projeteis derivados para o Mago. Cenas salvas terao backup; mapa/camera/prefabs originais preservados. Valores personalizados apos esta migracao nao serao redefinidos.","Backup e aplicar","Cancelar"))return;
        string previous=SceneManager.GetActiveScene().path;
        string backup="UserSettings/UnderdogBackups/Gameplay_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);
        foreach(var path in Scenes) {File.Copy(path,backup+"/"+Path.GetFileName(path));File.Copy(path+".meta",backup+"/"+Path.GetFileName(path)+".meta");}
        try
        {
            for(int i=0;i<Scenes.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(Scenes[i]);
                var waves=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>(true)).Single(w=>w.gameObject.activeInHierarchy);
                if(i<2&&(waves.saida==null||!waves.saida.Configurada))throw new InvalidOperationException("Prepare primeiro as passagens em Progression/3: "+scene.path);
                var combat=waves.jogador.GetComponent<PlayerCombat>();
                var assets=GameplayAssets.Create(combat);
                var buffs=waves.melhorias??waves.GetComponent<PlayerBuffs>();
                bool adicionarBuff=buffs==null||buffs.catalogo==null||!buffs.catalogo.Any(d=>d!=null&&d.tipo==TipoBuff.ProjetilExplosivo);
                bool changed=adicionarBuff||waves.versaoOndas<1||waves.coracaoPrefab!=assets.heart||combat.projectilePrefab!=assets.primary||combat.projetilExplosivoPrefab!=assets.explosive;
                if(!changed)continue;
                Undo.RecordObject(waves,"Configure encounter profile");Undo.RecordObject(combat,"Configure arcane projectiles");
                if(waves.versaoOndas<1) {waves.perfilMapa=(WaveManager.PerfilMapa)(i+1);waves.AplicarPerfil();}
                waves.coracaoPrefab=assets.heart;combat.projectilePrefab=assets.primary;combat.projetilExplosivoPrefab=assets.explosive;
                if(buffs==null)buffs=Undo.AddComponent<PlayerBuffs>(waves.gameObject);
                Undo.RecordObject(buffs,"Add arcane buff definition");waves.melhorias=buffs;
                if(adicionarBuff)buffs.catalogo=(buffs.catalogo??Array.Empty<DefinicaoBuff>()).Concat(new[]{PlayerBuffs.Padroes().Single(d=>d.tipo==TipoBuff.ProjetilExplosivo)}).ToArray();
                EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Falha ao salvar "+scene.path);
            }
            AssetDatabase.SaveAssets();Debug.Log("PASS Gameplay balance: tutorial1/4,guarnicao5/43,Patio5/78,coracoes e magias derivados. Layout/camera/prefabs originais preservados.");
        }
        finally {if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
    }
}
