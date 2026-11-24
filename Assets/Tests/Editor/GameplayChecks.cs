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
        Debug.Log("PASS GameplayChecks: perfis1/5/5,dificuldade crescente,poses/cameras/menu preservados e ferramenta idempotente.");
    }
    public static void RunBuffs()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite batch encerra o Editor.");
        SessionState.SetInt(Key,1);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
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
