using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class EnemyDifficultyChecks
{
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use copia batch.");
        var protectedPaths=GameplayBalanceSetup.Scenes.SelectMany(p=>new[]{p,p+".meta"}).Concat(new[]{"Assets/Scenes/MainMenu.unity","Assets/Prefabs/Warrior.prefab","ProjectSettings/EditorBuildSettings.asset",HealingSetup.HeartPath,"Assets/Generated/ContinuousSurvival/Tutorial.asset","Assets/Generated/ContinuousSurvival/Guarnicao.asset","Assets/Generated/ContinuousSurvival/Patio.asset"}).ToArray();
        var protectedFiles=protectedPaths.ToDictionary(p=>p,File.ReadAllBytes);
        var normalPaths=new List<string>();var guardianPaths=new List<string>();
        foreach(string path in GameplayBalanceSetup.Scenes)
        {
            var scene=EditorSceneManager.OpenScene(path);var w=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single();
            if(normalPaths.Count==0)normalPaths.AddRange(new[]{w.basico,w.rapido,w.distante}.Select(AssetDatabase.GetAssetPath));
            guardianPaths.Add(AssetDatabase.GetAssetPath(w.GetComponent<FinalEncounter>().elitePrefab));
        }
        var paths=normalPaths.Concat(guardianPaths).ToArray();
        var before=paths.Select(p=>
        {
            var ai=AssetDatabase.LoadAssetAtPath<EnemyAI>(p);var animator=ai.GetComponentInChildren<Animator>();var controller=(AnimatorController)animator.runtimeAnimatorController;
            return(path:p,hp:ai.GetComponent<Vida>().vidaMaxima,speed:ai.velocidade,weapon:AssetDatabase.GetAssetPath(ai.arma),scale:ai.transform.localScale,avatar:AssetDatabase.GetAssetPath(animator.avatar),controller:AssetDatabase.GetAssetPath(controller),special:StableJson(ai.GetComponent<EnemySpecialAttack>()),agent:StableJson(ai.GetComponent<UnityEngine.AI.NavMeshAgent>()),body:StableJson(ai.GetComponent<CharacterController>()),states:States(controller),clips:controller.animationClips.Where(c=>!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(c))).Select(AssetDatabase.GetAssetPath).Distinct().ToDictionary(c=>c,File.ReadAllBytes));
        }).ToArray();
        var metas=paths.Concat(before.Select(p=>p.controller)).Select(p=>p+".meta").Distinct().ToDictionary(p=>p,File.ReadAllBytes);
        EnemyDifficultySetup.Prepare();
        var report=new System.Text.StringBuilder("# Balanceamento CP35 — Edit Mode\n\n");
        for(int i=0;i<paths.Length;i++)
        {
            var old=before[i];var ai=AssetDatabase.LoadAssetAtPath<EnemyAI>(paths[i]);var animator=ai.GetComponentInChildren<Animator>();var controller=(AnimatorController)animator.runtimeAnimatorController;
            Assert(ai.versaoDificuldade==(i==2?2:i==5?3:i<3?1:2)&&ai.moverAoAtacar&&ai.dano==new[]{12,9,10,16,14,13}[i]&&Mathf.Approximately(ai.intervaloAtaque,new[]{.95f,.75f,1.8f,.9f,.75f,1.8f}[i]),"Cadencia/dano/movimento divergentes: "+paths[i]);
            Assert(ai.GetComponent<Vida>().vidaMaxima==(i<3?old.hp:EnemyDifficultySetup.GuardianHealth[i-3])&&ai.velocidade==old.speed&&AssetDatabase.GetAssetPath(ai.arma)==old.weapon&&ai.transform.localScale==old.scale&&AssetDatabase.GetAssetPath(animator.avatar)==old.avatar&&AssetDatabase.GetAssetPath(controller)==old.controller,"Vida/identidade/prefab alterado indevidamente: "+paths[i]);
            var skill=ai.GetComponent<EnemySpecialAttack>();
            Assert((i==5||old.special==StableJson(skill))&&old.agent==StableJson(ai.GetComponent<UnityEngine.AI.NavMeshAgent>())&&old.body==StableJson(ai.GetComponent<CharacterController>()),"Especial/capsula/agente alterados.");
            if(i==5)Assert(skill.explosivo.habilitado&&skill.explosivo.projetil!=null&&skill.explosivo.carga!=null&&skill.explosivo.preparo>=1.3f&&skill.explosivo.recuperacao>=1&&skill.rajada.quantidade==8&&skill.rajada.cooldown==8,"Mage precisa de carga/recuperacao e menos tiros.");
            Assert(old.clips.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&old.states.OrderBy(p=>p.Key).SequenceEqual(States(controller).OrderBy(p=>p.Key)),"Clipe/Hit/Death/locomocao alterados.");
            var attack=controller.layers[ai.camadaAtaque].stateMachine.states.Single(s=>s.state.name=="Attack").state;
            var events=AnimationUtility.GetAnimationEvents((AnimationClip)attack.motion).Where(e=>e.functionName=="AplicarGolpe").ToArray();
            Assert(events.Length==1&&events[0].time/attack.speed<=.3f,"Golpe precisa de evento unico com impacto responsivo.");
            report.AppendLine($"- {paths[i]}: HP{ai.GetComponent<Vida>().vidaMaxima},dano{ai.dano},intervalo{ai.intervaloAtaque},impacto{events[0].time/attack.speed:0.000}s.");
        }
        var saved=paths.Concat(before.Select(p=>p.controller)).Distinct().ToDictionary(p=>p,File.ReadAllBytes);EnemyDifficultySetup.Prepare();
        Assert(saved.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&metas.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key)))&&protectedFiles.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Idempotencia/GUIDs/cenas/quantidades/mapas/jogadores/cura alterados.");
        File.WriteAllText("Docs/LevelDesign/EnemyDifficultyChecks.md",report+"\nPASS Edit Mode: vida/cadencia,eventos unicos,Mage balanceado/explosivo configurado,especiais dos outros arquetipos/Hit/Death/locomocao/rig/agente preservados,GUIDs e ferramenta idempotentes,cenas/configuracoes/quantidades/jogadores/cura intactos. Nao valida dificuldade humana,FPS ou build.\n");
        Debug.Log("PASS EnemyDifficulty Edit:750/650/1800,impactos responsivos,sem alterar cenas/quantidades,GUIDs e idempotencia.");
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static string StableJson(UnityEngine.Object value)=>System.Text.RegularExpressions.Regex.Replace(EditorJsonUtility.ToJson(value),"\"instanceID\":-?\\d+","\"instanceID\":0");
    static Dictionary<string,string> States(AnimatorController controller)=>controller.layers.SelectMany((layer,i)=>layer.stateMachine.states.Where(s=>s.state.name!="Attack").Select(s=>(key:i+":"+s.state.name,state:s.state))).ToDictionary(s=>s.key,s=>string.Join("|",s.state.motion!=null?GlobalObjectId.GetGlobalObjectIdSlow(s.state.motion).ToString():"",s.state.speed,s.state.speedParameter,s.state.speedParameterActive,s.state.writeDefaultValues,s.state.cycleOffset,s.state.mirror,s.state.tag,string.Join(",",s.state.transitions.Select(t=>GlobalObjectId.GetGlobalObjectIdSlow(t)))));
}
