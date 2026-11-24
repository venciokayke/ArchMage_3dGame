using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public static class MapProgressionChecks
{
    public static void ExportManualPlan()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Exportacao do snapshot usa somente a copia batch.");
        var scene=EditorSceneManager.OpenScene(DungeonGenerator.Destination);var root=scene.GetRootGameObjects().Single(g=>g.name=="Dungeon").transform;
        var floors=root.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.bounds.size.y<.3f&&
            (c.transform.IsChildOf(root.Find("Floors"))||c.transform.IsChildOf(root.Find("Corridors")))).ToArray();
        Assert(floors.Length>0,"Nenhum piso manual encontrado.");var bounds=floors[0].bounds;
        foreach(var floor in floors.Skip(1))bounds.Encapsulate(floor.bounds);
        string N(float v)=>v.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture);
        float X(float x)=>40+(x-bounds.min.x)*10;
        float Y(float z)=>85+(bounds.max.z-z)*10;
        float width=bounds.size.x*10+80,height=bounds.size.z*10+160;
        var svg=new System.Text.StringBuilder($"<svg xmlns='http://www.w3.org/2000/svg' width='{N(width)}' height='{N(height)}' viewBox='0 0 {N(width)} {N(height)}'><rect width='100%' height='100%' fill='#11151f'/><style>text{{font-family:Segoe UI,Arial;fill:#e5dac0}}</style><text x='24' y='30' font-size='19'>DUNGEON GUARNIÇÃO · EDIÇÃO MANUAL ATUAL</text><text x='24' y='56' font-size='13'>Piso: {N(bounds.size.x)} × {N(bounds.size.z)}m · projeção XZ · norte ↑</text>");
        foreach(var floor in floors)
        {var b=floor.bounds;svg.Append($"<rect x='{N(X(b.min.x))}' y='{N(Y(b.max.z))}' width='{N(b.size.x*10)}' height='{N(b.size.z*10)}' fill='#485b68' stroke='#667b87' stroke-width='.3'/>");}
        foreach(var collider in root.GetComponentsInChildren<BoxCollider>().Where(c=>c.enabled&&c.bounds.size.y>.3f))
        {var b=collider.bounds;svg.Append($"<rect x='{N(X(b.min.x))}' y='{N(Y(b.max.z))}' width='{N(b.size.x*10)}' height='{N(b.size.z*10)}' fill='#a39170' fill-opacity='.8'/>");}
        var waves=Objects<WaveManager>(scene).Single(w=>w.gameObject.activeInHierarchy);
        foreach(var point in waves.spawnPoints.Where(p=>p!=null))svg.Append($"<circle cx='{N(X(point.position.x))}' cy='{N(Y(point.position.z))}' r='1.7' fill='#69c7c0'/>");
        svg.Append($"<circle cx='{N(X(waves.jogador.transform.position.x))}' cy='{N(Y(waves.jogador.transform.position.z))}' r='5' fill='#8ccc75'/><text x='24' y='{N(height-42)}' font-size='12'>Azul: pisos salvos · bege: BoxColliders sólidos · turquesa: spawns · verde: jogador</text><text x='24' y='{N(height-22)}' font-size='12'>Snapshot documental; malhas/arcos não representados integralmente. Não é entrada do gerador.</text></svg>");
        File.WriteAllText("Docs/LevelDesign/DungeonManualSnapshot.svg",svg.ToString());
        File.WriteAllText("Docs/LevelDesign/DungeonManualSnapshot.md",$"# DungeonGuarnicao — snapshot manual aprovado\n\nMedido via Unity2022.3.62f3 sobre a cena salva após CP20/23. {floors.Length} colliders de piso ativos; envelope X{N(bounds.min.x)}…{N(bounds.max.x)}, Z{N(bounds.min.z)}…{N(bounds.max.z)}; **{N(bounds.size.x)} × {N(bounds.size.z)}m**. {waves.spawnPoints.Length} spawns candidatos existentes.\n\n[Planta aproximada atual](DungeonManualSnapshot.svg), derivada dos colliders reais sem reconstruir modelos. Azul representa AABBs dos pisos; bege somente caixas sólidas. MeshColliders de arcos/portas não são representados integralmente; a imagem não substitui bake/testes de navegação.\n\nA planta inicial DungeonPlan.json/SVG conserva intenção arquitetônica anterior, mas não inclui as ampliações e remoções manuais. Não usar esta imagem documental como gerador nem regenerar a dungeon inicial sobre as edições.\n");
        Debug.Log("PASS manual snapshot: "+bounds.size+"; "+floors.Length+" pisos, cena nao salva/modificada.");
    }
    public static void PrepareAndCheck()
    {
        if(!Application.isBatchMode)throw new InvalidOperationException("Use esta verificacao destrutiva apenas na copia batch.");
        var manual=EditorSceneManager.OpenScene(DungeonGenerator.Destination);
        var poses=Poses(manual);var camera=Objects<CinemachineVirtualCamera>(manual).Single();
        var angle=camera.transform.rotation;string lens=JsonUtility.ToJson(camera.m_Lens);
        var nav=Objects<ArenaNavigation>(manual).Single(n=>n.enabled);string navPath=AssetDatabase.GetAssetPath(nav.dados);
        var menu=File.ReadAllBytes("Assets/Scenes/MainMenu.unity");
        const string samplePath="Assets/Scenes/SampleScene.unity";
        var sample=File.Exists(samplePath)?File.ReadAllBytes(samplePath):null;
        MapProgressionSetup.Prepare();
        manual=EditorSceneManager.OpenScene(DungeonGenerator.Destination);var after=Poses(manual);
        Assert(poses.All(p=>after.TryGetValue(p.Key,out var matrix)&&matrix==p.Value),"Preparacao alterou modelos manuais.");
        camera=Objects<CinemachineVirtualCamera>(manual).Single();
        Assert(camera.transform.rotation==angle&&JsonUtility.ToJson(camera.m_Lens)==lens,"Camera manual foi alterada.");
        Assert(AssetDatabase.GetAssetPath(Objects<ArenaNavigation>(manual).Single(n=>n.enabled).dados)==navPath,"NavMesh manual foi substituido.");
        Assert(menu.SequenceEqual(File.ReadAllBytes("Assets/Scenes/MainMenu.unity")),"Menu protegido foi alterado.");
        Assert(sample==null?!File.Exists(samplePath):sample.SequenceEqual(File.ReadAllBytes(samplePath)),"SampleScene foi alterada/criada.");
        var paths=new[]{MapProgressionSetup.Tutorial,DungeonGenerator.Destination,"ProjectSettings/EditorBuildSettings.asset"};
        var files=paths.ToDictionary(p=>p,File.ReadAllBytes);
        MapProgressionSetup.Prepare();
        Assert(files.All(p=>p.Value.SequenceEqual(File.ReadAllBytes(p.Key))),"Segunda preparacao deve ser idempotente.");
        Run();
        Debug.Log("PASS Progression preparation: poses/camera/NavMesh manual preservados, menu/SampleScene byte a byte e segunda aplicacao idempotente.");
    }
    [MenuItem("Tools/Underdog/Progression/4 - Check Prepared Maps")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Salve a unica cena aberta e saia de Play antes de verificar.");
        string previous=SceneManager.GetActiveScene().path;
        var paths=new[]{MapProgressionSetup.Tutorial,DungeonGenerator.Destination,MapProgressionSetup.Courtyard};
        try
        {
            for(int i=0;i<paths.Length;i++)
            {
                var scene=EditorSceneManager.OpenScene(paths[i]);DungeonGenerator.ValidateInterface(scene);
                var waves=Objects<WaveManager>(scene).Single(w=>w.gameObject.activeInHierarchy);
                int[] totals={4,43,78};
                if(waves.Continuo)Assert(waves.Meta==new[]{15,30,50}[i]&&waves.encontro.Validar(out _),"Encontro continuo invalido.");
                else Assert(waves.ondas.Length==(i==0?1:5)&&waves.ondas.Sum(w=>w.basicos+w.rapidos+w.distantes)==totals[i],"Perfil de dificuldade por mapa incorreto.");
                if(i<2)Assert(waves.saida!=null&&waves.saida.Configurada&&waves.saida.proximaCena==paths[i+1],"Passagem/chave ausente ou destino errado.");
                else Assert(waves.saida==null,"Ultimo mapa nao deve inventar nova passagem.");
                Assert(EditorBuildSettings.scenes.Any(s=>s.path==paths[i]&&s.enabled),"Mapa fora do build.");
                Assert(!Objects<Transform>(scene).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0),"Script ausente.");
            }
            var courtyard=SceneManager.GetActiveScene();var manager=Objects<WaveManager>(courtyard).Single();
            var navigation=Objects<ArenaNavigation>(courtyard).Single(n=>n.enabled);Assert(navigation.dados!=null,"NavMesh ausente.");
            var data=NavMesh.AddNavMeshData(navigation.dados);
            try
            {
                var path=new NavMeshPath();var start=manager.jogador.transform.position;
                foreach(var room in CourtyardLayout.Read().rooms)
                    Assert(NavMesh.CalculatePath(start,room.Center,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete,"Setor desconectado: "+room.id);
                var director=Objects<DungeonSpawnDirector>(courtyard).Single();var cc=manager.jogador.GetComponent<CharacterController>();
                bool enabled=cc.enabled;cc.enabled=false;int samples=0;
                try
                {
                    foreach(var cell in DungeonLayout.Cells(CourtyardLayout.Read()).Keys)
                    {
                        var point=new Vector3(cell.x+1,.1f,cell.y+1);
                        if(!NavMesh.SamplePosition(point,out var hit,.3f,NavMesh.AllAreas))continue;
                        manager.jogador.transform.position=hit.position;director.Atualizar();
                        Assert(manager.spawnPoints.Length>0,"Sem spawn local em "+hit.position);samples++;
                    }
                }
                finally {manager.jogador.transform.position=start;cc.enabled=enabled;}
                Directory.CreateDirectory("Docs/LevelDesign");File.WriteAllText("Docs/LevelDesign/ProgressionChecks.md",$"# Validação Edit Mode\n\nUnity {Application.unityVersion}: três cenas/interfaces/saídas/build, {(manager.Continuo?"metas15/30/50 e configurações contínuas válidas":"perfis legados de ondas")}, seis setores conectados e {samples} posições navegáveis com spawn local.\n\nNão equivale a Play Mode, captura visual, teste humano de combate ou FPS.\n");
                Debug.Log("PASS MapProgressionChecks: 3 mapas, 6 setores, "+samples+" posicoes com spawn local.");
            }
            finally {data.Remove();}
        }
        finally {if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
    }
    public static void Capture()
    {
        CourtyardLayout.Export();Run();DungeonFadeChecks.Run();
        var scene=EditorSceneManager.OpenScene(MapProgressionSetup.Courtyard);
        var camera=Objects<Camera>(scene).Single(c=>c.isActiveAndEnabled);camera.GetComponent<CinemachineBrain>().enabled=false;
        var rotation=Objects<CinemachineVirtualCamera>(scene).Single().transform.rotation;
        View(camera,"CourtyardOverview",new Vector3(0,70,0),Quaternion.Euler(90,0,0),33,1500,1400);
        foreach(var pair in new[]{("CourtyardEntry",new Vector3(0,1,-18)),("CourtyardCenter",new Vector3(0,1,0)),("CourtyardRuins",new Vector3(0,1,19))})
            View(camera,pair.Item1,pair.Item2-rotation*Vector3.forward*24,rotation,9,1440,1000);
    }
    static void View(Camera camera,string name,Vector3 position,Quaternion rotation,float ortho,int width,int height)
    {
        camera.transform.SetPositionAndRotation(position,rotation);camera.orthographic=true;camera.orthographicSize=ortho;
        var target=new RenderTexture(width,height,24);var texture=new Texture2D(width,height,TextureFormat.RGB24,false);var old=RenderTexture.active;
        try
        {
            camera.targetTexture=target;camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,width,height),0,0);texture.Apply();
            Directory.CreateDirectory("Docs/LevelDesign/Captures");File.WriteAllBytes("Docs/LevelDesign/Captures/"+name+".png",texture.EncodeToPNG());
        }
        finally {camera.targetTexture=null;RenderTexture.active=old;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
    }
    static Dictionary<string,Matrix4x4> Poses(Scene scene)=>Objects<MeshRenderer>(scene).ToDictionary(r=>GlobalObjectId.GetGlobalObjectIdSlow(r).ToString(),r=>r.transform.localToWorldMatrix);
    static T[] Objects<T>(Scene scene) where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static void Assert(bool value,string message){if(!value)throw new InvalidOperationException(message);}
}
