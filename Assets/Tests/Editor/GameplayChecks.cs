using System;
using System.IO;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class GameplayChecks
{
    const string Key="Underdog.GameplayBuffChecks";
    static double deadline;
    static GameplayChecks(){EditorApplication.update+=Tick;}
    public static void PrepareAndCheck()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia batch para esta verificacao.");
        var snapshots=GameplayBalanceSetup.Scenes.Select(path=>
        {
            var scene=EditorSceneManager.OpenScene(path);
            var objects=scene.GetRootGameObjects();
            var poses=objects.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix);
            var camera=objects.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>(true)).Single();
            return (path,poses,angle:camera.transform.rotation,lens:JsonUtility.ToJson(camera.m_Lens));
        }).ToArray();
        var menu=File.ReadAllBytes("Assets/Scenes/MainMenu.unity");
        GameplayBalanceSetup.Prepare();MapProgressionChecks.Run();
        foreach(var saved in snapshots)
        {
            var scene=EditorSceneManager.OpenScene(saved.path);var objects=scene.GetRootGameObjects();
            var poses=objects.SelectMany(g=>g.GetComponentsInChildren<MeshRenderer>(true)).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix);
            Assert(saved.poses.All(p=>poses.TryGetValue(p.Key,out var matrix)&&matrix==p.Value),"Modelos movidos: "+saved.path);
            var camera=objects.SelectMany(g=>g.GetComponentsInChildren<CinemachineVirtualCamera>(true)).Single();
            Assert(camera.transform.rotation==saved.angle&&JsonUtility.ToJson(camera.m_Lens)==saved.lens,"Camera alterada.");
        }
        var files=GameplayBalanceSetup.Scenes.ToDictionary(p=>p,File.ReadAllBytes);GameplayBalanceSetup.Prepare();
        Assert(files.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Segunda execucao alterou cenas/valores personalizados.");
        Assert(menu.SequenceEqual(File.ReadAllBytes("Assets/Scenes/MainMenu.unity")),"Menu alterado.");
        PlayerCombatSelfCheck.Run();BuffInputChecks.Run();
        Debug.Log("PASS GameplayChecks: perfis1/5/5,dificuldade crescente,poses/cameras/menu preservados e ferramenta idempotente.");
    }
    public static void RunBuffs()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite batch encerra o Editor.");
        SessionState.SetInt(Key,1);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
    }
    public static void CaptureAssets()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Captura somente na copia batch.");
        PrepareAndCheck();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        RenderSettings.skybox=null;RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;RenderSettings.ambientLight=Color.gray;
        var light=new GameObject("Gallery light").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.transform.rotation=Quaternion.Euler(35,-25,0);
        var camera=new GameObject("Gallery camera").AddComponent<Camera>();camera.transform.position=new Vector3(0,0,-6);camera.orthographic=true;camera.orthographicSize=1.6f;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.025f,.035f,.05f);
        var items=new[]{("HealthHeart",new Vector3(0,.65f,0)),("ArcanePrimary",new Vector3(-1,-.55f,0)),("ArcaneExplosive",new Vector3(1,-.55f,0))};
        foreach(var pair in items)
        {
            var item=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(GameplayAssets.Folder+"/"+pair.Item1+".prefab"));item.transform.position=pair.Item2;
            foreach(var ps in item.GetComponentsInChildren<ParticleSystem>())ps.Simulate(.2f,true,true,true);
        }
        var target=new RenderTexture(1050,700,24);var texture=new Texture2D(1050,700,TextureFormat.RGB24,false);var previous=RenderTexture.active;
        try
        {
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1050,700),0,0);texture.Apply();
            File.WriteAllBytes("Docs/LevelDesign/Captures/CombatUpgrades.png",texture.EncodeToPNG());
        }
        finally {camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
        Debug.Log("PASS generated assets captured without saving scene/camera.");
    }
    public static void CheckRegeneration()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Reconstrucao destrutiva apenas na copia batch.");
        var tutorial=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);
        Assert(tutorial.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single().ondas.Length==1,"Origem precisa ter uma onda para reproduzir heranca incorreta.");
        var source=File.ReadAllBytes(MapProgressionSetup.Tutorial);var dungeon=File.ReadAllBytes(DungeonGenerator.Destination);
        DungeonGenerator.BuildPlanned(tutorial,CourtyardLayout.Read(),MapProgressionSetup.Courtyard,CourtyardLayout.PlanPath,"Docs/LevelDesign/RegenerationBalanceChecks.md",WaveManager.PerfilMapa.Patio,true);
        var waves=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
        Assert(waves.perfilMapa==WaveManager.PerfilMapa.Patio&&waves.ondas.Length==5&&waves.ondas.Sum(w=>w.basicos+w.rapidos+w.distantes)==78,"Patio herdou a onda unica do tutorial.");
        Assert(waves.Continuo&&waves.Meta==50&&waves.encontro==ContinuousSurvivalSetup.ObterConfiguracao(WaveManager.PerfilMapa.Patio),"Reconstrucao herdou encontro continuo do tutorial.");
        Assert(source.SequenceEqual(File.ReadAllBytes(MapProgressionSetup.Tutorial))&&dungeon.SequenceEqual(File.ReadAllBytes(DungeonGenerator.Destination)),"Reconstrucao alterou origem/dungeon manual.");
        Debug.Log("PASS regeneration: tutorial/meta15 -> Patio/meta50,perfil legado preservado,115 spawns,origem e dungeon manual byte a byte preservadas.");
    }
    static void Tick()
    {
        int phase=SessionState.GetInt(Key,0);if(phase==0||!Application.isPlaying)return;
        try
        {
            if(phase==1)
            {
                if(GamePause.BloqueiaComandos)return;
                BuffChecks.Run();Assert(BuffChecks.Running,"Suite BuffChecks nao iniciou.");SessionState.SetInt(Key,2);deadline=EditorApplication.timeSinceStartup+180;return;
            }
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout BuffChecks.");
            if(BuffChecks.Running)return;Assert(BuffChecks.Passed,"BuffChecks falhou; veja erro anterior.");
            Debug.Log("PASS GameplayChecks Play: buffs/input/spam/soltura,confirmacao,countdown com comandos habilitados,morte e cinco ondas.");
            SessionState.SetInt(Key,0);EditorApplication.Exit(0);
        }
        catch(Exception e){Debug.LogException(e);SessionState.SetInt(Key,0);EditorApplication.Exit(1);}
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
