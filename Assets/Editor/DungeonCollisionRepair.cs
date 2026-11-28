using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class DungeonCollisionRepair
{
    public class Result { public int updated, addedFloors, addedWalls, orphaned; public string navigation; }

    [MenuItem("Tools/Underdog/Dungeon/Sync Colliders and Rebuild Navigation")]
    public static void Run()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || Application.unityVersion!="2022.3.62f3" ||
            scene.path!=DungeonGenerator.Destination || scene.isDirty || SceneManager.sceneCount!=1)
            throw new InvalidOperationException("Salve suas edicoes e mantenha somente DungeonGuarnicao aberta, fora do Play. Nenhuma edicao sera descartada.");
        string backup="UserSettings/UnderdogBackups/Collision_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");
        Directory.CreateDirectory(backup);File.Copy(scene.path,backup+"/DungeonGuarnicao.unity");File.Copy(scene.path+".meta",backup+"/DungeonGuarnicao.unity.meta");
        var result=Apply(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Falha ao salvar; backup em "+backup);
        AssetDatabase.SaveAssets();
        Debug.Log($"PASS colisao/nav: {result.updated} caixas sincronizadas; {result.addedFloors} pisos novos com collider; {result.addedWalls} paredes novas com collider; {result.orphaned} caixas sem visual desativadas. NavMesh novo: {result.navigation}. Modelos nao foram movidos. Backup: {backup}");
    }
    public static void RunBatch() { EditorSceneManager.OpenScene(DungeonGenerator.Destination);Run(); }

    public static Result Apply(Scene scene)
    {
        var root=scene.GetRootGameObjects().Single(g=>g.name=="Dungeon").transform;
        var models=root.GetComponentsInChildren<Transform>().Where(t=>ModelPath(t)!=null).ToArray();
        var boxes=root.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&!c.isTrigger&&InScope(c.transform,root,true)).ToArray();
        var known=new HashSet<string>(JsonUtility.FromJson<DungeonAssetCatalog.Catalog>(File.ReadAllText("Docs/LevelDesign/KayKitCatalog.json")).entries.Select(e=>e.name));
        var covered=new HashSet<Transform>();var result=new Result();
        Undo.IncrementCurrentGroup();int undo=Undo.GetCurrentGroup();Undo.SetCurrentGroupName("Sync Dungeon Collision and Navigation");
        try
        {
            foreach(var box in boxes)
            {
                // A module can contain several manually duplicated FBXs; its old box belongs only to the first one.
                var model=models.FirstOrDefault(m=>m.GetComponentInParent<BoxCollider>()==box);
                if(model==null)
                {
                    string name=box.name.Replace("_Module","");int suffix=name.IndexOf(" (");if(suffix>=0)name=name.Substring(0,suffix);
                    if(box.GetComponentsInChildren<MeshRenderer>(true).Length==0&&known.Contains(name))
                    {Undo.RecordObject(box,"Disable orphan collider");box.enabled=false;result.orphaned++;}
                    continue;
                }
                if(!InScope(box.transform,root))
                {
                    var visuals=OwnRenderers(model);if(visuals.Length==0)continue;
                    var visualBounds=visuals[0].bounds;foreach(var r in visuals.Skip(1))visualBounds.Encapsulate(r.bounds);
                    // Preserve existing prop shapes unless the visual was actually displaced from its box.
                    if(Vector3.Distance(box.bounds.center,visualBounds.center)<=.1f)continue;
                }
                covered.Add(model);
                if(Fit(box,model))result.updated++;
            }
            var visibility=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<DungeonVisibility>()).Single();
            var modules=visibility.modulos.ToList();
            foreach(var model in models.Where(t=>InScope(t,root)&&!covered.Contains(t)))
            {
                if(model.GetComponentsInChildren<Collider>().Any(c=>c.enabled&&PrefabUtility.GetNearestPrefabInstanceRoot(c.gameObject)==model.gameObject))continue;
                if(!IsFloor(model)&&!ModelName(model).StartsWith("wall"))continue;
                var renderers=OwnRenderers(model);if(renderers.Length==0)continue;
                string name=ModelName(model);
                if(!IsFloor(model)&&(name.Contains("doorway")||name.Contains("arched")||name.Contains("corner")||name.Contains("gated")||name.Contains("window")))
                {
                    foreach(var filter in model.GetComponentsInChildren<MeshFilter>().Where(f=>PrefabUtility.GetNearestPrefabInstanceRoot(f.gameObject)==model.gameObject))
                    {var mesh=Undo.AddComponent<MeshCollider>(filter.gameObject);mesh.sharedMesh=filter.sharedMesh;}
                }
                else {var box=Undo.AddComponent<BoxCollider>(model.gameObject);Fit(box,model);}
                if(IsFloor(model))result.addedFloors++;
                else
                {
                    result.addedWalls++;
                    modules.Add(new DungeonVisibility.Module {colliders=model.GetComponentsInChildren<Collider>().Where(c=>c.enabled).ToArray(),renderers=renderers});
                }
            }
            Undo.RecordObject(visibility,"Update new wall visibility");visibility.modulos=modules.ToArray();
            Physics.SyncTransforms();
            string folder=AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/DungeonManualNavigation");
            AssetDatabase.CreateFolder("Assets/Generated",Path.GetFileName(folder));
            var data=DungeonGenerator.BakeNavigation(root,folder);result.navigation=AssetDatabase.GetAssetPath(data);
            var instance=NavMesh.AddNavMeshData(data);
            try
            {
                var player=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<WaveManager>()).Single().jogador;
                if(!NavMesh.SamplePosition(player.transform.position,out _,1,NavMesh.AllAreas))throw new InvalidOperationException("Jogador fora do novo NavMesh; conferir piso antes de salvar.");
            }
            finally {instance.Remove();}
            var navigation=root.GetComponent<ArenaNavigation>();Undo.RecordObject(navigation,"Update dungeon NavMesh");navigation.dados=data;
            EditorSceneManager.MarkSceneDirty(scene);Undo.CollapseUndoOperations(undo);return result;
        }
        catch {Undo.RevertAllDownToGroup(undo);throw;}
    }
    static bool InScope(Transform t,Transform root,bool includeRemovedProps=false)
    {
        while(t.parent!=null&&t.parent!=root)t=t.parent;
        return t.parent==root&&(t.name=="Walls"||t.name=="Floors"||t.name=="Corridors"||includeRemovedProps&&(t.name=="Props"||t.name=="Architecture"));
    }
    static string ModelPath(Transform t)
    {
        if(PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject)!=t.gameObject)return null;
        string path=PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject);
        return path.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)?path:null;
    }
    static string ModelName(Transform model)=>Path.GetFileNameWithoutExtension(ModelPath(model));
    static bool IsFloor(Transform model)=>ModelName(model).StartsWith("floor");
    static MeshRenderer[] OwnRenderers(Transform model)=>model.GetComponentsInChildren<MeshRenderer>()
        .Where(r=>PrefabUtility.GetNearestPrefabInstanceRoot(r.gameObject)==model.gameObject).ToArray();
    static bool Fit(BoxCollider box,Transform model)
    {
        var renderers=OwnRenderers(model);if(renderers.Length==0)return false;
        var bounds=renderers[0].bounds;foreach(var r in renderers.Skip(1))bounds.Encapsulate(r.bounds);
        if(IsFloor(model))
        {
            // KayKit floor tiles share the nominal +0.05 plane, including grates and raised decorations.
            var source=PrefabUtility.GetCorrespondingObjectFromOriginalSource(model.gameObject);
            float scale=Mathf.Abs(model.lossyScale.y/source.transform.lossyScale.y);float height=.15f*scale;
            bounds.center=new Vector3(bounds.center.x,model.position.y+.05f*scale-height/2,bounds.center.z);
            bounds.size=new Vector3(bounds.size.x,height,bounds.size.z);
        }
        var local=new Bounds(box.transform.InverseTransformPoint(bounds.min),Vector3.zero);
        for(int i=0;i<8;i++)local.Encapsulate(box.transform.InverseTransformPoint(bounds.center+Vector3.Scale(bounds.extents,
            new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1))));
        if((box.center-local.center).sqrMagnitude<.000001f&&(box.size-local.size).sqrMagnitude<.000001f)return false;
        Undo.RecordObject(box,"Match visible module collider");box.center=local.center;box.size=local.size;
        if(PrefabUtility.IsPartOfPrefabInstance(box))PrefabUtility.RecordPrefabInstancePropertyModifications(box);return true;
    }
}
