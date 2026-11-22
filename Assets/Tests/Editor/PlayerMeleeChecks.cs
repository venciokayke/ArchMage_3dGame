using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class PlayerMeleeChecks
{
    [MenuItem("Tools/Underdog/Check Melee Core (Edit Mode)")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Execute em Edit Mode.");
        var root=new GameObject("Melee checks");root.transform.position=new Vector3(200,0,200);
        try
        {
            var player=new GameObject("Player");player.transform.SetParent(root.transform,false);
            var own=player.AddComponent<Vida>(); Call(own,"Awake");
            var combat=player.AddComponent<PlayerCombat>();var melee=player.AddComponent<PlayerMelee>();Call(melee,"Awake");
            combat.danoPrimario=30;combat.explosao.dano=45;combat.rajada.dano=80;
            var front=Target(root.transform,new Vector3(0,0,1));front.gameObject.AddComponent<SphereCollider>();
            var back=Target(root.transform,new Vector3(0,0,-1));
            Physics.SyncTransforms();melee.Golpear(0);
            Assert(front.VidaAtual==70&&back.VidaAtual==100,"Combo: cone frontal e deduplicacao por Vida.");
            melee.Golpear(1);Assert(front.VidaAtual==25&&back.VidaAtual==55,"Circular deve atingir ambos uma vez.");
            var wall=new GameObject("Wall");wall.transform.SetParent(root.transform,false);wall.transform.localPosition=new Vector3(0,1,0.5f);wall.AddComponent<BoxCollider>().size=new Vector3(2,3,0.1f);
            Physics.SyncTransforms();melee.Golpear(2);Assert(front.VidaAtual==25,"Pesado nao pode atravessar parede.");
            own.ReceberDano(100);melee.Golpear(1);Assert(back.VidaAtual==55,"Morto nao pode causar dano.");
            GamePause.Definir(true);Assert(GamePause.BloqueiaComandos&&Time.timeScale==0,"Pausa deve bloquear comandos e tempo.");
            GamePause.Definir(false);Assert(!GamePause.Pausado&&Time.timeScale==1,"Retorno restaura tempo.");
            Debug.Log("PASS Melee: cone, multialvo, dano unico, parede, morte e pausa.");
        }
        finally { GamePause.Definir(false); UnityEngine.Object.DestroyImmediate(root); }
    }
    static Vida Target(Transform root,Vector3 offset)
    {
        var item=new GameObject("Target");item.transform.SetParent(root,false);item.transform.localPosition=offset;item.AddComponent<CapsuleCollider>().center=Vector3.up;
        var life=item.AddComponent<Vida>();Call(life,"Awake");return life;
    }
    static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
