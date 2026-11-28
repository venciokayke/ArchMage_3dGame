using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class PrefabOrganizationChecks
{
    const string Key="Underdog.PrefabChecks";
    static IEnumerator suite;static double deadline;
    static PrefabOrganizationChecks(){EditorApplication.update+=Tick;}
    public static void Edit()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Verificacao exclusiva da copia isolada.");
        PrefabOrganizationSetup.Prepare();
        var paths=AssetDatabase.FindAssets("t:Prefab",new[]{"Assets"}).Select(AssetDatabase.GUIDToAssetPath).ToArray();
        Assert(paths.All(p=>p.StartsWith("Assets/Prefabs/")||p.StartsWith("Assets/Assets_Externos/")),"Prefab do jogo fora de Assets/Prefabs.");
        var before=paths.ToDictionary(p=>p,File.ReadAllBytes);PrefabOrganizationSetup.Prepare();
        Assert(before.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Segunda execucao alterou prefabs.");
        var mage=AssetDatabase.LoadAssetAtPath<PlayerHp>(PrefabAssets.Mage);var combat=mage.GetComponent<PlayerCombat>();
        Assert(PrefabOrganizationSetup.Supports(combat)&&Mathf.Approximately(combat.empurraoProjetil,1),"Mage perdeu os ajustes manuais ou animacoes.");
        Assert(AssetDatabase.AssetPathToGUID(PrefabAssets.Mage)=="b2a70e595cd6bff4aa3722e424d29aae"&&AssetDatabase.AssetPathToGUID(PrefabAssets.Warrior)=="f657865b4ed8db74486fe7b68d494821","GUIDs dos jogadores mudaram.");
        Debug.Log("PASS Prefab Edit: organizacao,GUIDs,conteudo protegido,idempotencia,Mage1/Animator e classes conectadas.");
    }
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Suite encerra Editor;use copia isolada.");
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);SessionState.SetBool(Key,true);EditorApplication.isPlaying=true;
    }
    static void Tick()
    {
        if(!SessionState.GetBool(Key,false)||!Application.isPlaying)return;
        try
        {
            if(suite==null){suite=Play();deadline=EditorApplication.timeSinceStartup+120;}
            Assert(EditorApplication.timeSinceStartup<deadline,"Timeout nas habilidades dos prefabs.");
            if(suite.MoveNext())return;
            Debug.Log("PASS Prefab Play: duas classes,3habilidades cada por Animation Events reais,dano unico,Mage1 e reinicio de instancias.");Finish(0);
        }
        catch(Exception error){Debug.LogException(error);Finish(1);}
    }
    static IEnumerator Play()
    {
        GamePause.Limpar();var camera=new GameObject("Prefab test camera").AddComponent<Camera>();camera.tag="MainCamera";
        var floor=new GameObject("Prefab test floor").AddComponent<BoxCollider>();floor.transform.position=new Vector3(800,-.1f,800);floor.size=new Vector3(40,.2f,40);
        var damageTarget=new GameObject("Prefab target");var life=damageTarget.AddComponent<Vida>();life.DefinirMaximo(5000,true);damageTarget.AddComponent<CapsuleCollider>().center=Vector3.up;
        foreach(string path in new[]{PrefabAssets.Mage,PrefabAssets.Warrior})
        {
            var player=UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<PlayerHp>(path),new Vector3(800,.05f,800),Quaternion.identity);
            camera.transform.position=player.transform.position+new Vector3(0,12,-10);camera.transform.LookAt(player.transform.position);
            yield return null;yield return null;
            var combat=player.GetComponent<PlayerCombat>();Assert(combat.enabled,"Prefab iniciou com combate invalido: "+path);
            var movement=player.GetComponent<PlayerMovement>();movement.enabled=false;player.Vida.aceitaDano=false;
            var type=combat.GetType();const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
            for(int skill=0;skill<3;skill++)
            {
                life.RestaurarVida(5000);float before=life.VidaAtual;
                type.GetField("miraValida",flags).SetValue(combat,true);
                type.GetField("direcaoMira",flags).SetValue(combat,Vector3.forward);
                type.GetMethod("SolicitarAtaque",flags).Invoke(combat,new object[]{skill});
                float until=Time.time+3;
                while(Time.time<until)
                {
                    damageTarget.transform.position=player.transform.position+player.transform.forward*1.6f;
                    Physics.SyncTransforms();yield return null;
                    foreach(var shot in UnityEngine.Object.FindObjectsOfType<Projectile>().Where(p=>p.dono==player.transform))
                        Assert(Mathf.Approximately(shot.empurrao,combat.empurraoProjetil),"Disparo ignorou empurrao configurado no prefab.");
                }
                float expected=skill==0?combat.danoPrimario:skill==1?combat.explosao.dano:combat.rajada.dano*(combat.CorpoACorpo?1:combat.rajada.quantidade);
                Assert(Mathf.Abs(before-life.VidaAtual-expected)<.01f,"Dano por evento real incorreto em "+path+",habilidade"+skill+": "+(before-life.VidaAtual)+" esperado"+expected);
            }
            UnityEngine.Object.Destroy(player.gameObject);yield return null;
        }
    }
    static void Finish(int code){SessionState.SetBool(Key,false);GamePause.Limpar();EditorApplication.Exit(code);}
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
