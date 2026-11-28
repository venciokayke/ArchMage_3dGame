using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

public static class DungeonCollisionChecks
{
    public static void Run()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Execute somente na copia de verificacao batch; teste modifica a copia.");
        var scene=EditorSceneManager.OpenScene(DungeonGenerator.Destination);
        var root=scene.GetRootGameObjects().Single(g=>g.name=="Dungeon");
        var renderers=root.GetComponentsInChildren<MeshRenderer>();
        var positions=renderers.Select(r=>r.transform.position).ToArray();
        var rotations=renderers.Select(r=>r.transform.rotation).ToArray();
        var scales=renderers.Select(r=>r.transform.lossyScale).ToArray();
        var old=new Vector3(8,.11f,10.5f);
        Physics.SyncTransforms();
        Assert(Physics.CheckCapsule(old+Vector3.up*.5f,old+Vector3.up*1.5f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Snapshot deve reproduzir parede invisivel no local antigo.");
        var result=DungeonCollisionRepair.Apply(scene);
        Assert(result.updated>0&&result.addedFloors>0,"Detectar caixas deslocadas e pisos duplicados sem collider proprio.");
        for(int i=0;i<renderers.Length;i++)
            Assert(renderers[i].transform.position==positions[i]&&renderers[i].transform.rotation==rotations[i]&&renderers[i].transform.lossyScale==scales[i],"Ferramenta nao pode mover modelos do usuario.");
        Assert(!Physics.CheckCapsule(old+Vector3.up*.5f,old+Vector3.up*1.5f,.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Local antigo da parede deve ficar livre para jogador.");
        Assert(Physics.CheckCapsule(new Vector3(8,.61f,16.44f),new Vector3(8,1.61f,16.44f),.35f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),"Nova posicao da parede deve continuar solida.");
        var floor=new Vector3(-2,0,14);
        Assert(Physics.Raycast(floor+Vector3.up*2,Vector3.down,out var ground,3)&&Mathf.Abs(ground.point.y)<.1f,"Piso acrescentado deve sustentar o jogador.");
        var actor=new GameObject("Temporary controller collision check",typeof(CharacterController));
        try
        {
            var controller=actor.GetComponent<CharacterController>();controller.height=2;controller.radius=.4f;controller.center=Vector3.up;
            controller.enabled=false;actor.transform.position=old;controller.enabled=true;Physics.SyncTransforms();
            controller.Move(Vector3.forward*.8f);
            Assert(actor.transform.position.z>old.z+.5f,"CharacterController deve atravessar a antiga linha da parede.");
            controller.enabled=false;actor.transform.position=new Vector3(8,.11f,14.5f);controller.enabled=true;Physics.SyncTransforms();
            controller.Move(Vector3.forward*8);
            Assert(actor.transform.position.z<16,"Deslocamento rapido do CharacterController deve parar na parede movida.");
        }
        finally {UnityEngine.Object.DestroyImmediate(actor);}
        var nav=root.GetComponent<ArenaNavigation>();var data=NavMesh.AddNavMeshData(nav.dados);
        try
        {
            var path=new NavMeshPath();
            Assert(NavMesh.SamplePosition(floor,out var destination,.4f,NavMesh.AllAreas),"Novo piso deve estar coberto pelo novo NavMesh.");
            Assert(NavMesh.SamplePosition(new Vector3(-6,0,-26),out var source,1,NavMesh.AllAreas)&&NavMesh.CalculatePath(source.position,destination.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Novo piso precisa de caminho conectado para inimigos.");
        }
        finally {data.Remove();}
        int count=root.GetComponentsInChildren<Collider>(true).Length;
        var again=DungeonCollisionRepair.Apply(scene);
        Assert(again.addedFloors==0&&again.addedWalls==0&&root.GetComponentsInChildren<Collider>(true).Length==count,"Repetir nao deve duplicar colliders.");
        Directory.CreateDirectory("UserSettings/UnderdogBackups");
        File.WriteAllText("UserSettings/UnderdogBackups/CollisionChecks.md",$"PASS snapshot manual: {result.updated} caixas sincronizadas; {result.addedFloors} pisos novos; {result.addedWalls} paredes novas; {result.orphaned} orfaos. Posicoes/rotacoes/escalas dos modelos intactas. Parede antiga livre, parede nova solida, piso novo com apoio e NavMesh conectado. CharacterController atravessa linha antiga e deslocamento8m para na parede nova. Segunda execucao sem duplicar colliders.\nValidacao Edit Mode nativa, nao teste humano de dash/combate.");
        Debug.Log("PASS DungeonCollisionChecks: visual/collider, piso, NavMesh, preservacao e idempotencia.");
    }
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
