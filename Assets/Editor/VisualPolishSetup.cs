using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class VisualPolishSetup
{
    [MenuItem("Tools/Underdog/Polish Interface and Warrior")]
    public static void Prepare()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Pare o Play Mode.");
        var scene=SceneManager.GetActiveScene();
        var flow=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GameFlow>(true)).FirstOrDefault(f=>!f.menu);
        if(flow==null||flow.definicao==null||scene.isDirty)throw new InvalidOperationException("Abra e salve a arena preparada antes de aplicar o polimento.");
        string menu=flow.definicao.cenaMenu;
        if(!File.Exists(menu))throw new InvalidOperationException("Menu referenciado ausente.");
        if(SceneManager.GetSceneByPath(menu).IsValid())throw new InvalidOperationException("Feche a cena do menu antes de preparar a arena.");
        if(!EditorUtility.DisplayDialog("Polimento visual e Guerreiro","Criar backups e ajustar:\n"+scene.path+"\n"+menu+"\n\nCopia o prefab/Controller do Guerreiro e GameDefinition; preserva os anteriores. Camera de gameplay e ondas mantidas.","Criar backups e aplicar","Cancelar"))return;
        string folder=NewFolder();
        if(!AssetDatabase.CopyAsset(scene.path,folder+"/ArenaBefore.unity")||!AssetDatabase.CopyAsset(menu,folder+"/MenuBefore.unity"))throw new IOException("Backup de cena falhou.");
        try{Apply(flow,folder);Debug.Log("Polimento aplicado com backups: "+folder);}
        catch
        {
            File.Copy(folder+"/ArenaBefore.unity",scene.path,true);File.Copy(folder+"/MenuBefore.unity",menu,true);
            AssetDatabase.ImportAsset(scene.path,ImportAssetOptions.ForceUpdate);AssetDatabase.ImportAsset(menu,ImportAssetOptions.ForceUpdate);EditorSceneManager.OpenScene(scene.path);throw;
        }
    }
    public static string NewFolder()
    {
        string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/VisualPolish_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        AssetDatabase.CreateFolder("Assets/Generated",Path.GetFileName(path));return path;
    }
    public static void Apply(GameFlow flow,string folder)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||flow==null||flow.definicao==null)throw new InvalidOperationException("Fluxo invalido.");
        var original=flow.gameObject.scene;var source=flow.definicao;
        var definition=UnityEngine.Object.Instantiate(source);AssetDatabase.CreateAsset(definition,folder+"/GameDefinition.asset");
        var logoImporter=AssetImporter.GetAtPath("Assets/UI/Branding/Underdog3D_Logo.png") as TextureImporter;
        if(logoImporter==null)throw new InvalidOperationException("Copia PNG da logo ausente; importe Underdog3D_Logo.png.");
        if(logoImporter.textureType!=TextureImporterType.Sprite||logoImporter.maxTextureSize<2048)
        {logoImporter.textureType=TextureImporterType.Sprite;logoImporter.spriteImportMode=SpriteImportMode.Single;logoImporter.alphaIsTransparency=true;logoImporter.maxTextureSize=4096;logoImporter.SaveAndReimport();}
        definition.logo=AssetDatabase.LoadAssetAtPath<Sprite>(logoImporter.assetPath);
        string prefabPath=folder+"/Warrior.prefab";
        if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source.guerreiro.gameObject),prefabPath))throw new IOException("Falha ao copiar Guerreiro.");
        var root=PrefabUtility.LoadPrefabContents(prefabPath);
        try
        {
            var life=root.GetComponent<Vida>();
            var hp=new SerializedObject(root.GetComponent<PlayerHp>());
            if(Mathf.Approximately(life.vidaMaxima,150)&&hp.FindProperty("vidaMaxima").intValue==150)
            {
                life.vidaMaxima=175;hp.FindProperty("vidaMaxima").intValue=175;hp.ApplyModifiedPropertiesWithoutUndo();
            }
            if(Mathf.Approximately(life.reducaoDano,0.1f))life.reducaoDano=0.2f;
            var melee=root.GetComponent<PlayerMelee>();
            var skin=root.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(s=>s.rootBone!=null&&s.rootBone!=root.transform);
            if(skin==null)throw new InvalidOperationException("Pivo visual do rig nao encontrado.");
            melee.pivoVisual=skin.rootBone;
            string controllerPath=folder+"/Warrior.controller";
            var animator=root.GetComponent<Animator>();
            if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(animator.runtimeAnimatorController),controllerPath))throw new IOException("Falha ao copiar Controller.");
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);animator.runtimeAnimatorController=controller;
            var circular=controller.layers.First(l=>l.name=="Upper Body").stateMachine.states.Single(s=>s.state.name=="Circular").state;
            var clip=UnityEngine.Object.Instantiate((AnimationClip)circular.motion);clip.name="WarriorCircularSweep";
            AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{functionName="LancarMagia",time=clip.length*0.45f}});
            AssetDatabase.CreateAsset(clip,folder+"/WarriorCircularSweep.anim");circular.motion=clip;circular.speed=clip.length/Mathf.Max(0.1f,melee.duracaoGiro);EditorUtility.SetDirty(controller);
            root.GetComponent<PlayerCombat>().explosao.efeito=Sweep(folder);
            PrefabUtility.SaveAsPrefabAsset(root,prefabPath);
        }
        finally{PrefabUtility.UnloadPrefabContents(root);}
        definition.guerreiro=AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath).GetComponent<PlayerHp>();
        var menu=EditorSceneManager.OpenScene(definition.cenaMenu,OpenSceneMode.Additive);
        try
        {
            var roots=menu.GetRootGameObjects();
            var camera=roots.SelectMany(g=>g.GetComponentsInChildren<Camera>(true)).Single(c=>c.CompareTag("MainCamera"));
            camera.transform.position=new Vector3(0.7f,1.35f,-9);camera.transform.rotation=Quaternion.identity;camera.orthographic=true;camera.orthographicSize=1.85f;
            var motion=camera.GetComponent<MenuCameraMotion>();if(motion!=null){motion.deslocamento=new Vector2(0.10f,0.045f);motion.rotacao=new Vector2(0.35f,0.6f);}
            foreach(var model in roots.Where(g=>g.name.StartsWith("Preview ")))
            {model.transform.position=new Vector3(model.name.Contains("Warrior")?2.75f:1.0f,0,0);model.transform.rotation=Quaternion.Euler(0,180,0);}
            var fillRoot=roots.FirstOrDefault(g=>g.name=="Portrait Fill")??new GameObject("Portrait Fill");
            if(fillRoot.scene!=menu)SceneManager.MoveGameObjectToScene(fillRoot,menu);fillRoot.transform.position=new Vector3(1.8f,1.7f,-3.5f);
            var fill=fillRoot.GetComponent<Light>();if(fill==null)fill=fillRoot.AddComponent<Light>();fill.type=LightType.Point;fill.color=new Color(1,0.88f,0.73f);fill.intensity=8;fill.range=10;fill.shadows=LightShadows.None;
            foreach(var floor in roots.Where(g=>g.name.IndexOf("floor",StringComparison.OrdinalIgnoreCase)>=0))floor.SetActive(false);
            foreach(var wall in roots.Where(g=>g.name.IndexOf("wall",StringComparison.OrdinalIgnoreCase)>=0))
            {var p=wall.transform.position;wall.transform.position=new Vector3(p.x,p.y,1.4f);wall.transform.localScale=new Vector3(wall.transform.localScale.x,Mathf.Max(2,wall.transform.localScale.y),wall.transform.localScale.z);}
            foreach(var menuFlow in roots.SelectMany(g=>g.GetComponentsInChildren<GameFlow>(true)))menuFlow.definicao=definition;
            EditorSceneManager.MarkSceneDirty(menu);if(!EditorSceneManager.SaveScene(menu))throw new IOException("Falha ao salvar menu.");
        }
        finally{EditorSceneManager.CloseScene(menu,true);SceneManager.SetActiveScene(original);}
        flow.definicao=definition;EditorUtility.SetDirty(flow);EditorUtility.SetDirty(definition);AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(original);if(!EditorSceneManager.SaveScene(original))throw new IOException("Falha ao salvar arena.");
    }
    static GameObject Sweep(string folder)
    {
        var mesh=new Mesh{name="Sword sweep"};var vertices=new Vector3[66];var triangles=new int[192];
        for(int i=0;i<=32;i++)
        {float t=i/32f,angle=t*Mathf.PI*1.25f;var dir=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));vertices[i*2]=dir*(1-0.09f*Mathf.Sin(t*Mathf.PI));vertices[i*2+1]=dir;}
        for(int i=0;i<32;i++){int j=i*6,v=i*2;triangles[j]=v;triangles[j+1]=v+1;triangles[j+2]=v+2;triangles[j+3]=v+1;triangles[j+4]=v+3;triangles[j+5]=v+2;}
        mesh.vertices=vertices;mesh.triangles=triangles;mesh.RecalculateNormals();AssetDatabase.CreateAsset(mesh,folder+"/SwordSweep.asset");
        var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.SetColor("_BaseColor",new Color(0.95f,0.79f,0.42f,0.6f));material.SetFloat("_Surface",1);material.SetFloat("_ZWrite",0);material.SetFloat("_Cull",0);
        material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.renderQueue=3000;AssetDatabase.CreateAsset(material,folder+"/SwordSweep.mat");
        var effect=new GameObject("SwordSweep",typeof(MeshFilter),typeof(MeshRenderer),typeof(MeleeSweepEffect));
        try{effect.GetComponent<MeshFilter>().sharedMesh=mesh;effect.GetComponent<MeshRenderer>().sharedMaterial=material;return PrefabUtility.SaveAsPrefabAsset(effect,folder+"/SwordSweep.prefab");}
        finally{UnityEngine.Object.DestroyImmediate(effect);}
    }
}
