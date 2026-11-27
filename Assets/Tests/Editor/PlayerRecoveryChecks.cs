using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PlayerRecoveryChecks
{
    const string Key="Underdog.RecoveryChecks";
    const string Report="Docs/LevelDesign/PlayerRecoveryChecks.md";
    static IEnumerator suite;
    static double deadline;
    static PlayerRecoveryChecks(){EditorApplication.update+=Tick;}
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Execute na copia batch, sem dirigir o Editor principal.");
        var scene=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);
        var flow=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GameFlow>()).Single();
        SessionState.SetString(Key+"Mage",AssetDatabase.GetAssetPath(flow.definicao.mago));
        SessionState.SetString(Key+"Warrior",AssetDatabase.GetAssetPath(flow.definicao.guerreiro));
        File.WriteAllText(Report,"# Regeneração — Play Mode automatizado\n\nUnity2022.3.62f3, prefabs reais das duas classes; timers curtos configurados pela fixture.\n");
        SessionState.SetBool(Key,true);EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(suite==null){suite=Suite();deadline=EditorApplication.timeSinceStartup+60;}
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout de regeneracao.");
            if(suite.MoveNext())return;
            Debug.Log("PASS PlayerRecovery: Mago/Guerreiro, atraso, cura gradual, novo hit, invulnerabilidade, pausas, teto e morte.");Finish(0);
        }
        catch(Exception e){Debug.LogException(e);File.AppendAllText(Report,"\nFAIL "+e);Finish(1);}
    }
    static IEnumerator Suite()
    {
        GamePause.Limpar();
        var camera=new GameObject("Recovery camera").AddComponent<Camera>();camera.tag="MainCamera";
        foreach(string name in new[]{"Mage","Warrior"})
        {
            var player=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PlayerHp>(SessionState.GetString(Key+name,"")),new Vector3(500,0,500),Quaternion.identity);
            player.GetComponent<PlayerMovement>().enabled=false;player.GetComponent<PlayerCombat>().enabled=false;
            yield return null;yield return null;
            Assert(player.atrasoRegeneracao==5&&player.regeneracaoPorSegundo==3,"Padroes nao chegaram ao prefab existente.");
            var buffObject=new GameObject("Recovery buff fixture");var buffs=buffObject.AddComponent<PlayerBuffs>();buffs.Inicializar(player,null);
            var saved=new int[PlayerBuffs.Padroes().Length];saved[(int)TipoBuff.Regeneracao]=2;buffs.RestaurarAcumulos(saved);
            Assert(player.regeneracaoPorSegundo==5&&player.atrasoRegeneracao==5,"Buff deve ampliar regeneracao sem encurtar atraso.");
            var life=player.Vida;life.invulnerabilidade=0;player.atrasoRegeneracao=.25f;
            life.ReceberDano(30);float damaged=life.VidaAtual,until=Time.time+.1f;
            while(Time.time<until)yield return null;
            Assert(life.VidaAtual==damaged,"Curou antes do atraso.");
            GamePause.Definir(true);until=Time.unscaledTime+.3f;
            while(Time.unscaledTime<until)yield return null;
            Assert(life.VidaAtual==damaged,"Curou pausado.");GamePause.Definir(false);
            until=Time.time+.35f;while(Time.time<until)yield return null;
            Assert(life.VidaAtual>damaged&&life.VidaAtual<life.vidaMaxima,"Nao regenerou gradualmente ao retomar.");
            life.ReceberDano(5);damaged=life.VidaAtual;until=Time.time+.1f;
            while(Time.time<until)yield return null;
            Assert(life.VidaAtual==damaged,"Novo hit nao reiniciou atraso.");
            life.invulnerabilidade=.3f;life.ReceberDano(1);damaged=life.VidaAtual;float start=Time.time;until=start+.15f;
            while(Time.time<until)yield return null;
            life.ReceberDano(10);Assert(life.VidaAtual==damaged,"Hit invulneravel aplicou dano.");
            until=start+.33f;while(Time.time<until)yield return null;
            Assert(life.VidaAtual>damaged+.2f,"Hit ignorado reiniciou atraso.");
            damaged=life.VidaAtual;GamePause.Recompensa(true);until=Time.unscaledTime+.3f;
            while(Time.unscaledTime<until)yield return null;
            Assert(life.VidaAtual==damaged,"Regenerou durante melhoria/countdown.");GamePause.Recompensa(false);
            life.aceitaDano=false;until=Time.time+.15f;while(Time.time<until)yield return null;
            Assert(life.VidaAtual==damaged,"Regenerou com gameplay desativado.");life.aceitaDano=true;
            player.atrasoRegeneracao=0;player.regeneracaoPorSegundo=10000;until=Time.time+.2f;
            while(life.VidaAtual<life.vidaMaxima&&Time.time<until)yield return null;
            Assert(life.VidaAtual==life.vidaMaxima,"Cura nao respeitou teto.");
            life.invulnerabilidade=0;life.ReceberDano(10000);until=Time.time+.15f;while(Time.time<until)yield return null;
            Assert(life.EstaMorto&&life.VidaAtual==0,"Regeneracao reviveu jogador.");
            File.AppendAllText(Report,$"\nPASS {name}: defaults5s/3HPs,buff restaurado+2HPs sem alterar atraso, espera, cura parcial, novo dano reinicia, hit invulnerável ignorado, pause/recompensa não curam, gameplay desativado, teto e morte.\n");
            UnityEngine.Object.DestroyImmediate(player.gameObject);UnityEngine.Object.DestroyImmediate(buffObject);GamePause.Limpar();
        }
        File.AppendAllText(Report,"\nPendente: percepção de ritmo e sobrevivência em combate humano, input físico e build.\n");
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    static void Finish(int code){SessionState.SetBool(Key,false);GamePause.Limpar();EditorApplication.Exit(code);}
}
