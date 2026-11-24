using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MapProgressionSetup
{
    public const string Tutorial="Assets/Scenes/UnderdogSurvival.unity";
    public const string Courtyard="Assets/Scenes/PatioRuinas.unity";
    const string Folder="Assets/Generated/MapProgression";
    static void Preflight()
    {
        if(Application.unityVersion!="2022.3.62f3" || EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.sceneCount!=1 || SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Saia do Play e salve a unica cena aberta. Requer Unity2022.3.62f3; nenhuma edicao aberta sera descartada.");
    }
    [MenuItem("Tools/Underdog/Progression/2 - Generate Open Map")]
    public static void Generate()
    {
        Preflight();CourtyardLayout.Export();
        if(File.Exists(Courtyard) && (Application.isBatchMode || !EditorUtility.DisplayDialog("Reconstruir PatioRuinas?","A cena existente sera arquivada em UserSettings/UnderdogBackups antes de reconstruir conforme a planta. DungeonGuarnicao manual nao sera reconstruida.","Backup e reconstruir","Cancelar")))return;
        var source=EditorSceneManager.OpenScene(Tutorial,OpenSceneMode.Single);
        DungeonGenerator.BuildPlanned(source,CourtyardLayout.Read(),Courtyard,CourtyardLayout.PlanPath,"Docs/LevelDesign/CourtyardBuildReport.md",WaveManager.PerfilMapa.Patio,true);
    }
    [MenuItem("Tools/Underdog/Progression/3 - Prepare Tutorial and Map Progression")]
    public static void Prepare()
    {
        Preflight();
        if(!File.Exists(Courtyard))throw new InvalidOperationException("Gere PatioRuinas com o comando2 primeiro.");
        if(Application.isBatchMode)
        {
            if(!Environment.GetCommandLineArgs().Contains("-underdog-confirm-progression"))throw new InvalidOperationException("Batch requer -underdog-confirm-progression.");
        }
        else if(!EditorUtility.DisplayDialog("Preparar tutorial e passagens?","Adicionar objetivos/chave/porta em UnderdogSurvival, ligar a porta existente de DungeonGuarnicao a PatioRuinas e incluir os mapas no Build Settings. Cenas salvas terao backup; nao reconstruira nenhum dos mapas existentes.","Criar backup e preparar","Cancelar"))return;
        Backup();EnsureFolder();
        var tutorial=EditorSceneManager.OpenScene(Tutorial,OpenSceneMode.Single);
        Configure(tutorial,DungeonGenerator.Destination,true);
        var dungeon=EditorSceneManager.OpenScene(DungeonGenerator.Destination,OpenSceneMode.Single);
        Configure(dungeon,Courtyard,false);
        var settings=EditorBuildSettings.scenes.ToList();
        foreach(var path in new[]{Tutorial,DungeonGenerator.Destination,Courtyard})
        {
            int index=settings.FindIndex(s=>s.path==path);
            if(index<0)settings.Add(new EditorBuildSettingsScene(path,true));else settings[index]=new EditorBuildSettingsScene(path,true);
        }
        EditorBuildSettings.scenes=settings.ToArray();AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(Tutorial,OpenSceneMode.Single);
        Debug.Log("PASS Progression prepared: Tutorial -> DungeonGuarnicao manual -> PatioRuinas. MainMenu/camera/prefabs/ondas preservados. Play direto inicia automaticamente.");
    }
    static void Configure(Scene scene,string next,bool tutorial)
    {
        var waves=Objects<WaveManager>(scene).Single(w=>w.gameObject.activeInHierarchy);
        var existing=Objects<LevelExit>(scene).Where(e=>e.gameObject.activeInHierarchy).ToArray();
        if(existing.Length>0)
        {
            if(existing.Length!=1 || !existing[0].Configurada || waves.saida!=existing[0] || existing[0].proximaCena!=next)
                throw new InvalidOperationException("Saida existente divergente; preservada para revisao manual: "+scene.path);
            Debug.Log("Progressao ja configurada: "+scene.path);return;
        }
        var root=new GameObject("MapProgression");SceneManager.MoveGameObjectToScene(root,scene);Undo.RegisterCreatedObjectUndo(root,"Configure map exit");
        var exit=root.AddComponent<LevelExit>();exit.partida=waves;exit.fluxo=Objects<GameFlow>(scene).Single(f=>!f.menu&&f.gameObject.activeInHierarchy);exit.proximaCena=next;exit.tutorial=tutorial;
        if(tutorial)
        {
            var environment=Objects<ArenaNavigation>(scene).Single(n=>n.enabled&&n.gameObject.activeInHierarchy);
            var interactables=environment.transform.Find("Interactables");
            if(interactables==null) {interactables=new GameObject("Interactables").transform;interactables.SetParent(environment.transform,false);}
            root.transform.SetParent(interactables,false);
            exit.porta=Place("wall_doorway",root.transform,new Vector3(0,0,19.4f));
            foreach(var filter in exit.porta.GetComponentsInChildren<MeshFilter>()) {var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh;}
            var glow=new GameObject("Exit golden light").AddComponent<Light>();glow.transform.SetParent(root.transform,false);glow.transform.position=new Vector3(0,2.5f,18);
            glow.range=7;glow.intensity=2.5f;glow.color=new Color(1,.73f,.3f);glow.shadows=LightShadows.None;
            string folder=AssetDatabase.GenerateUniqueAssetPath(Folder+"/TutorialNavigation");AssetDatabase.CreateFolder(Folder,Path.GetFileName(folder));
            environment.dados=DungeonGenerator.BakeNavigation(environment.transform,folder);
            EditorUtility.SetDirty(environment);
        }
        else
        {
            exit.porta=Objects<Transform>(scene).Where(t=>t.gameObject.activeInHierarchy&&t.name=="wall_doorway"&&t.GetComponentsInChildren<MeshRenderer>().Length>0)
                .OrderByDescending(t=>t.position.z).FirstOrDefault();
            if(exit.porta==null)throw new InvalidOperationException("Porta final real nao encontrada. Cena nao salva; backup disponivel.");
        }
        exit.chave=Place("key",root.transform,waves.jogador.transform.position+Vector3.up);
        var light=exit.chave.gameObject.AddComponent<Light>();light.color=new Color(1,.75f,.2f);light.intensity=1.6f;light.range=3;light.shadows=LightShadows.None;
        exit.chave.gameObject.SetActive(false);Undo.RecordObject(waves,"Connect map exit");waves.saida=exit;
        DungeonGenerator.ValidateInterface(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Falha ao salvar: "+scene.path);
    }
    static Transform Place(string name,Transform parent,Vector3 position)
    {
        var catalog=JsonUtility.FromJson<DungeonAssetCatalog.Catalog>(File.ReadAllText("Docs/LevelDesign/KayKitCatalog.json"));
        var entry=catalog.entries.Single(e=>e.name==name);string path=AssetDatabase.GUIDToAssetPath(entry.guid);
        if(path!=entry.path)throw new InvalidOperationException("Asset mudou; reexporte catalogo: "+name);
        var pivot=new GameObject(name).transform;pivot.SetParent(parent,false);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path),pivot);
        var bounds=DungeonAssetCatalog.BoundsOf(model);model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);pivot.position=position;
        foreach(var renderer in model.GetComponentsInChildren<Renderer>())
        {renderer.sharedMaterials=Enumerable.Repeat(Material(),renderer.sharedMaterials.Length).ToArray();PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);}
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);return pivot;
    }
    static Material Material()
    {
        string path=Folder+"/DungeonProps.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
        material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetFloat("_Smoothness",.12f);
        string texture=AssetDatabase.FindAssets("dungeon_texture t:Texture2D").Select(AssetDatabase.GUIDToAssetPath)
            .Where(p=>p.Contains("KayKit_Dungeon_Pack")&&p.EndsWith("/dungeon_texture.png")).OrderBy(p=>p.Contains("fbx(unity)/")?0:1).ThenBy(p=>p,StringComparer.Ordinal).First();
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texture));AssetDatabase.CreateAsset(material,path);return material;
    }
    static void EnsureFolder(){if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Generated","MapProgression");}
    static T[] Objects<T>(Scene scene) where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static void Backup()
    {
        string folder="UserSettings/UnderdogBackups/Progression_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(folder);
        foreach(var path in new[]{Tutorial,DungeonGenerator.Destination,"ProjectSettings/EditorBuildSettings.asset"})
        {File.Copy(path,folder+"/"+Path.GetFileName(path));if(File.Exists(path+".meta"))File.Copy(path+".meta",folder+"/"+Path.GetFileName(path)+".meta");}
    }
}
