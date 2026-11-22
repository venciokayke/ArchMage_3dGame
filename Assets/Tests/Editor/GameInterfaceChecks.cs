using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;

public static class GameInterfaceChecks
{
    [MenuItem("Tools/Underdog/Check Interface Assets (Edit Mode)")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Execute em Edit Mode.");
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Salve a cena antes da verificacao.");
        var old=EditorBuildSettings.scenes;string original=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        string folder=GameInterfaceSetup.NewFolder();
        try
        {
            string source=AssetDatabase.FindAssets("UnderdogSurvival t:Scene").Select(AssetDatabase.GUIDToAssetPath).Single(p=>p=="Assets/Scenes/UnderdogSurvival.unity");
            string arena=folder+"/ValidationArena.unity";Assert(AssetDatabase.CopyAsset(source,arena),"Copia segura da arena.");EditorSceneManager.OpenScene(arena);
            var manager=UnityEngine.Object.FindFirstObjectByType<WaveManager>();string waves=JsonUtility.ToJson(manager);
            var camera=UnityEngine.Object.FindFirstObjectByType<Cinemachine.CinemachineVirtualCamera>();string cameraJson=EditorJsonUtility.ToJson(camera);
            GameInterfaceSetup.Apply(manager,folder,folder+"/ValidationMenu.unity");
            var appliedFlow=UnityEngine.Object.FindFirstObjectByType<GameFlow>();
            AssetDatabase.CreateFolder(folder,"Polish");
            VisualPolishSetup.Apply(appliedFlow,folder+"/Polish");
            AssetDatabase.CreateFolder(folder,"PolishRepeat");
            VisualPolishSetup.Apply(appliedFlow,folder+"/PolishRepeat");
            Assert(JsonUtility.ToJson(manager)==waves,"Ondas e referencias originais preservadas.");Assert(EditorJsonUtility.ToJson(camera)==cameraJson,"Camera preservada.");
            var flow=UnityEngine.Object.FindFirstObjectByType<GameFlow>();var warrior=flow.definicao.guerreiro;
            Assert(warrior.GetComponent<Vida>().vidaMaxima==175&&Mathf.Approximately(warrior.GetComponent<Vida>().reducaoDano,0.2f),"Atributos do Guerreiro.");
            Assert(flow.definicao.logo!=null,"Logo precisa de Sprite importado.");
            Assert(warrior.GetComponent<PlayerMelee>().pivoVisual!=null,"Giro requer pivo visual separado.");
            Assert(warrior.GetComponent<PlayerCombat>().explosao.efeito.GetComponent<MeleeSweepEffect>()!=null,"Circular requer rastro fisico, sem explosao.");
            Assert(warrior.GetComponent<PlayerMovement>()!=null&&warrior.GetComponent<PlayerMelee>().rastro!=null,"Movimento/stamina e espada.");
            var controller=warrior.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;
            foreach(var name in warrior.GetComponent<PlayerMelee>().estadosCombo.Concat(new[]{"Upper Body.Circular","Upper Body.Heavy"}))
            {
                var state=controller.layers[1].stateMachine.states.Single(s=>"Upper Body."+s.state.name==name).state;
                Assert(AnimationUtility.GetAnimationEvents((AnimationClip)state.motion).Count(e=>e.functionName=="LancarMagia")==1,"Evento unico de "+name);
            }
            PlayerMeleeChecks.Run();
            VisualPolishChecks.Defence();
            BuffInputChecks.Run();
            System.IO.Directory.CreateDirectory("Temp/InterfaceClasses");
            System.IO.File.WriteAllText("Temp/InterfaceClasses/definition.txt",AssetDatabase.GetAssetPath(flow.definicao));
            Debug.Log("PASS Interface Assets: copia segura, ondas/camera preservadas, Knight175/20%, logo, giro/defesa, espada/rastro e eventos unicos. Pasta de validacao: "+folder);
        }
        finally
        {
            EditorBuildSettings.scenes=old;
            if(!string.IsNullOrEmpty(original))EditorSceneManager.OpenScene(original);else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        }
    }
    static void Assert(bool condition,string text){if(!condition)throw new InvalidOperationException(text);}
}
