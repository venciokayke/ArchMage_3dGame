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
            CheckPrimaryImpact(root.transform);
            Debug.Log("PASS Melee: cone, multialvo, dano unico, parede, morte e pausa.");
        }
        finally { GamePause.Definir(false); UnityEngine.Object.DestroyImmediate(root); }
    }
    static Vida Target(Transform root,Vector3 offset)
    {
        var item=new GameObject("Target");item.transform.SetParent(root,false);item.transform.localPosition=offset;item.AddComponent<CapsuleCollider>().center=Vector3.up;
        var life=item.AddComponent<Vida>();Call(life,"Awake");return life;
    }
    static void CheckPrimaryImpact(Transform root)
    {
        var group=new GameObject("Primary impact checks");group.transform.SetParent(root,false);group.transform.localPosition=Vector3.right*20;
        var player=new GameObject("Warrior");player.transform.SetParent(group.transform,false);var own=player.AddComponent<Vida>();Call(own,"Awake");
        var combat=player.AddComponent<PlayerCombat>();combat.danoPrimario=10;var melee=player.AddComponent<PlayerMelee>();Call(melee,"Awake");
        var front=Target(group.transform,new Vector3(-.4f,0,1.5f));var second=Target(group.transform,new Vector3(.4f,0,1.5f));
        foreach(var life in new[]{front,second}){life.gameObject.AddComponent<EnemyAI>();life.gameObject.AddComponent<SphereCollider>();}
        Physics.SyncTransforms();melee.Golpear(0);
        var push=front.GetComponent<CombatDisplacement>();var otherPush=second.GetComponent<CombatDisplacement>();
        Assert(front.VidaAtual==90&&second.VidaAtual==90&&push.Ativo&&otherPush.Ativo,"Combo precisa empurrar varios alvos uma vez por Vida.");
        push.Limpar();otherPush.Limpar();melee.Golpear(0);
        Assert(front.VidaAtual==80&&!push.Ativo&&!otherPush.Ativo,"Intervalo de impacto nao deve bloquear dano nem reempurrar.");
        Set(front.GetComponent<EnemyAI>(),"momentoDoGolpe",Time.time+10);melee.Golpear(0);
        Assert(front.VidaAtual==70&&(float)Get(front.GetComponent<EnemyAI>(),"momentoDoGolpe")<0&&!push.Ativo,"Todo golpe valido cancela basico mesmo durante intervalo do impulso.");
        Set(melee,"proximoEmpurraoPrimario",float.NegativeInfinity);front.aceitaDano=second.aceitaDano=false;melee.Golpear(0);
        Assert(!push.Ativo&&(float)Get(melee,"proximoEmpurraoPrimario")==float.NegativeInfinity,"Golpe sem dano nao consome impacto.");
        front.aceitaDano=true;var special=front.gameObject.AddComponent<EnemySpecialAttack>();
        var phase=typeof(EnemySpecialAttack).GetField("fase",BindingFlags.Instance|BindingFlags.NonPublic);phase.SetValue(special,Enum.ToObject(phase.FieldType,1));
        melee.Golpear(0);Assert(front.VidaAtual==60&&special.Preparando&&!push.Ativo,"Combo nao deve cancelar especial telegrafado.");
        special.Cancelar();GamePause.Definir(true);melee.Golpear(0);Assert(front.VidaAtual==60&&!push.Ativo,"Pause nao permite golpe/empurrao.");GamePause.Definir(false);
        melee.enabled=false;melee.Golpear(0);Assert(front.VidaAtual==60&&!push.Ativo,"Componente desativado nao causa impacto.");
        Debug.Log("PASS Warrior impact: multialvo/deduplicacao,intervalo,sem dano,especial protegido,pausa e desativacao.");
        var impulse=group.AddComponent<CombatDisplacement>();impulse.Aplicar(Vector3.forward,9,.28f);impulse.Aplicar(Vector3.forward,9,.28f);
        Assert(Mathf.Abs(impulse.ConsumirPasso(.28f).z-1.26f)<.001f&&!impulse.Ativo,"Impulsos repetidos nao devem somar velocidade nem encerrar fora da duracao.");
    }
    static object Get(object target,string name)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(target);
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(target,null);
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
