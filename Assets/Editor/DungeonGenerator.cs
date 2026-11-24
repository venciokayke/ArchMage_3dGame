using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static class DungeonGenerator
{
    public const string Destination = "Assets/Scenes/DungeonGuarnicao.unity";
    const string Source = "Assets/Scenes/UnderdogSurvival.unity";
    static readonly string[] groups = { "Floors", "Walls", "Corridors", "Architecture", "Props", "Lighting", "SpawnPoints", "Interactables" };
    static readonly Dictionary<string, GameObject> models = new Dictionary<string, GameObject>();
    static readonly List<DungeonVisibility.Module> occluders = new List<DungeonVisibility.Module>();
    static readonly Dictionary<string, int> counts = new Dictionary<string, int>();
    static Material material;
    static Scene building;
    static Transform dungeon;
    static readonly Dictionary<string, Transform> parents = new Dictionary<string, Transform>();

    [MenuItem("Tools/Underdog/Dungeon/3 - Generate Planned Dungeon")]
    public static void Generate()
    {
        var scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || scene.path != Source || scene.isDirty || SceneManager.sceneCount != 1)
            throw new InvalidOperationException("Abra somente UnderdogSurvival salva. A origem nao sera modificada.");
        Build(scene);
    }
    public static void GenerateBatch()
    {
        bool confirmed=Environment.GetCommandLineArgs().Contains("-underdog-confirm-replace");
        if (File.Exists(Destination)&&!confirmed) throw new InvalidOperationException("Batch nao sobrescreve cenas sem -underdog-confirm-replace explicito.");
        Build(EditorSceneManager.OpenScene(Source),confirmed);
    }
    [MenuItem("Tools/Underdog/Dungeon/Repair Dungeon Interface")]
    public static void RepairInterface()
    {
        var scene=SceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || Application.unityVersion!="2022.3.62f3" ||
            scene.path!=Destination || scene.isDirty || SceneManager.sceneCount!=1)
            throw new InvalidOperationException("Saia do Play e abra somente DungeonGuarnicao salva. Nenhuma alteracao aberta sera descartada.");
        var ui=Objects<GameInterface>(scene).Single();
        if(ui.enabled&&ui.gameObject.activeInHierarchy) {ValidateInterface(scene);Debug.Log("Interface da dungeon ja esta ativa; nenhuma alteracao necessaria.");return;}
        if(!ui.enabled || !ui.gameObject.activeSelf || ui.transform.root.name!="SourceArena_Disabled" || ui.fluxo==null || ui.fluxo.menu)
            throw new InvalidOperationException("Interface nao corresponde ao caso de arquivamento; cena preservada.");
        BackupScene(scene.path);
        Undo.SetTransformParent(ui.transform,null,"Restore Dungeon Interface");
        ValidateInterface(scene);
        EditorSceneManager.MarkSceneDirty(scene);
        if(!EditorSceneManager.SaveScene(scene))throw new IOException("Falha ao salvar reparo da interface.");
        Debug.Log("PASS Dungeon interface repaired: HUD e inicio automatico restaurados; mapa/camera preservados.");
    }
    public static void RepairInterfaceBatch()
    {
        EditorSceneManager.OpenScene(Destination,OpenSceneMode.Single);
        RepairInterface();
    }
    public static void ValidateInterface(Scene scene)
    {
        var ui=Objects<GameInterface>(scene).SingleOrDefault();
        if(ui==null || !ui.enabled || !ui.gameObject.activeInHierarchy || ui.fluxo==null || !ui.fluxo.enabled || !ui.fluxo.gameObject.activeInHierarchy || ui.fluxo.menu)
            throw new InvalidOperationException("GameInterface da dungeon precisa estar ativa fora de SourceArena_Disabled para criar o HUD e iniciar a partida.");
    }
    static void BackupScene(string path)
    {
        string backup="UserSettings/UnderdogBackups/"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(backup);
        File.Copy(path,backup+"/"+Path.GetFileName(path));File.Copy(path+".meta",backup+"/"+Path.GetFileName(path)+".meta");
    }
    static void Build(Scene source,bool confirmed=false)
    {
        DungeonLayout.Export();
        BuildPlanned(source,DungeonLayout.Read(),Destination,DungeonLayout.PlanPath,"Docs/LevelDesign/DungeonBuildReport.md",WaveManager.PerfilMapa.Guarnicao,confirmed);
    }
    public static void BuildPlanned(Scene source,DungeonLayout.Plan plan,string destination,string planPath,string reportPath,WaveManager.PerfilMapa perfil,bool confirmed=false)
    {
        if (Application.unityVersion != "2022.3.62f3" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Requer Unity 2022.3.62f3 fora do Play Mode.");
        if (GraphicsSettings.currentRenderPipeline == null || !GraphicsSettings.currentRenderPipeline.GetType().Name.Contains("Universal"))
            throw new InvalidOperationException("Ative a configuracao URP existente.");
        DungeonLayout.Validate(plan);
        if (!File.Exists(Path.ChangeExtension(planPath,"svg")))
            throw new InvalidOperationException("Conclua e exporte o planejamento antes de construir.");
        bool exists = File.Exists(destination);
        if (exists && !confirmed && (Application.isBatchMode || !EditorUtility.DisplayDialog("Substituir masmorra?",
            "O destino sera copiado para UserSettings/UnderdogBackups antes da substituicao. Origem, menu e prefabs permanecem intactos.", "Backup e substituir", "Cancelar"))) return;
        if (SceneManager.GetSceneByPath(destination).isLoaded) throw new InvalidOperationException("Feche a cena de destino antes de reconstruir.");
        LoadModels(plan);
        var sourceCamera = Objects<CinemachineVirtualCamera>(source).Single();
        var cameraRotation=sourceCamera.transform.rotation;
        string cameraLens=JsonUtility.ToJson(sourceCamera.m_Lens);
        var cameraBody=sourceCamera.GetCinemachineComponent<CinemachineComponentBase>().GetType();
        string sourcePath=source.path;
        string expectedWaves = JsonUtility.ToJson(new Waves { values = WaveManager.OndasDoMapa(perfil) });
        var protectedPaths = new[] {source.path, "Assets/Scenes/MainMenu.unity", "ProjectSettings/EditorBuildSettings.asset"};
        var hashes = protectedPaths.ToDictionary(p=>p, Hash);
        string folder = NewFolder(destination);
        string temporary = AssetDatabase.GenerateUniqueAssetPath("Assets/Scenes/Dungeon_build.unity");
        try
        {
            if (!EditorSceneManager.SaveScene(source,temporary,true)) throw new IOException("Falha ao copiar origem.");
            // The original scene must not contribute colliders to overlap/capsule checks.
            building = EditorSceneManager.OpenScene(temporary,OpenSceneMode.Single);
            SceneManager.SetActiveScene(building);
            ArchiveSource();
            ValidateInterface(building);
            dungeon = Group("Dungeon",null);
            parents.Clear(); counts.Clear(); occluders.Clear();
            foreach(var group in groups) parents[group] = Group(group,dungeon);
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            string texture = AssetDatabase.FindAssets("dungeon_texture t:Texture2D").Select(AssetDatabase.GUIDToAssetPath)
                .First(p=>p.Contains("KayKit_Dungeon_Pack") && p.EndsWith("/dungeon_texture.png"));
            material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(texture));
            material.SetFloat("_Smoothness",0.08f);
            AssetDatabase.CreateAsset(material,folder+"/DungeonStone.mat");
            var cells = DungeonLayout.Cells(plan);
            Floors(plan,cells);
            Walls(plan,cells);
            foreach(var p in plan.props)
            {
                var item = Place(p.model,Parent(p.group,p.region),new Vector3(p.x,p.y,p.z),p.yaw,Vector3.one*p.scale);
                Box(item);
                if(p.group=="Architecture" || DungeonAssetCatalog.BoundsOf(item.gameObject).size.y>2) Occlusion(item);
            }
            foreach(var gate in plan.gates)
            {
                var position = new Vector3(gate.x,0,gate.z);
                if(gate.terminal)position.z += gate.z>0?0.5f:-0.5f;
                var item = Place(gate.terminal?"wall_doorway":"wall_doorway_sides",Parent(gate.terminal?"Interactables":"Architecture",gate.id),
                    position,gate.terminal?(gate.z>0?180:0):gate.yaw,gate.terminal?Vector3.one:new Vector3(1.5f,1,1));
                MeshColliders(item); Occlusion(item);
            }
            Lighting(plan);
            var waves = Objects<WaveManager>(building).Single();
            waves.saida=null;
            waves.perfilMapa=perfil;waves.AplicarPerfil();
            waves.encontro=ContinuousSurvivalSetup.ObterConfiguracao(perfil);
            if(!waves.encontro.Validar(out var error))throw new InvalidOperationException(error);
            MovePlayer(waves.jogador,plan.player);
            var camera = Objects<Camera>(building).Single(c=>c.isActiveAndEnabled);
            var nav = dungeon.gameObject.AddComponent<ArenaNavigation>();
            nav.enabled=false; nav.dados = Bake(folder); nav.enabled=true;
            // OnEnable on an ordinary component is not guaranteed in Edit Mode.
            var navInstance = NavMesh.AddNavMeshData(nav.dados);
            try
            {
                waves.spawnPoints = CreateSpawns(plan,waves.jogador.transform);
                ValidateNavigation(plan,waves);
                ValidatePassages(plan,dungeon);
            }
            finally { navInstance.Remove(); }
            var director = dungeon.gameObject.AddComponent<DungeonSpawnDirector>();
            director.partida=waves;director.pontos=waves.spawnPoints;director.cameraJogo=camera;
            var visibility = camera.GetComponent<DungeonVisibility>()??camera.gameObject.AddComponent<DungeonVisibility>();
            visibility.partida=waves;visibility.cameraJogo=camera;visibility.modulos=occluders.ToArray();
            var flow = Objects<GameFlow>(building).Single(f=>!f.menu);
            if(flow.definicao!=null)
            {
                var definition=UnityEngine.Object.Instantiate(flow.definicao);definition.cenaArena=destination;
                AssetDatabase.CreateAsset(definition,folder+"/DungeonGameDefinition.asset");flow.definicao=definition;
            }
            if (JsonUtility.ToJson(new Waves {values=waves.ondas})!=expectedWaves)throw new InvalidOperationException("Perfil de ondas incorreto no destino.");
            var copiedCamera = Objects<CinemachineVirtualCamera>(building).Single();
            // Object references acquire different scene IDs in a copy; compare actual camera settings individually.
            if(copiedCamera.transform.rotation!=cameraRotation || JsonUtility.ToJson(copiedCamera.m_Lens)!=cameraLens ||
                copiedCamera.GetCinemachineComponent<CinemachineComponentBase>().GetType()!=cameraBody)
                throw new InvalidOperationException("Configuracao da camera foi alterada.");
            if(Objects<Transform>(building).Any(t=>GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject)>0))throw new InvalidOperationException("Script ausente na copia.");
            foreach(var p in protectedPaths)if(Hash(p)!=hashes[p])throw new InvalidOperationException("Arquivo protegido alterado: "+p);
            if(exists)
            {
                BackupScene(destination);
            }
            if(!EditorSceneManager.SaveScene(building,destination))throw new IOException("Falha ao salvar nova cena.");
            AssetDatabase.SaveAssets();
            Report(plan,waves,folder,hashes,destination,planPath,reportPath);
            Debug.Log("Mapa gerado e validado: "+destination+". Origem, menu e Build Settings preservados.");
        }
        catch
        {
            EditorSceneManager.OpenScene(sourcePath,OpenSceneMode.Single);
            throw;
        }
        finally { if(AssetDatabase.LoadAssetAtPath<SceneAsset>(temporary)!=null)AssetDatabase.DeleteAsset(temporary); }
    }
    [Serializable] class Waves { public WaveManager.Onda[] values; }
    static T[] Objects<T>(Scene s) where T:Component => s.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    static string Hash(string path) { using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-",""); }
    static string NewFolder(string destination)
    {
        string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/"+Path.GetFileNameWithoutExtension(destination)+"_v1");
        AssetDatabase.CreateFolder("Assets/Generated",Path.GetFileName(path));return path;
    }
    static void LoadModels(DungeonLayout.Plan plan)
    {
        models.Clear();
        var catalog=JsonUtility.FromJson<DungeonAssetCatalog.Catalog>(File.ReadAllText("Docs/LevelDesign/KayKitCatalog.json"));
        var names=plan.props.Select(p=>p.model).Concat(new[]{"floor_tile_large","floor_tile_small","floor_tile_small_broken_A","floor_tile_small_broken_B",
            "floor_tile_small_decorated","floor_tile_big_grate","floor_dirt_large","floor_dirt_small_A","floor_wood_large_dark","floor_wood_small_dark",
            "wall","wall_half","wall_cracked","wall_corner_small","wall_doorway","wall_doorway_sides","torch_mounted"}).Distinct();
        foreach(var name in names)
        {
            var entry=catalog.entries.Single(e=>e.name==name);
            string path=AssetDatabase.GUIDToAssetPath(entry.guid);
            if(path!=entry.path)throw new InvalidOperationException("Asset mudou desde o catalogo; reexporte: "+name);
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if(model==null)throw new InvalidOperationException("Modelo ausente: "+path);
            models.Add(name,model);
        }
    }
    static Transform Group(string name,Transform parent)
    {
        var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,building);go.transform.SetParent(parent,false);return go.transform;
    }
    static Transform Parent(string group,string region)
    {
        string key=group+"/"+region;
        if(!parents.TryGetValue(key,out var parent)) { parent=Group(region,parents[group]);parents.Add(key,parent); }
        return parent;
    }
    static void ArchiveSource()
    {
        foreach(var nav in Objects<ArenaNavigation>(building))nav.enabled=false;
        var archive=Group("SourceArena_Disabled",null);
        foreach(var root in building.GetRootGameObjects())
        {
            if(root==archive.gameObject)continue;
            // GameInterface creates its Canvas in Start; it must survive before that Canvas exists.
            bool keep=root.GetComponentsInChildren<Component>(true).Any(c=>c is PlayerHp || c is WaveManager || c is Camera || c is CinemachineVirtualCameraBase ||
                c is GameFlow || c is GameInterface || c is Canvas || c is UnityEngine.EventSystems.EventSystem);
            if(!keep)root.transform.SetParent(archive,true);
        }
        archive.gameObject.SetActive(false);
    }
    static Transform Place(string name,Transform parent,Vector3 position,float yaw,Vector3 scale,bool floor=false)
    {
        var pivot=Group(name,parent);
        var model=(GameObject)PrefabUtility.InstantiatePrefab(models[name],pivot);
        model.transform.localScale=Vector3.Scale(model.transform.localScale,scale);
        var bounds=DungeonAssetCatalog.BoundsOf(model);
        model.transform.position += new Vector3(-bounds.center.x,floor?-0.05f:-bounds.min.y,-bounds.center.z);
        // Bounds were measured in world coordinates; parent may be translated only after fitting.
        pivot.position=position;pivot.rotation=Quaternion.Euler(0,yaw,0);
        foreach(var collider in model.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        foreach(var renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials=Enumerable.Repeat(material,renderer.sharedMaterials.Length).ToArray();
            GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
            PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
        }
        PrefabUtility.RecordPrefabInstancePropertyModifications(model.transform);
        counts[name]=counts.TryGetValue(name,out int n)?n+1:1;
        return pivot;
    }
    static void Box(Transform item)
    {
        var rotation=item.rotation;item.rotation=Quaternion.identity;
        var bounds=DungeonAssetCatalog.BoundsOf(item.gameObject);
        var box=item.gameObject.AddComponent<BoxCollider>();
        box.center=item.InverseTransformPoint(bounds.center);
        box.size=bounds.size;item.rotation=rotation;
    }
    static void MeshColliders(Transform item)
    {
        foreach(var filter in item.GetComponentsInChildren<MeshFilter>(true))
        { var collider=filter.gameObject.AddComponent<MeshCollider>();collider.sharedMesh=filter.sharedMesh; }
    }
    static void Occlusion(Transform item) => occluders.Add(new DungeonVisibility.Module {
        colliders=item.GetComponentsInChildren<Collider>().Where(c=>c.enabled).ToArray(),renderers=item.GetComponentsInChildren<Renderer>() });
    static void Floors(DungeonLayout.Plan p,Dictionary<Vector2Int,DungeonLayout.Region> cells)
    {
        var used=new HashSet<Vector2Int>();
        foreach(var kv in cells.OrderBy(k=>k.Key.y).ThenBy(k=>k.Key.x))
        {
            var c=kv.Key;if(used.Contains(c))continue;
            var r=kv.Value;
            bool large=c.x%4==0&&c.y%4==0&&new[]{c+Vector2Int.right*2,c+Vector2Int.up*2,c+Vector2Int.one*2}
                .All(v=>cells.TryGetValue(v,out var owner)&&owner==r&&!used.Contains(v));
            int size=large?4:2;int pattern=Mathf.Abs(c.x/2*17+c.y/2*31);
            bool border=DungeonLayout.Directions.Any(d=>!cells.ContainsKey(c+d*2));
            string name=large?"floor_tile_large":"floor_tile_small";
            if(r.theme=="store"&&!border)name=large?"floor_wood_large_dark":"floor_wood_small_dark";
            if(r.theme=="ritual" && (c.x==26 || c.y==14))name=large?"floor_dirt_large":"floor_dirt_small_A";
            if(large&&r.theme=="hall"&&c.x>=-4&&c.x<4&&c.y>=-4&&c.y<4)name="floor_tile_big_grate";
            if(!large&&(r.theme=="crypt"||border&&pattern%3==0))name=pattern%2==0?"floor_tile_small_broken_A":"floor_tile_small_broken_B";
            if(!large&&r.theme=="crypt"&&border&&pattern%5==0)name="floor_tile_small_decorated";
            var tile=Place(name,Parent(r.theme=="corridor"?"Corridors":"Floors",r.id),new Vector3(c.x+size/2f,0,c.y+size/2f),(pattern%4)*90,Vector3.one,true);
            var box=tile.gameObject.AddComponent<BoxCollider>();box.center=Vector3.down*0.075f;box.size=new Vector3(size,0.15f,size);
            for(int x=0;x<size;x+=2)for(int z=0;z<size;z+=2)used.Add(c+new Vector2Int(x,z));
        }
    }
    static void Walls(DungeonLayout.Plan plan,Dictionary<Vector2Int,DungeonLayout.Region> cells)
    {
        var done=new HashSet<string>();
        foreach(var kv in cells.OrderBy(k=>k.Key.y).ThenBy(k=>k.Key.x))
        for(int d=0;d<4;d++)
        {
            var c=kv.Key;var normal=DungeonLayout.Directions[d];
            if(cells.ContainsKey(c+normal*2))continue;
            string key=c+":"+d;if(done.Contains(key))continue;
            var center=new Vector3(c.x+1,0,c.y+1)+new Vector3(normal.x,0,normal.y)*1.5f;
            if(plan.gates.Any(g=>g.terminal&&Mathf.Abs(center.x-g.x)<2&&Mathf.Abs(center.z-g.z)<1))continue;
            var tangent=normal.x!=0?Vector2Int.up:Vector2Int.right;
            var next=c+tangent*2;
            bool pair=cells.TryGetValue(next,out var owner)&&owner==kv.Value&&!cells.ContainsKey(next+normal*2)&&!done.Contains(next+":"+d);
            if(pair && plan.gates.Any(g=>g.terminal&&Mathf.Abs(center.x+tangent.x*2-g.x)<2&&Mathf.Abs(center.z+tangent.y*2-g.z)<1))pair=false;
            if(pair) { center+=new Vector3(tangent.x,0,tangent.y);done.Add(next+":"+d); }
            done.Add(key);
            string name=pair?(Mathf.Abs(c.x+c.y)%3==0?"wall_cracked":"wall"):"wall_half";
            var wall=Place(name,Parent("Walls",kv.Value.id),center,normal.x!=0?90:0,Vector3.one);Box(wall);Occlusion(wall);
        }
        foreach(var kv in cells)
        for(int d=0;d<4;d++)
        {
            var a=DungeonLayout.Directions[d];var b=DungeonLayout.Directions[(d+1)%4];
            if(cells.ContainsKey(kv.Key+a*2)||cells.ContainsKey(kv.Key+b*2))continue;
            var center=new Vector3(kv.Key.x+1,0,kv.Key.y+1)+new Vector3(a.x+b.x,0,a.y+b.y)*1.5f;
            var corner=Place("wall_corner_small",Parent("Walls",kv.Value.id),center,-d*90,Vector3.one);MeshColliders(corner);Occlusion(corner);
        }
    }
    static void MovePlayer(PlayerHp player,Vector3 position)
    {
        var cc=player.GetComponent<CharacterController>();bool on=cc!=null&&cc.enabled;
        if(cc!=null)cc.enabled=false;player.transform.position=position;if(cc!=null)cc.enabled=on;
    }
    static void Lighting(DungeonLayout.Plan plan)
    {
        var key=Group("Soft moonlight",parents["Lighting"]).gameObject.AddComponent<Light>();
        key.type=LightType.Directional;key.color=new Color(0.7f,0.79f,1);key.intensity=0.8f;key.shadows=LightShadows.Soft;
        key.transform.rotation=Quaternion.Euler(48,-28,0);
        RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=new Color(0.3f,0.34f,0.43f);
        RenderSettings.ambientEquatorColor=new Color(0.2f,0.23f,0.29f);RenderSettings.ambientGroundColor=new Color(0.12f,0.105f,0.09f);
        RenderSettings.skybox=null;RenderSettings.fog=false;
        foreach(var r in plan.rooms)
        {
            for(int i=0;i<2;i++)
            {
                var desired=new Vector3(r.x+(i==0?0:r.width),0,r.z+r.depth/2f);
                var walls=Parent("Walls",r.id).GetComponentsInChildren<BoxCollider>();
                if(walls.Length>0)Torch(walls.OrderBy(w=>Vector3.SqrMagnitude(w.transform.position-desired)).First().transform,r);
            }
            if(r.theme=="ritual")
            {
                var pool=Group("Arcane glow",Parent("Lighting",r.id)).gameObject.AddComponent<Light>();
                pool.transform.position=r.Center+Vector3.up*3;pool.range=8;pool.intensity=2.8f;pool.color=new Color(.42f,.46f,1);
                var dust=Group("Ritual dust",Parent("Lighting",r.id));dust.position=r.Center+Vector3.up*1.5f;
                var ps=dust.gameObject.AddComponent<ParticleSystem>();var main=ps.main;main.startColor=new Color(.5f,.55f,1,.25f);main.startSize=.05f;main.startLifetime=4;main.startSpeed=.07f;main.maxParticles=35;
                var emission=ps.emission;emission.rateOverTime=5;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(8,2,8);
                ps.GetComponent<ParticleSystemRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Generated/GameInterface_20261121_230407/SwordTrail.mat");
            }
        }
        foreach(var r in plan.corridors.Where(r=>Mathf.Max(r.width,r.depth)>=10))
        {
            var wall=parents["Walls"].GetComponentsInChildren<BoxCollider>().OrderBy(w=>Vector3.SqrMagnitude(w.transform.position-r.Center)).First();
            if(Vector3.Distance(wall.transform.position,r.Center)<6)Torch(wall.transform,r);
        }
        foreach(var gate in plan.gates.Where(g=>g.terminal))
        {
            var glow=Group("Door light",Parent("Lighting",gate.id));glow.position=new Vector3(gate.x,2.5f,gate.z+(gate.z>0?-1:1));
            var light=glow.gameObject.AddComponent<Light>();light.range=7;light.intensity=3;light.color=new Color(1,.78f,.45f);
        }
    }
    static void Torch(Transform wall,DungeonLayout.Region r)
    {
        Vector3 normal=wall.forward;
        if(Vector3.Dot(normal,r.Center-wall.position)<0)normal=-normal;
        var torch=Place("torch_mounted",Parent("Lighting",r.id),wall.position+normal*.65f+Vector3.up*2.1f,
            Quaternion.LookRotation(normal).eulerAngles.y,Vector3.one*.8f);
        var light=Group("Warm/cold pool",torch).gameObject.AddComponent<Light>();
        light.type=LightType.Point;light.range=r.theme=="corridor"?7:10;light.intensity=r.theme=="crypt"?1.5f:2.3f;light.shadows=LightShadows.None;
        light.color=r.theme=="ritual"?new Color(.48f,.5f,1):new Color(1,.64f,.3f);
    }
    static NavMeshData Bake(string folder)
    {
        return BakeNavigation(dungeon,folder);
    }
    public static NavMeshData BakeNavigation(Transform root,string folder)
    {
        Physics.SyncTransforms();var sources=new List<NavMeshBuildSource>();
        var marks=new[]{"Walls","Architecture","Props","Interactables"}.Select(root.Find).Where(t=>t!=null)
            .Select(t=>new NavMeshBuildMarkup{root=t,overrideArea=true,area=1}).ToList();
        NavMeshBuilder.CollectSources(root,~0,NavMeshCollectGeometry.PhysicsColliders,0,marks,sources);
        var settings=NavMesh.GetSettingsByIndex(0);settings.agentRadius=.45f;settings.agentHeight=2;settings.agentClimb=.3f;settings.agentSlope=45;
        settings.overrideVoxelSize=true;settings.voxelSize=.1f;
        var colliders=root.GetComponentsInChildren<Collider>().Where(c=>c.enabled&&!c.isTrigger).ToArray();
        if(colliders.Length==0)throw new InvalidOperationException("Dungeon sem colliders para assar.");
        var bounds=colliders[0].bounds;foreach(var c in colliders.Skip(1))bounds.Encapsulate(c.bounds);bounds.Expand(new Vector3(4,8,4));
        var data=NavMeshBuilder.BuildNavMeshData(settings,sources,bounds,Vector3.zero,Quaternion.identity);
        if(data==null)throw new InvalidOperationException("Bake falhou.");
        AssetDatabase.CreateAsset(data,folder+"/DungeonNavigation.asset");return data;
    }
    static Transform[] CreateSpawns(DungeonLayout.Plan plan,Transform player)
    {
        var points=new List<Transform>();
        foreach(var point in DungeonLayout.Spawns(plan))
        {
            if(!NavMesh.SamplePosition(point,out var hit,.5f,NavMesh.AllAreas)||!Free(hit.position))continue;
            var t=Group("EnemySpawn_"+points.Count.ToString("D3"),Parent("SpawnPoints",DungeonLayout.Cells(plan)
                [new Vector2Int(Mathf.FloorToInt(point.x/2)*2,Mathf.FloorToInt(point.z/2)*2)].id));
            t.position=hit.position+Vector3.up*.06f;points.Add(t);
        }
        var spawn=Group("PlayerSpawn",parents["SpawnPoints"]);spawn.position=plan.player;
        return points.ToArray();
    }
    static bool Free(Vector3 p) => !Physics.CheckCapsule(p+Vector3.up*.5f,p+Vector3.up*1.5f,.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
    public static void ValidatePassages(DungeonLayout.Plan plan,Transform root)
    {
        foreach(var gate in plan.gates.Where(g=>!g.terminal))
        {
            var direction=Quaternion.Euler(0,gate.yaw,0)*Vector3.forward;
            var center=new Vector3(gate.x,0,gate.z);
            var a=center-direction*1.5f;var b=center+direction*1.5f;
            if(!NavMesh.SamplePosition(a,out var from,.6f,NavMesh.AllAreas)||!NavMesh.SamplePosition(b,out var to,.6f,NavMesh.AllAreas)||
                NavMesh.Raycast(from.position,to.position,out _,NavMesh.AllAreas))throw new InvalidOperationException("Portal sem passagem direta no NavMesh: "+gate.id);
            var obstruction=Physics.CapsuleCastAll(a+Vector3.up*.5f,a+Vector3.up*1.5f,.4f,direction,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                .FirstOrDefault(h=>h.collider.GetComponentInParent<PlayerHp>()==null);
            if(obstruction.collider!=null)
                throw new InvalidOperationException("Portal bloqueado: "+gate.id+" por "+AnimationUtility.CalculateTransformPath(obstruction.collider.transform,root));
        }
    }
    static void ValidateNavigation(DungeonLayout.Plan plan,WaveManager waves)
    {
        if(waves.spawnPoints.Length<20)throw new InvalidOperationException("Poucos spawns navegaveis.");
        if(!NavMesh.SamplePosition(waves.jogador.transform.position,out var origin,1,NavMesh.AllAreas))throw new InvalidOperationException("Jogador fora do NavMesh.");
        var path=new NavMeshPath();
        foreach(var destination in plan.rooms.Select(r=>r.Center).Concat(waves.spawnPoints.Select(t=>t.position)))
        {
            if(!NavMesh.SamplePosition(destination,out var hit,2,NavMesh.AllAreas)||!NavMesh.CalculatePath(origin.position,hit.position,NavMesh.AllAreas,path)||path.status!=NavMeshPathStatus.PathComplete)
                throw new InvalidOperationException("Ponto desconectado no bake: "+destination);
        }
    }
    static void Report(DungeonLayout.Plan plan,WaveManager waves,string folder,Dictionary<string,string> hashes,string destination,string planPath,string reportPath)
    {
        var b=new StringBuilder("# Relatório da masmorra\n\n");
        b.AppendLine("Unity "+Application.unityVersion+"; planta SHA256 `"+Hash(planPath)+"`; cena `"+destination+"`; assets `"+folder+"`.\n");
        b.AppendLine($"{plan.rooms.Length} salas; {DungeonLayout.Cells(plan).Count} células conectadas; {waves.spawnPoints.Length} spawns aprovados; {occluders.Count} módulos de ocultação. NavMesh Humanoid: raio0.45, altura2, voxel0.1, degrau0.3. Perfil{waves.perfilMapa}: "+(waves.Continuo?$"meta{waves.Meta}, limite final{waves.encontro.maxFinal}, combate contínuo.\n":$"{waves.ondas.Length} ondas/{waves.ondas.Sum(w=>w.basicos+w.rapidos+w.distantes)} inimigos.\n"));
        b.AppendLine("| Modelo real | Instâncias |\n|---|---|");foreach(var pair in counts.OrderBy(k=>k.Key))b.AppendLine($"| `{pair.Key}` | {pair.Value} |");
        b.AppendLine("\n## Spawns aprovados\n");foreach(var t in waves.spawnPoints)b.AppendLine("- "+t.parent.name+"/"+t.name+": "+t.position);
        b.AppendLine("\n## Arquivos protegidos (SHA256 inalterado)\n");foreach(var h in hashes)b.AppendLine("- `"+h.Key+"`: `"+h.Value+"`");
        b.AppendLine("\nValidado automaticamente: união de células, caminho completo de todas as salas e spawns, zero scripts ausentes, configuração do encontro e câmera preservada. Pendente: avaliação visual, colisões em movimento, combate e desempenho humano no Play Mode.");
        File.WriteAllText(reportPath,b.ToString());
    }
}
