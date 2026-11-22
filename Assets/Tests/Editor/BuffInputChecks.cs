using System;
using UnityEditor;
using UnityEngine;

public static class BuffInputChecks
{
    [MenuItem("Tools/Underdog/Check Buff Input Gate (Edit Mode)")]
    public static void Run()
    {
        var gate=new ReleaseInputGate();gate.Reiniciar(0,0.75f);
        for(int frame=0;frame<200;frame++)Assert(!gate.Atualizar(frame*0.01f,frame,true),"Ataque/tecla mantidos nao podem liberar cartas, mesmo depois de 0.75s.");
        Assert(!gate.Atualizar(2,200,false),"MouseUp de clique antigo nao seleciona no frame da soltura.");
        Assert(gate.Atualizar(2.01f,201,true),"Nova entrada apos frame neutro deve funcionar.");
        gate.Reiniciar(3,0.75f);
        Assert(!gate.Atualizar(3.1f,210,false),"Soltar antes do tempo minimo nao remove bloqueio.");
        Assert(!gate.Atualizar(3.8f,211,true),"Pressionar novamente durante bloqueio exige nova soltura.");
        Assert(!gate.Atualizar(3.81f,212,false)&&gate.Atualizar(3.82f,213,false),"Exigir frame neutro apos tempo minimo.");
        gate.Reiniciar(4,0);Assert(!gate.Atualizar(4,220,true)&&!gate.Atualizar(4.1f,221,false)&&gate.Atualizar(4.2f,222,true),"Confirmacao/retorno tambem exigem nova entrada.");
        Debug.Log("PASS Buff Input Gate: 0.75s, botoes/teclas mantidos, soltura, frame neutro e nova entrada.");
    }
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
