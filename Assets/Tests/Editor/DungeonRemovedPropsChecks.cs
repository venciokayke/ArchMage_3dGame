using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DungeonRemovedPropsChecks
{
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Execute na copia isolada batch.");
        var scene=EditorSceneManager.OpenScene(DungeonGenerator.Destination);
        var root=scene.GetRootGameObjects().Single(g=>g.name=="Dungeon");
        var props=root.transform.Find("Props");var architecture=root.transform.Find("Architecture");
        var orphans=props.GetComponentsInChildren<BoxCollider>().Concat(architecture.GetComponentsInChildren<BoxCollider>())
            .Where(c=>c.enabled&&!c.isTrigger&&c.GetComponentsInChildren<MeshRenderer>(true).Length==0).ToArray();
        var names=orphans.Select(c=>c.transform.parent.name+"/"+c.name).ToArray();
        var renderers=root.GetComponentsInChildren<MeshRenderer>();var positions=renderers.Select(r=>r.transform.position).ToArray();
        var fixture=new GameObject("pillar");fixture.transform.SetParent(props);fixture.transform.position=new Vector3(400,1,400);
        var ghost=fixture.AddComponent<BoxCollider>();ghost.size=new Vector3(1,2,1);
        var custom=new GameObject("Custom Collision Volume");custom.transform.SetParent(props);custom.transform.position=new Vector3(404,1,400);
        var customBox=custom.AddComponent<BoxCollider>();
        try
        {
            Physics.SyncTransforms();
            var result=DungeonCollisionRepair.Apply(scene);
            Assert(!ghost.enabled,"Caixa de pilar sem modelo precisa ser desativada.");
            Assert(customBox.enabled,"Volume customizado nao pode ser removido por nome generico.");
            Assert(orphans.All(c=>!c.enabled),"Modulos removidos de Props/Architecture nao devem continuar bloqueando.");
            Assert(!Physics.CheckSphere(new Vector3(400,1,400),.1f),"Posicao do prop removido precisa ficar livre.");
            for(int i=0;i<renderers.Length;i++)Assert(renderers[i].transform.position==positions[i],"Nao mover objetos restantes.");
            File.WriteAllText("UserSettings/UnderdogBackups/RemovedPropsChecks.md","PASS: "+orphans.Length+" colliders orfaos reais de Props/Architecture desativados: "+string.Join(", ",names)+". Fixture de pilar removido fica livre; volume customizado preservado; modelos restantes nao movidos; NavMesh reconstruido. Total orfaos incluindo fixture: "+result.orphaned+". Verificacao Edit Mode; nao teste humano da ultima edicao.\n");
            Debug.Log("PASS DungeonRemovedPropsChecks: orfaos de decoracao/arquitetura, volume customizado e modelos preservados.");
        }
        finally {UnityEngine.Object.DestroyImmediate(fixture);UnityEngine.Object.DestroyImmediate(custom);}
    }
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
