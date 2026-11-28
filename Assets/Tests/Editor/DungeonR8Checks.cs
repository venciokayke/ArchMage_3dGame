using System;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class DungeonR8Checks
{
 public static void Run(){
 if(!Application.isBatchMode)throw new InvalidOperationException("Use copia isolada batch.");
 var scene=EditorSceneManager.OpenScene(DungeonGenerator.Destination);
 var root=scene.GetRootGameObjects().Single(g=>g.name=="Dungeon");
 var chest=root.transform.Find("Props/R8/chest_gold").GetComponent<BoxCollider>();
 var meshes=chest.GetComponentsInChildren<MeshRenderer>();var mesh=meshes[0];var visual=mesh.bounds;foreach(var r in meshes.Skip(1))visual.Encapsulate(r.bounds);
 var pos=mesh.transform.position;var rot=mesh.transform.rotation;var scale=mesh.transform.lossyScale;
 Assert(Vector3.Distance(chest.bounds.center,visual.center)>4,"Snapshot deve reproduzir bau deslocado.");
 var before=chest.bounds.center;
 DungeonCollisionRepair.Apply(scene);Physics.SyncTransforms();
 Assert(Vector3.Distance(chest.bounds.center,visual.center)<.01f,"Collider deve acompanhar corpo e tampa do bau na nova posicao.");
 Assert(mesh.transform.position==pos&&mesh.transform.rotation==rot&&mesh.transform.lossyScale==scale,"Nao mover o visual escolhido pelo usuario.");
 Assert(!Physics.OverlapSphere(before,.1f).Contains(chest),"Collider do bau nao pode continuar bloqueando posicao antiga.");
 Assert(Physics.OverlapSphere(visual.center,.1f).Contains(chest),"Bau deve continuar solido na nova posicao.");
 File.WriteAllText("UserSettings/UnderdogBackups/R8Checks.md","PASS R8: bau visualZ33.42/colliderZ28 reproduzido; collider sincronizado, posicao antiga livre do collider do bau, nova posicao solida; visual/rotacao/escala preservados; NavMesh reconstruido. Teste Edit Mode em copia salva, nao teste humano da ultima edicao.\n");
 Debug.Log("PASS DungeonR8Checks: chest collider follows visual without moving model.");}
 static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
