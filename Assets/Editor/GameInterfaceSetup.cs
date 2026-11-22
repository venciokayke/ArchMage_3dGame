using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class GameInterfaceSetup
{
    [MenuItem("Tools/Underdog/Prepare Game Interface and Classes")]
    public static void Prepare()
    {
        string backup=null,arena=null,menu="Assets/Scenes/MainMenu.unity";
        var buildBefore=EditorBuildSettings.scenes;
        try
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Pare o Play Mode.");
            var scene=SceneManager.GetActiveScene();var manager=UnityEngine.Object.FindFirstObjectByType<WaveManager>();
            if(manager==null||manager.gameObject.scene!=scene||scene.isDirty)throw new InvalidOperationException("Abra e salve a arena com WaveManager antes de preparar.");
            if(!EditorUtility.DisplayDialog("Interface e classes","Criar backups e preparar a arena "+scene.path+" e o menu "+menu+"?\nAtualiza Build Settings. Preserva camera, ondas e prefabs atuais. Um menu existente sera substituido somente com esta confirmacao.","Criar backups e preparar","Cancelar"))return;
            string folder=NewFolder();
            if(!AssetDatabase.CopyAsset(scene.path,folder+"/ArenaBefore.unity"))throw new IOException("Backup da arena falhou.");
            if(File.Exists(menu)&&!AssetDatabase.CopyAsset(menu,folder+"/MenuBefore.unity"))throw new IOException("Backup do menu falhou.");
            backup=folder;arena=scene.path;
            File.WriteAllText(folder+"/BuildSettingsBefore.json",JsonUtility.ToJson(new BuildSnapshot{paths=EditorBuildSettings.scenes.Select(s=>s.path).ToArray(),enabled=EditorBuildSettings.scenes.Select(s=>s.enabled).ToArray()},true));
            string output=Apply(manager,folder,menu);
            Debug.Log("Interface preparada em "+output+". Abra MainMenu e inicie nova sessao de Play.");
        }
        catch(Exception error)
        {
            if(backup!=null)
            {
                File.Copy(backup+"/ArenaBefore.unity",arena,true);AssetDatabase.ImportAsset(arena,ImportAssetOptions.ForceUpdate);
                if(File.Exists(backup+"/MenuBefore.unity")){File.Copy(backup+"/MenuBefore.unity",menu,true);AssetDatabase.ImportAsset(menu,ImportAssetOptions.ForceUpdate);}
                EditorBuildSettings.scenes=buildBefore;EditorSceneManager.OpenScene(arena);
            }
            Debug.LogException(error);
        }
    }
    [Serializable] class BuildSnapshot { public string[] paths;public bool[] enabled; }
    public static string NewFolder()
    {
        if(!AssetDatabase.IsValidFolder("Assets/Generated"))AssetDatabase.CreateFolder("Assets","Generated");
        string path=AssetDatabase.GenerateUniqueAssetPath("Assets/Generated/GameInterface_"+DateTime.Now.ToString("yyyyMMdd_HHmmss"));AssetDatabase.CreateFolder("Assets/Generated",Path.GetFileName(path));return path;
    }
    static GameObject Model(string name)
    {
        var candidates=AssetDatabase.FindAssets(name+" t:Model").Select(AssetDatabase.GUIDToAssetPath)
            .Where(p=>p.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase)&&Path.GetFileNameWithoutExtension(p)==name&&p.Contains("KayKit")).ToArray();
        var unity=candidates.Where(p=>p.Contains("/fbx(unity)/")).ToArray();if(unity.Length==1)candidates=unity;
        if(candidates.Length!=1)throw new InvalidOperationException("Modelo ambiguo/ausente: "+name+" ("+string.Join(",",candidates)+")");
        return AssetDatabase.LoadAssetAtPath<GameObject>(candidates[0]);
    }
    static AnimationClip[] MeleeClips()
    {
        var clips=AssetDatabase.FindAssets("Rig_Medium_CombatMelee t:Model").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.EndsWith(".fbx"))
            .SelectMany(p=>AssetDatabase.LoadAllAssetsAtPath(p).OfType<AnimationClip>()).Where(c=>c.name.StartsWith("Melee_1H_Attack")).OrderBy(c=>c.name).ToArray();
        if(clips.Length<2)throw new InvalidOperationException("Clips reais Melee_1H_Attack insuficientes.");return clips;
    }
    static void ConvertMaterials(GameObject root,string folder)
    {
        var copied=new System.Collections.Generic.Dictionary<Material,Material>();
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            renderer.sharedMaterials=renderer.sharedMaterials.Select(source=>
            {
                if(source==null||source.shader.name.StartsWith("Universal Render Pipeline/"))return source;
                if(!copied.TryGetValue(source,out var converted))
                {
                    converted=new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    converted.mainTexture=source.mainTexture;converted.color=source.HasProperty("_Color")?source.color:Color.white;
                    AssetDatabase.CreateAsset(converted,AssetDatabase.GenerateUniqueAssetPath(folder+"/"+source.name+".mat"));copied.Add(source,converted);
                }
                return converted;
            }).ToArray();
        }
    }
    static PlayerHp Warrior(PlayerHp mage,string folder)
    {
        var root=(GameObject)PrefabUtility.InstantiatePrefab(Model("Knight"));
        try
        {
            PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            root.name="Warrior";root.tag=mage.tag;root.transform.position=Vector3.zero;root.transform.rotation=Quaternion.identity;
            foreach(Type type in new[]{typeof(CharacterController),typeof(Vida),typeof(PlayerHp),typeof(PlayerMovement),typeof(PlayerCombat),typeof(CombatFeedback)})
            { var source=mage.GetComponent(type);if(source!=null){var target=root.GetComponent(type);if(target==null)target=root.AddComponent(type);EditorUtility.CopySerialized(source,target);} }
            var animator=root.GetComponent<Animator>()??root.AddComponent<Animator>();var sourceAnimator=mage.GetComponent<Animator>();
            string path=folder+"/Warrior.controller";
            if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(sourceAnimator.runtimeAnimatorController),path))throw new IOException("Nao foi possivel copiar Controller do jogador.");
            var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);animator.runtimeAnimatorController=controller;animator.applyRootMotion=false;
            var mask=new AvatarMask();var transforms=root.GetComponentsInChildren<Transform>(true);mask.transformCount=transforms.Length;
            for(int i=0;i<transforms.Length;i++){string bone=AnimationUtility.CalculateTransformPath(transforms[i],root.transform);mask.SetTransformPath(i,bone);mask.SetTransformActive(i,bone.Contains("/spine")||bone.EndsWith("spine"));}
            AssetDatabase.CreateAsset(mask,folder+"/WarriorUpper.mask");var layers=controller.layers;
            for(int i=1;i<layers.Length;i++)layers[i].avatarMask=mask;controller.layers=layers;
            int upper=Array.FindIndex(layers,l=>l.name=="Upper Body");if(upper<0)throw new InvalidOperationException("Controller do jogador sem Upper Body.");
            var machine=layers[upper].stateMachine;var empty=machine.states.Single(s=>s.state.name=="Empty").state;var clips=MeleeClips();
            var melee=root.AddComponent<PlayerMelee>();melee.estadosCombo=Enumerable.Range(0,Math.Min(3,clips.Length)).Select(i=>"Upper Body.Combo"+i).ToArray();
            for(int i=0;i<melee.estadosCombo.Length+2;i++)
            {
                string name=i<melee.estadosCombo.Length?"Combo"+i:i==melee.estadosCombo.Length?"Circular":"Heavy";
                string[] originals={"Melee_1H_Attack_Chop","Melee_1H_Attack_Slice_Diagonal","Melee_1H_Attack_Slice_Horizontal","Melee_1H_Attack_Slice_Horizontal","Melee_1H_Attack_Jump_Chop"};
                var original=clips.Single(c=>c.name==originals[i]);var clip=UnityEngine.Object.Instantiate(original);clip.name="Warrior"+name;
                var clipSettings=AnimationUtility.GetAnimationClipSettings(clip);clipSettings.loopTime=false;AnimationUtility.SetAnimationClipSettings(clip,clipSettings);
                AnimationUtility.SetAnimationEvents(clip,new[]{new AnimationEvent{functionName="LancarMagia",time=clip.length*(name=="Heavy"?0.65f:0.4f)}});
                AssetDatabase.CreateAsset(clip,folder+"/"+clip.name+".anim");var state=machine.AddState(name);state.motion=clip;state.writeDefaultValues=false;state.speed=name=="Heavy"?0.85f:1.5f;
                var exit=state.AddTransition(empty);exit.hasExitTime=true;exit.exitTime=1;exit.duration=0.06f;
                Debug.Log("Warrior "+name+" usa clip real "+original.name);
            }
            var combat=root.GetComponent<PlayerCombat>();combat.estadoPrimario=melee.estadosCombo[0];combat.camadaAtaque=upper;combat.cajado=null;combat.spellSpawnPoint=null;combat.preparoPrimario=null;
            combat.danoPrimario=30;combat.cooldown=0.4f;combat.explosao=new MagiaAdicional{dano=45,cooldown=4,raio=2.8f,empurrao=7,estado="Upper Body.Circular",efeito=mage.GetComponent<PlayerCombat>().explosao.efeito};
            combat.rajada=new MagiaAdicional{dano=80,cooldown=6,empurrao=14,estado="Upper Body.Heavy",efeito=mage.GetComponent<PlayerCombat>().explosao.efeito};
            var effect=WarriorEffect(mage.GetComponent<PlayerCombat>().explosao.efeito,folder);
            combat.explosao.efeito=effect;combat.rajada.efeito=effect;combat.rajada.preparo=effect;melee.impacto=effect;
            var charge=new GameObject("HeavyPreparationPoint");charge.transform.SetParent(root.transform,false);charge.transform.localPosition=new Vector3(0,0.2f,0.8f);combat.spellSpawnPoint=charge.transform;
            root.GetComponent<Vida>().vidaMaxima=150;root.GetComponent<Vida>().reducaoDano=0.1f;
            var hp=new SerializedObject(root.GetComponent<PlayerHp>());hp.FindProperty("vidaMaxima").intValue=150;hp.ApplyModifiedPropertiesWithoutUndo();
            var hand=transforms.FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("handslot")&&(t.name.EndsWith(".r")||t.name.ToLowerInvariant().Contains("right")));
            if(hand==null)throw new InvalidOperationException("Ponto de arma direito ausente no Knight: "+string.Join(",",transforms.Select(t=>t.name)));
            var sword=(GameObject)PrefabUtility.InstantiatePrefab(Model("sword_1handed"));sword.transform.SetParent(hand,false);
            var trailObject=new GameObject("SwordTrail");trailObject.transform.SetParent(sword.transform,false);trailObject.transform.localPosition=Vector3.up*0.7f;
            var trail=trailObject.AddComponent<TrailRenderer>();trail.time=0.12f;trail.startWidth=0.25f;trail.endWidth=0;trail.emitting=false;
            var material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));material.color=GameInterface.Ouro;AssetDatabase.CreateAsset(material,folder+"/SwordTrail.mat");trail.sharedMaterial=material;melee.rastro=trail;
            ConvertMaterials(root,folder);EditorUtility.SetDirty(controller);AssetDatabase.SaveAssets();
            return PrefabUtility.SaveAsPrefabAsset(root,folder+"/Warrior.prefab").GetComponent<PlayerHp>();
        }
        finally { UnityEngine.Object.DestroyImmediate(root); }
    }
    static GameObject WarriorEffect(GameObject source,string folder)
    {
        if(source==null)throw new InvalidOperationException("Efeito existente da explosao ausente.");
        string path=folder+"/WarriorImpact.prefab";
        if(!AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(source),path))throw new IOException("Falha ao copiar efeito existente.");
        var contents=PrefabUtility.LoadPrefabContents(path);
        try
        {
            foreach(var particles in contents.GetComponentsInChildren<ParticleSystem>(true)){var main=particles.main;main.startColor=GameInterface.Ouro;}
            foreach(var renderer in contents.GetComponentsInChildren<Renderer>(true))
            {
                if(renderer.sharedMaterial==null)continue;
                var material=new Material(renderer.sharedMaterial);if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",GameInterface.Ouro);
                if(material.HasProperty("_EmissionColor"))material.SetColor("_EmissionColor",GameInterface.Ouro*2);
                AssetDatabase.CreateAsset(material,AssetDatabase.GenerateUniqueAssetPath(folder+"/WarriorImpact.mat"));renderer.sharedMaterial=material;
            }
            PrefabUtility.SaveAsPrefabAsset(contents,path);
        }
        finally{PrefabUtility.UnloadPrefabContents(contents);}
        return AssetDatabase.LoadAssetAtPath<GameObject>(path);
    }
    public static string Apply(WaveManager manager,string folder,string menuPath)
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||manager==null||manager.jogador==null)throw new InvalidOperationException("Arena invalida.");
        Model("Knight");Model("sword_1handed");MeleeClips();
        var original=SceneManager.GetActiveScene();
        var definition=ScriptableObject.CreateInstance<GameDefinition>();definition.cenaArena=original.path;definition.cenaMenu=menuPath;
        var mageCopy=UnityEngine.Object.Instantiate(manager.jogador);
        try { definition.mago=PrefabUtility.SaveAsPrefabAsset(mageCopy.gameObject,folder+"/Mage.prefab").GetComponent<PlayerHp>(); }
        finally { UnityEngine.Object.DestroyImmediate(mageCopy.gameObject); }
        definition.guerreiro=Warrior(manager.jogador,folder);AssetDatabase.CreateAsset(definition,folder+"/GameDefinition.asset");
        var flow=original.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GameFlow>(true)).FirstOrDefault()??new GameObject("GameFlow").AddComponent<GameFlow>();
        flow.definicao=definition;flow.menu=false;
        var ui=original.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GameInterface>(true)).FirstOrDefault()??new GameObject("GameInterface",typeof(RectTransform)).AddComponent<GameInterface>();ui.fluxo=flow;
        if(flow.GetComponent<GamePause>()==null)flow.gameObject.AddComponent<GamePause>();
        var oldHUD=UnityEngine.Object.FindFirstObjectByType<SurvivalHUD>();if(oldHUD!=null){oldHUD.enabled=false;var canvas=oldHUD.GetComponentInParent<Canvas>();if(canvas!=null)canvas.enabled=false;}
        EditorSceneManager.MarkSceneDirty(original);if(!EditorSceneManager.SaveScene(original))throw new IOException("Falha ao salvar arena.");
        var menu=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);SceneManager.SetActiveScene(menu);
        try
        {
            var menuFlow=new GameObject("MenuFlow").AddComponent<GameFlow>();menuFlow.menu=true;menuFlow.definicao=definition;
            new GameObject("MenuUI",typeof(RectTransform)).AddComponent<GameInterface>().fluxo=menuFlow;
            var camera=new GameObject("Main Camera",typeof(Camera),typeof(AudioListener));camera.tag="MainCamera";camera.transform.position=new Vector3(0,4,-9);camera.transform.rotation=Quaternion.Euler(18,0,0);camera.AddComponent<MenuCameraMotion>();camera.GetComponent<Camera>().backgroundColor=new Color(0.015f,0.02f,0.04f);camera.GetComponent<Camera>().clearFlags=CameraClearFlags.SolidColor;
            Preview(definition.mago.gameObject,new Vector3(-2,0,0),folder);Preview(definition.guerreiro.gameObject,new Vector3(2,0,0),folder);
            var floors=AssetDatabase.FindAssets("floor t:Model").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("KayKit")&&p.EndsWith(".fbx")).ToArray();
            if(floors.Length==0)throw new InvalidOperationException("Piso KayKit ausente.");
            var floor=AssetDatabase.LoadAssetAtPath<GameObject>(floors[0]);
            for(int x=-3;x<=3;x++)for(int z=-2;z<=2;z++){var tile=(GameObject)PrefabUtility.InstantiatePrefab(floor);tile.transform.position=new Vector3(x*2,-0.1f,z*2);ConvertMaterials(tile,folder);}
            var walls=AssetDatabase.FindAssets("wall t:Model").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("KayKit")&&p.EndsWith(".fbx")).ToArray();
            if(walls.Length>0)for(int x=-3;x<=3;x++){var wall=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(walls[0]));wall.transform.position=new Vector3(x*2,0,3);ConvertMaterials(wall,folder);}
            Light("Moon",new Vector3(-3,4,-2),new Color(0.25f,0.48f,1),5);Light("Gold",new Vector3(3,3,-1),GameInterface.Ouro,4);
            var torches=AssetDatabase.FindAssets("torch t:Model").Select(AssetDatabase.GUIDToAssetPath).Where(p=>p.Contains("KayKit")&&p.Contains("fbx(unity)")).OrderBy(p=>p).ToArray();
            if(torches.Length>0)for(int side=-1;side<=1;side+=2)
            {
                var torch=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(torches[0]));torch.transform.position=new Vector3(side*4,1,2.8f);ConvertMaterials(torch,folder);
                Light("Torch light",torch.transform.position+Vector3.up*0.4f,GameInterface.Ouro,2);
            }
            var ambient=new GameObject("Ambient embers").AddComponent<ParticleSystem>();ambient.transform.position=new Vector3(0,1,0);var main=ambient.main;main.startSize=0.035f;main.startSpeed=0.1f;main.maxParticles=50;main.startColor=GameInterface.Ouro;var shape=ambient.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(8,3,4);var emission=ambient.emission;emission.rateOverTime=5;
            ambient.GetComponent<ParticleSystemRenderer>().sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>(folder+"/SwordTrail.mat");
            RenderSettings.ambientLight=new Color(0.08f,0.1f,0.18f);
            if(!EditorSceneManager.SaveScene(menu,menuPath))throw new IOException("Falha ao salvar menu.");
        }
        finally { EditorSceneManager.CloseScene(menu,true);SceneManager.SetActiveScene(original); }
        var entries=EditorBuildSettings.scenes.Where(s=>s.path!=menuPath&&s.path!=original.path).ToList();entries.Insert(0,new EditorBuildSettingsScene(original.path,true));entries.Insert(0,new EditorBuildSettingsScene(menuPath,true));EditorBuildSettings.scenes=entries.ToArray();
        AssetDatabase.SaveAssets();return folder;
    }
    static void Preview(GameObject source,Vector3 position,string folder)
    {
        var preview=UnityEngine.Object.Instantiate(source);preview.name="Preview "+source.name;preview.transform.position=position;preview.transform.rotation=Quaternion.Euler(0,180,0);
        foreach(var behaviour in preview.GetComponentsInChildren<MonoBehaviour>(true))behaviour.enabled=false;
        foreach(var collider in preview.GetComponentsInChildren<Collider>(true))collider.enabled=false;
        var sourceController=source.GetComponent<Animator>().runtimeAnimatorController as AnimatorController;
        var tree=sourceController.layers[0].stateMachine.states.First(s=>s.state.name=="Locomotion").state.motion as BlendTree;
        string path=folder+"/Preview"+source.name+".controller";var controller=AnimatorController.CreateAnimatorControllerAtPath(path);var state=controller.layers[0].stateMachine.AddState("Idle");state.motion=tree.children[0].motion;controller.layers[0].stateMachine.defaultState=state;
        preview.GetComponent<Animator>().runtimeAnimatorController=controller;
    }
    static void Light(string name,Vector3 position,Color color,float intensity)
    {var item=new GameObject(name).AddComponent<Light>();item.type=LightType.Point;item.transform.position=position;item.color=color;item.intensity=intensity;item.range=15;item.shadows=LightShadows.Soft;}
}
