using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class DungeonFadeChecks
{
    [MenuItem("Tools/Underdog/Dungeon/Check Smooth Occlusion")]
    public static void Run()
    {
        var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
        var owner=new GameObject("Fade check");
        var source=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        var renderer=block.GetComponent<Renderer>();renderer.sharedMaterial=source;
        var visibility=owner.AddComponent<DungeonVisibility>();
        var flags=BindingFlags.Instance|BindingFlags.NonPublic;
        void Call(string name,params object[] args)=>typeof(DungeonVisibility).GetMethod(name,flags).Invoke(visibility,args);
        var hidden=(System.Collections.Generic.HashSet<Renderer>)typeof(DungeonVisibility).GetField("hidden",flags).GetValue(visibility);
        try
        {
            Call("PrepararFade",renderer);hidden.Add(renderer);
            Call("AtualizarFade",visibility.duracaoFade/2);
            Assert(!renderer.forceRenderingOff&&renderer.sharedMaterial!=source,"Primeira metade deve continuar visivel com material temporario.");
            Assert(Mathf.Abs(renderer.sharedMaterial.GetColor("_BaseColor").a-0.5f)<0.01f,"Alpha intermediario incorreto.");
            Assert(source.GetFloat("_Surface")==0&&source.GetColor("_BaseColor").a==1,"Material original foi modificado.");
            hidden.Clear();Call("AtualizarFade",visibility.duracaoFade/4);
            Assert(renderer.sharedMaterial.GetColor("_BaseColor").a>0.5f,"Fade deve inverter suavemente ao liberar a visao.");
            hidden.Add(renderer);Call("AtualizarFade",visibility.duracaoFade);
            Assert(renderer.forceRenderingOff&&block.GetComponent<Collider>().enabled,"Ocultacao completa nao pode remover colisao.");
            Call("OnDisable");
            Assert(!renderer.forceRenderingOff&&renderer.sharedMaterial==source,"Desativar deve restaurar material/visibilidade.");
            Debug.Log("PASS DungeonFadeChecks: alpha intermediario, reversao, colisao, materiais originais e restauracao.");
        }
        finally { UnityEngine.Object.DestroyImmediate(owner);UnityEngine.Object.DestroyImmediate(block);UnityEngine.Object.DestroyImmediate(source); }
    }
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
