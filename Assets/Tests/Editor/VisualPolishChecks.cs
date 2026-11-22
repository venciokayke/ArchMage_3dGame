using System;
using System.Reflection;
using UnityEngine;
using UnityEditor;

public static class VisualPolishChecks
{
    [MenuItem("Tools/Underdog/Check Warrior Defence (Edit Mode)")]
    public static void Defence()
    {
        if(Application.isPlaying)throw new InvalidOperationException("Execute fora de Play.");
        var root=new GameObject("Defence self-check");
        try
        {
            var life=root.AddComponent<Vida>();life.DefinirMaximo(500,true);life.reducaoDano=0.2f;
            life.Proteger(0.5f,1);life.ReceberDano(100);Assert(Mathf.Approximately(life.VidaAtual,460),"Protecao multiplica resistencia: 100 -> 40.");
            Assert(Mathf.Approximately(life.reducaoDano,0.2f),"Defesa nao sobrescreve buffs/resistencia.");
            typeof(Vida).GetField("protecaoAte",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(life,Time.time-1);
            life.ReceberDano(100);Assert(Mathf.Approximately(life.VidaAtual,380),"Protecao expirada deve causar 80.");
            life.Proteger(0.5f,1);life.CancelarProtecao();life.ReceberDano(100);Assert(Mathf.Approximately(life.VidaAtual,300),"Cancelamento remove protecao.");
            life.reducaoDano=0.4f;life.Proteger(0.5f,1);life.ReceberDano(100);Assert(Mathf.Approximately(life.VidaAtual,270),"Buff de resistencia continua combinado.");
            life.CancelarProtecao();life.ReceberDano(10000);life.Proteger(0.5f,1);Assert(life.EstaMorto&&life.ProtecaoAtual==0,"Morte nao mantem defesa.");
            Debug.Log("PASS Defence: resistencia, expiracao, cancelamento, buffs e morte.");
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
