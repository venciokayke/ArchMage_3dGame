using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HealingSetup
{
    public const string Folder="Assets/Generated/HealingFeedback";
    public const string HeartPath=GameplayAssets.Folder+"/HealthHeart.prefab";
    public const string FeedbackPath=Folder+"/HealingCollect.prefab";
    public static void PrepareBatch()
    {
        if(!Application.isBatchMode||!Environment.GetCommandLineArgs().Contains("-underdog-confirm-healing"))throw new InvalidOperationException("Batch requer confirmacao explicita.");
        EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);Prepare();
    }
    static void ValidarEditor()
    {
        if(Application.unityVersion!="2022.3.62f3"||EditorApplication.isPlayingOrWillChangePlaymode||SceneManager.sceneCount!=1||SceneManager.GetActiveScene().isDirty||string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
            throw new InvalidOperationException("Saia de Play e salve a unica cena aberta. Requer Unity2022.3.62f3.");
        var stage=PrefabStageUtility.GetCurrentPrefabStage();
        if(stage!=null)throw new InvalidOperationException("Feche o Prefab Mode antes de preparar.");
    }
    static string Backup(params string[] paths)
    {
        string folder="UserSettings/UnderdogBackups/Healing_"+DateTime.Now.ToString("yyyyMMdd_HHmmss_fff");Directory.CreateDirectory(folder);
        foreach(string path in paths.Distinct())
            if(File.Exists(path)){string target=folder+"/"+path;Directory.CreateDirectory(Path.GetDirectoryName(target));File.Copy(path,target);if(File.Exists(path+".meta"))File.Copy(path+".meta",target+".meta");}
        return folder;
    }
    [MenuItem("Tools/Underdog/Gameplay/Prepare Healing Feedback and Prefabs")]
    public static void Prepare()
    {
        ValidarEditor();
        if(Application.isBatchMode)
        {if(!Environment.GetCommandLineArgs().Contains("-underdog-confirm-healing"))throw new InvalidOperationException("Batch requer -underdog-confirm-healing.");}
        else if(!EditorUtility.DisplayDialog("Preparar drops e feedback de cura?","Criar backups, melhorar o prefab de coracao e conectar as tres cenas. Preserva chances configuradas, progressao, inimigos e seu Warrior. Cria prefab de coleta com texto/particulas. Nao altera mapas/camera/assets KayKit.","Backup e preparar","Cancelar"))return;
        string previous=SceneManager.GetActiveScene().path;
        string backup=Backup(GameplayBalanceSetup.Scenes.Concat(new[]{HeartPath}).ToArray());
        try
        {
            foreach(string path in GameplayBalanceSetup.Scenes)
            {
                var check=EditorSceneManager.OpenScene(path);var w=Objects<WaveManager>(check).Single();
                foreach(var ai in new[]{w.basico,w.rapido,w.distante})
                    if(ai==null||!PrefabUtility.IsPartOfPrefabAsset(ai))throw new InvalidOperationException("Inimigo sem prefab de gameplay: "+path);
            }
            var tutorial=EditorSceneManager.OpenScene(MapProgressionSetup.Tutorial);var flow=Objects<GameFlow>(tutorial).Single();
            var heart=CreateAssets(flow.definicao.mago.GetComponent<PlayerCombat>());
            var report=new System.Text.StringBuilder("# Prefabs de gameplay e cura\n\nUnity "+Application.unityVersion+". Referencias reais via AssetDatabase.\n");
            foreach(string path in GameplayBalanceSetup.Scenes)
            {
                var scene=EditorSceneManager.OpenScene(path);var w=Objects<WaveManager>(scene).Single();
                foreach(var ai in new[]{w.basico,w.rapido,w.distante})
                {
                    string prefab=AssetDatabase.GetAssetPath(ai);
                    if(ai==null||string.IsNullOrEmpty(prefab)||!PrefabUtility.IsPartOfPrefabAsset(ai))throw new InvalidOperationException("Inimigo sem prefab reutilizavel: "+path);
                    report.AppendLine("- "+path+" — "+ai.Tipo+": `"+prefab+"` (reutilizado).");
                }
                if(w.coracaoPrefab==null)
                {
                    Undo.RecordObject(w,"Connect health pickup");w.coracaoPrefab=heart;
                    EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new IOException("Nao salvou "+path);
                }
                else if(w.coracaoPrefab!=heart)report.AppendLine("- Pickup personalizado preservado: "+AssetDatabase.GetAssetPath(w.coracaoPrefab));
                report.AppendLine("- Chance preservada: "+w.chanceCoracao+".");
            }
            report.AppendLine("\nPrefabs: `"+HeartPath+"`, `"+FeedbackPath+"`. Warrior do usuario preservado em Assets/Prefabs/Warrior.prefab; nao e inimigo. Sem AudioClip importado no inventario atual. Esta execucao configura somente o projeto aberto; nao copiar cenas da verificacao sobre edicoes manuais.");
            Directory.CreateDirectory("Docs/LevelDesign");File.WriteAllText("Docs/LevelDesign/HealingPrefabs.md",report.ToString());
            Debug.Log("PASS Healing setup: prefab25HP, feedback, inimigos existentes reutilizados, chance/progressao preservadas. Backup: "+backup);
        }
        finally{if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
    }
    static T[] Objects<T>(Scene scene)where T:Component=>scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<T>(true)).ToArray();
    public static HealthPickup CreateAssets(PlayerCombat mage)
    {
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Generated","HealingFeedback");
        var feedback=AssetDatabase.LoadAssetAtPath<HealingFeedback>(FeedbackPath);
        var green=Material("HealGreen",new Color(.25f,1,.45f),true);
        var red=Material("HeartGlow",new Color(1,.09f,.22f),false);
        var sparkle=Material("DropSparkle",new Color(1,.3f,.45f),true);
        if(feedback==null)
        {
            var effect=new GameObject("HealingCollect",typeof(HealingFeedback));
            try
            {
                Particles(effect.transform,"Recovery",green,new Color(.35f,1,.5f),false);
                var canvas=new GameObject("FloatingHP",typeof(RectTransform),typeof(Canvas));canvas.transform.SetParent(effect.transform,false);canvas.transform.localPosition=Vector3.up*2.1f;canvas.transform.localScale=Vector3.one*.01f;
                canvas.GetComponent<Canvas>().renderMode=RenderMode.WorldSpace;canvas.GetComponent<Canvas>().sortingOrder=30;((RectTransform)canvas.transform).sizeDelta=new Vector2(320,75);
                var label=GameInterface.Text(canvas.transform,"+25 HP",52,Vector2.zero,Vector2.one);label.color=new Color(.55f,1,.65f);label.fontStyle=FontStyle.Bold;
                var outline=label.gameObject.AddComponent<UnityEngine.UI.Outline>();outline.effectColor=new Color(.02f,.08f,.03f,.9f);outline.effectDistance=new Vector2(2,-2);
                effect.GetComponent<HealingFeedback>().texto=label;effect.GetComponent<HealingFeedback>().versaoVisual=1;
                feedback=PrefabUtility.SaveAsPrefabAsset(effect,FeedbackPath).GetComponent<HealingFeedback>();
            }
            finally{UnityEngine.Object.DestroyImmediate(effect);}
        }
        else if(feedback.versaoVisual<1)
        {
            var effect=PrefabUtility.LoadPrefabContents(FeedbackPath);
            try{AjustarCura(effect.GetComponentInChildren<ParticleSystem>());effect.GetComponent<HealingFeedback>().versaoVisual=1;feedback=PrefabUtility.SaveAsPrefabAsset(effect,FeedbackPath).GetComponent<HealingFeedback>();}
            finally{PrefabUtility.UnloadPrefabContents(effect);}
        }
        var existing=AssetDatabase.LoadAssetAtPath<HealthPickup>(HeartPath);
        if(existing==null)existing=GameplayAssets.Create(mage).heart;
        if(existing.versaoVisual>=1&&existing.efeitoColeta!=null)return existing;
        var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(existing));
        try
        {
            var item=root.GetComponent<HealthPickup>();
            if(item.versaoVisual<1)
            {
                item.cura=25;root.transform.localScale=Vector3.one*.9f;root.GetComponent<MeshRenderer>().sharedMaterial=red;
                if(root.transform.Find("DropSparkles")==null)Particles(root.transform,"DropSparkles",sparkle,new Color(1,.3f,.45f),true);
                item.versaoVisual=1;
            }
            if(item.efeitoColeta==null)item.efeitoColeta=feedback;
            foreach(var t in root.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
            return PrefabUtility.SaveAsPrefabAsset(root,HeartPath).GetComponent<HealthPickup>();
        }
        finally{PrefabUtility.UnloadPrefabContents(root);AssetDatabase.SaveAssets();}
    }
    static Material Material(string name,Color color,bool particles)
    {
        string path=Folder+"/"+name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(path);if(material!=null)return material;
        var shader=Shader.Find(particles?"Universal Render Pipeline/Particles/Unlit":"Universal Render Pipeline/Lit");
        if(shader==null)throw new InvalidOperationException("Shader URP de cura ausente.");
        material=new Material(shader);material.SetColor("_BaseColor",color);
        if(material.HasProperty("_EmissionColor")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*1.5f);}
        if(particles)
        {
            material.SetFloat("_Surface",1);material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);material.SetFloat("_ZWrite",0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");material.SetOverrideTag("RenderType","Transparent");material.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(material,path);return material;
    }
    static void Particles(Transform parent,string name,Material material,Color color,bool loop)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=loop?Vector3.zero:Vector3.up*.8f;
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=ps.main;main.loop=loop;main.duration=loop?2:.3f;main.startLifetime=loop?1.2f:.65f;main.startSpeed=loop?.12f:.7f;main.startSize=loop?.07f:.12f;main.startColor=color;main.maxParticles=24;main.simulationSpace=ParticleSystemSimulationSpace.Local;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=loop?.48f:.5f;
        if(!loop)AjustarCura(ps);
        var emission=ps.emission;emission.rateOverTime=loop?3:0;if(!loop)emission.SetBursts(new[]{new ParticleSystem.Burst(0,18)});
        var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(color,0),new GradientColorKey(color,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.15f),new GradientAlphaKey(0,1)});
        var over=ps.colorOverLifetime;over.enabled=true;over.color=gradient;
        var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    static void AjustarCura(ParticleSystem ps)
    {
        ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);ps.transform.localPosition=Vector3.up*1.4f;
        var main=ps.main;main.startSpeed=.45f;
        var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Circle;shape.radius=.9f;shape.radiusThickness=0;shape.rotation=Vector3.right*90;
    }
    [MenuItem("Tools/Underdog/Gameplay/Create Prefab from Selected Actor")]
    public static void PrefabSelecionado()
    {
        ValidarEditor();var actor=Selection.activeGameObject;
        if(actor==null||!actor.scene.IsValid()||(actor.GetComponent<PlayerHp>()==null&&actor.GetComponent<EnemyAI>()==null))throw new InvalidOperationException("Selecione a raiz de um jogador ou inimigo na Hierarchy.");
        var type=PrefabUtility.GetPrefabAssetType(actor);
        if(type==PrefabAssetType.Regular||type==PrefabAssetType.Variant){Debug.Log("Ja e prefab: "+PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(actor));return;}
        foreach(var component in actor.GetComponentsInChildren<Component>(true))
        {
            if(component==null)throw new InvalidOperationException("Ator com script ausente.");
            var iterator=new SerializedObject(component).GetIterator();
            while(iterator.Next(true))
                if(iterator.propertyType==SerializedPropertyType.ObjectReference&&iterator.propertyPath!="m_Father"&&iterator.objectReferenceValue!=null&&!EditorUtility.IsPersistent(iterator.objectReferenceValue))
                {
                    var referenced=iterator.objectReferenceValue as Component;var go=iterator.objectReferenceValue as GameObject;var target=referenced!=null?referenced.transform:go!=null?go.transform:null;
                    if(target!=null&&!target.IsChildOf(actor.transform))throw new InvalidOperationException("Referencia externa de cena impede prefab seguro: "+iterator.propertyPath);
                }
        }
        string path=EditorUtility.SaveFilePanelInProject("Salvar prefab de gameplay",actor.name,"prefab","Escolha um novo arquivo; nao substitua seu Warrior.","Assets/Prefabs");
        if(string.IsNullOrEmpty(path))return;if(File.Exists(path))throw new InvalidOperationException("Destino existente preservado; escolha outro nome.");
        if(!EditorUtility.DisplayDialog("Conectar prefab?","Criar "+path+" e salvar a cena atual com backup, mantendo as referencias do ator?","Backup e criar","Cancelar"))return;
        Backup(actor.scene.path);PrefabUtility.SaveAsPrefabAssetAndConnect(actor,path,InteractionMode.UserAction);
        EditorSceneManager.MarkSceneDirty(actor.scene);if(!EditorSceneManager.SaveScene(actor.scene))throw new IOException("Nao salvou a cena; use Undo se necessario.");
    }
}
