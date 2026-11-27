using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class MageThreatAssets
{
    public const string Folder="Assets/Generated/MageThreats";
    public static (Projectile shot,GameObject charge) Create(Projectile source)
    {
        if(source==null)throw new InvalidOperationException("Mage sem projetil existente para derivar efeitos.");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Generated","MageThreats");
        string materialPath=Folder+"/ExplosiveAmber.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null)
        {
            var original=AssetDatabase.LoadAssetAtPath<Material>(FinalEncounterSetup.Folder+"/EliteGold.mat");if(original==null)throw new InvalidOperationException("Material URP CP30 ausente.");
            material=new Material(original);material.SetColor("_BaseColor",new Color(1,.3f,.06f));material.SetColor("_EmissionColor",new Color(2.5f,.65f,.1f));AssetDatabase.CreateAsset(material,materialPath);
        }
        var mesh=source.GetComponentInChildren<MeshFilter>();
        var charge=Effect("ChargedCast",material,true,mesh!=null?mesh.sharedMesh:null);
        var impact=Effect("ExplosiveImpact",material,false,null);
        string path=Folder+"/EnemyExplosive.prefab";var shot=AssetDatabase.LoadAssetAtPath<Projectile>(path);
        if(shot==null)
        {
            var scene=EditorSceneManager.NewPreviewScene();
            try
            {
                var root=(GameObject)PrefabUtility.InstantiatePrefab(source.gameObject,scene);root.name="EnemyExplosive";root.transform.localScale*=1.5f;
                var projectile=root.GetComponent<Projectile>();projectile.dano=20;projectile.velocidade=8;projectile.raio=.35f;projectile.raioExplosao=2;projectile.escalaImpacto=2;projectile.tempoDeVida=4;projectile.atingirJogador=true;projectile.impactoPrefab=impact;
                foreach(var renderer in root.GetComponentsInChildren<Renderer>())renderer.sharedMaterial=material;
                foreach(var ps in root.GetComponentsInChildren<ParticleSystem>()){var main=ps.main;main.startColor=new Color(1,.4f,.08f);main.startSizeMultiplier*=1.3f;}
                foreach(var trail in root.GetComponentsInChildren<TrailRenderer>()){trail.startColor=new Color(1,.5f,.1f);trail.endColor=new Color(1,.15f,0,0);trail.widthMultiplier*=1.4f;}
                if(PrefabUtility.SaveAsPrefabAsset(root,path)==null)throw new InvalidOperationException("Nao salvou projetil explosivo.");
            }
            finally{EditorSceneManager.ClosePreviewScene(scene);}
            shot=AssetDatabase.LoadAssetAtPath<Projectile>(path);
        }
        return(shot,charge);
    }
    static GameObject Effect(string name,Material material,bool loop,Mesh mesh)
    {
        string path=Folder+"/"+name+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        var root=new GameObject(name);root.layer=2;
        try
        {
            var ps=root.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main=ps.main;main.loop=loop;main.duration=loop?2:.2f;main.startLifetime=.4f;main.startSpeed=loop?.15f:1.5f;main.startSize=loop?.2f:.16f;main.maxParticles=40;main.startColor=new Color(1,.5f,.12f);main.scalingMode=ParticleSystemScalingMode.Hierarchy;
            var emission=ps.emission;emission.rateOverTime=loop?35:0;if(!loop)emission.SetBursts(new[]{new ParticleSystem.Burst(0,32)});
            var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Sphere;shape.radius=.25f;
            var color=ps.colorOverLifetime;color.enabled=true;var gradient=new Gradient();gradient.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(new Color(1,.3f,.05f),1)},new[]{new GradientAlphaKey(1,0),new GradientAlphaKey(0,1)});color.color=gradient;
            var renderer=ps.GetComponent<ParticleSystemRenderer>();renderer.sharedMaterial=material;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
            if(loop&&mesh!=null)
            {
                var core=new GameObject("ChargeCore");core.layer=2;core.transform.SetParent(root.transform,false);core.transform.localScale=Vector3.one*.3f;core.AddComponent<MeshFilter>().sharedMesh=mesh;core.AddComponent<MeshRenderer>().sharedMaterial=material;
            }
            if(!loop)root.AddComponent<TimedEffect>().duracao=1;
            return PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally{UnityEngine.Object.DestroyImmediate(root);}
    }
}
