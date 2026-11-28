using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PrefabOrganizationSetup
{
    public static string LastBackup {get;private set;}
    static string Hash(string path){using(var hash=SHA256.Create())return BitConverter.ToString(hash.ComputeHash(File.ReadAllBytes(path)));}
    static void InScene(string path,Action<Scene> action)
    {
        var scene=SceneManager.GetSceneByPath(path);bool opened=!scene.IsValid()||!scene.isLoaded;var active=SceneManager.GetActiveScene();
        if(opened)scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Additive);
        try{action(scene);}finally{if(opened)EditorSceneManager.CloseScene(scene,true);if(active.IsValid()&&active.isLoaded)SceneManager.SetActiveScene(active);}
    }
    static T Single<T>(Scene scene)where T:Component=>scene.GetRootGameObjects().SelectMany(r=>r.GetComponentsInChildren<T>(true)).Single();
    public static bool Supports(PlayerCombat combat)
    {
        var controller=combat.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;
        if(controller==null||combat.camadaAtaque<0||combat.camadaAtaque>=controller.layers.Length)return false;
        var layer=controller.layers[combat.camadaAtaque];var states=layer.stateMachine.states.Select(s=>layer.name+"."+s.state.name).ToArray();
        return new[]{combat.estadoPrimario,combat.explosao.estado,combat.rajada.estado}.All(states.Contains);
    }
    static void UpgradeMage(PlayerHp source)
    {
        string path=AssetDatabase.GUIDToAssetPath("b2a70e595cd6bff4aa3722e424d29aae");
        var root=PrefabUtility.LoadPrefabContents(path);
        try
        {
            var combat=root.GetComponent<PlayerCombat>();var working=source.GetComponent<PlayerCombat>();bool changed=false;
            if(root.GetComponent<Vida>()==null){EditorUtility.CopySerialized(source.Vida,root.AddComponent<Vida>());changed=true;}
            if(root.GetComponent<PlayerHp>()==null){EditorUtility.CopySerialized(source,root.AddComponent<PlayerHp>());changed=true;}
            if(!Supports(combat))
            {
                root.GetComponent<Animator>().runtimeAnimatorController=source.GetComponent<Animator>().runtimeAnimatorController;
                combat.camadaAtaque=working.camadaAtaque;combat.estadoPrimario=working.estadoPrimario;
                combat.explosao.estado=working.explosao.estado;combat.rajada.estado=working.rajada.estado;
                combat.projectilePrefab=working.projectilePrefab;combat.projetilExplosivoPrefab=working.projetilExplosivoPrefab;
                combat.preparoPrimario=working.preparoPrimario;
                combat.explosao.preparo=working.explosao.preparo;combat.explosao.efeito=working.explosao.efeito;
                combat.rajada.projetil=working.rajada.projetil;combat.rajada.preparo=working.rajada.preparo;combat.rajada.efeito=working.rajada.efeito;
                changed=true;
            }
            var feedback=source.GetComponent<CombatFeedback>();
            if(root.GetComponent<CombatFeedback>()==null&&feedback!=null){EditorUtility.CopySerialized(feedback,root.AddComponent<CombatFeedback>());changed=true;}
            var movement=root.GetComponent<PlayerMovement>();var sourceMovement=source.GetComponent<PlayerMovement>();
            if(movement.efeitoDash==null&&sourceMovement.efeitoDash!=null){movement.efeitoDash=sourceMovement.efeitoDash;changed=true;}
            if(!Supports(combat)||combat.cajado==null||combat.spellSpawnPoint==null||!combat.spellSpawnPoint.IsChildOf(root.transform)||combat.projectilePrefab==null||combat.rajada.projetil==null)
                throw new InvalidOperationException("Prefab Mage incompleto;operacao cancelada.");
            if(changed)PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
    }
    [MenuItem("Tools/Underdog/Prefabs/Organize and Connect Player Prefabs")]
    public static void Prepare()
    {
        if(Application.unityVersion!="2022.3.62f3"||EditorApplication.isPlayingOrWillChangePlaymode||PrefabStageUtility.GetCurrentPrefabStage()!=null)
            throw new InvalidOperationException("Requer2022.3.62f3,fora de Play e Prefab Mode. Salve suas edicoes antes de executar.");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Salve a cena aberta: "+SceneManager.GetSceneAt(i).path);
        string[] scenePaths=GameplayBalanceSetup.Scenes.Concat(new[]{"Assets/Scenes/MainMenu.unity"}).ToArray();
        var protectedFiles=scenePaths.Concat(new[]{"ProjectSettings/EditorBuildSettings.asset"}).ToDictionary(p=>p,Hash);
        var definitions=new HashSet<GameDefinition>();
        foreach(string path in scenePaths)InScene(path,s=>definitions.Add(Single<GameFlow>(s).definicao));
        var prefabs=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".prefab")).ToArray();
        var moves=prefabs.Where(p=>PrefabAssets.PathFor(p)!=p).ToDictionary(p=>p,PrefabAssets.PathFor);
        if(moves.Values.Distinct().Count()!=moves.Count||moves.Any(m=>File.Exists(m.Value)))throw new InvalidOperationException("Colisao de destinos;nenhum prefab foi movido.");
        var originals=prefabs.ToDictionary(p=>AssetDatabase.AssetPathToGUID(p),p=>Hash(p));
        string magePath=AssetDatabase.GUIDToAssetPath("b2a70e595cd6bff4aa3722e424d29aae");
        string warriorPath=AssetDatabase.GUIDToAssetPath("f657865b4ed8db74486fe7b68d494821");
        if(string.IsNullOrEmpty(magePath)||AssetDatabase.LoadAssetAtPath<PlayerHp>(warriorPath)==null)throw new InvalidOperationException("Prefabs personalizados Mage/Warrior ausentes.");
        var changing=prefabs.Concat(definitions.Select(AssetDatabase.GetAssetPath)).Distinct().ToArray();
        if(changing.Any(p=>EditorUtility.IsDirty(AssetDatabase.LoadMainAssetAtPath(p))))throw new InvalidOperationException("Ha assets com edicoes nao salvas;salve antes de organizar.");
        LastBackup="UserSettings/UnderdogBackups/Prefabs_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        foreach(string path in changing)
        {
            string backup=LastBackup+"/"+path;Directory.CreateDirectory(Path.GetDirectoryName(backup));File.Copy(path,backup);File.Copy(path+".meta",backup+".meta");
        }
        var done=new List<KeyValuePair<string,string>>();
        try
        {
            InScene(MapProgressionSetup.Tutorial,s=>UpgradeMage(Single<WaveManager>(s).jogador));
            foreach(var destination in moves.Values)PrefabAssets.Folder(Path.GetDirectoryName(destination));
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach(var move in moves.OrderBy(m=>m.Key,StringComparer.Ordinal))
                {
                    string error=AssetDatabase.MoveAsset(move.Key,move.Value);
                    if(!string.IsNullOrEmpty(error))throw new IOException(error);done.Add(move);
                }
            }
            finally{AssetDatabase.StopAssetEditing();}
            var mage=AssetDatabase.LoadAssetAtPath<PlayerHp>(PrefabAssets.Mage);var warrior=AssetDatabase.LoadAssetAtPath<PlayerHp>(PrefabAssets.Warrior);
            if(mage==null||warrior==null||warrior.GetComponent<PlayerMelee>()==null)throw new InvalidOperationException("Classes canonicas invalidas.");
            foreach(var definition in definitions)
                if(definition.mago!=mage||definition.guerreiro!=warrior)
                {Undo.RecordObject(definition,"Connect canonical player prefabs");definition.mago=mage;definition.guerreiro=warrior;EditorUtility.SetDirty(definition);AssetDatabase.SaveAssetIfDirty(definition);}
            foreach(var original in originals)
            {
                string path=AssetDatabase.GUIDToAssetPath(original.Key);
                if(string.IsNullOrEmpty(path)||(original.Key!="b2a70e595cd6bff4aa3722e424d29aae"&&Hash(path)!=original.Value))throw new InvalidOperationException("GUID/conteudo de prefab mudou: "+path);
            }
            if(protectedFiles.Any(p=>Hash(p.Key)!=p.Value))throw new InvalidOperationException("Cena/BuildSettings mudou durante organizacao.");
            Directory.CreateDirectory("Docs/Prefabs");
            File.WriteAllText("Docs/Prefabs/Catalog.md","# Prefabs do jogo\n\nJogadores canonicos: `"+PrefabAssets.Mage+"`, `"+PrefabAssets.Warrior+"`.\nPacotes externos preservados. Materiais,meshes,Animator Controllers e cenas mantidos nos locais existentes. GUIDs/metas preservados;copias historicas separadas em Archive.\n\n|GUID|Caminho atual|\n|---|---|\n"+string.Join("\n",originals.Keys.Select(g=>"|"+g+"|"+AssetDatabase.GUIDToAssetPath(g)+"|")));
            Debug.Log("PASS Prefab organization: "+moves.Count+" movidos,classes conectadas,ajustes numericos do Mage preservados,cenas/camera/Warrior/externos intactos. Backup: "+LastBackup);
        }
        catch
        {
            foreach(var move in done.AsEnumerable().Reverse())AssetDatabase.MoveAsset(move.Value,move.Key);
            foreach(string path in definitions.Select(AssetDatabase.GetAssetPath).Concat(new[]{magePath}))
            {File.Copy(LastBackup+"/"+path,path,true);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate);}
            throw;
        }
    }
}
