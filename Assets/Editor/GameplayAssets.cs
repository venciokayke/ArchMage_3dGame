using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class GameplayAssets
{
    public const string Folder="Assets/Generated/GameplayBalance";
    public static (HealthPickup heart,GameObject primary,GameObject explosive) Create(PlayerCombat source)
    {
        if(source==null||source.projectilePrefab==null||source.CorpoACorpo||source.projectilePrefab.GetComponent<Projectile>()==null)throw new InvalidOperationException("Configure o Mago original e seu Projectile para derivar os efeitos existentes.");
        if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets/Generated","GameplayBalance");
        var heart=Heart();
        var primary=Shot(source.projectilePrefab,"ArcanePrimary",1.5f,.3f,0,null,new Color(.35f,.65f,1));
        var originalImpact=source.explosao.efeito!=null?source.explosao.efeito:source.projectilePrefab.GetComponent<Projectile>().impactoPrefab;
        var impact=Effect(originalImpact);
        var explosive=Shot(source.projectilePrefab,"ArcaneExplosive",2.2f,.45f,2.4f,impact,new Color(1,.35f,.12f));
        return (heart,primary,explosive);
    }
    static HealthPickup Heart()
    {
        string path=Folder+"/HealthHeart.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(existing!=null)return existing.GetComponent<HealthPickup>()??throw new InvalidOperationException("HealthHeart existente sem componente; preservado.");
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/HeartMesh.asset");
        if(mesh==null)
        {
            var outline=new[]{new Vector2(0,-.5f),new Vector2(-.55f,-.05f),new Vector2(-.58f,.28f),new Vector2(-.35f,.5f),new Vector2(-.12f,.46f),
                new Vector2(0,.3f),new Vector2(.12f,.46f),new Vector2(.35f,.5f),new Vector2(.58f,.28f),new Vector2(.55f,-.05f)};
            int n=outline.Length;var vertices=new Vector3[n*2+2];var triangles=new List<int>();
            vertices[n*2]=Vector3.forward*.12f;vertices[n*2+1]=Vector3.back*.12f;
            for(int i=0;i<n;i++) {vertices[i]=new Vector3(outline[i].x,outline[i].y,.12f);vertices[i+n]=new Vector3(outline[i].x,outline[i].y,-.12f);}
            for(int i=0;i<n;i++)
            {
                int next=(i+1)%n;triangles.AddRange(new[]{n*2,next,i,n*2+1,i+n,next+n,i,next,next+n,i,next+n,i+n});
            }
            mesh=new Mesh{name="Low poly heart",vertices=vertices,triangles=triangles.ToArray()};mesh.RecalculateNormals();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,Folder+"/HeartMesh.asset");
        }
        var material=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/HeartRed.mat");
        if(material==null)
        {
            material=new Material(Shader.Find("Universal Render Pipeline/Lit"));material.SetColor("_BaseColor",new Color(.95f,.06f,.18f));material.SetFloat("_Smoothness",.25f);
            material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",new Color(.35f,.01f,.04f));AssetDatabase.CreateAsset(material,Folder+"/HeartRed.mat");
        }
        var root=new GameObject("HealthHeart",typeof(MeshFilter),typeof(MeshRenderer),typeof(HealthPickup));
        try
        {
            root.GetComponent<MeshFilter>().sharedMesh=mesh;root.GetComponent<MeshRenderer>().sharedMaterial=material;
            root.GetComponent<MeshRenderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;root.transform.localScale=Vector3.one*.65f;
            return PrefabUtility.SaveAsPrefabAsset(root,path).GetComponent<HealthPickup>();
        }
        finally {UnityEngine.Object.DestroyImmediate(root);}
    }
    static GameObject Shot(GameObject source,string name,float scale,float radius,float area,GameObject impact,Color color)
    {
        string path=Folder+"/"+name+".prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if(existing!=null) {if(existing.GetComponent<Projectile>()==null)throw new InvalidOperationException("Projetil existente invalido: "+path);return existing;}
        string original=AssetDatabase.GetAssetPath(source);if(string.IsNullOrEmpty(original))throw new InvalidOperationException("Fonte de projetil precisa ser prefab real.");
        var root=PrefabUtility.LoadPrefabContents(original);
        try
        {
            root.name=name;root.transform.localScale*=scale;var projectile=root.GetComponent<Projectile>();
            if(projectile==null)throw new InvalidOperationException("Prefab fonte sem Projectile.");
            projectile.raio=radius;projectile.raioExplosao=area;projectile.escalaImpacto=area>0?area:1;
            if(impact!=null)projectile.impactoPrefab=impact;
            foreach(var trail in root.GetComponentsInChildren<TrailRenderer>(true))trail.widthMultiplier*=scale;
            Tint(root,color,name);return PrefabUtility.SaveAsPrefabAsset(root,path);
        }
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
    static GameObject Effect(GameObject source)
    {
        string path=Folder+"/ArcaneImpact.prefab";var existing=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(existing!=null)return existing;
        if(source==null||string.IsNullOrEmpty(AssetDatabase.GetAssetPath(source)))throw new InvalidOperationException("Efeito de impacto existente nao encontrado.");
        var root=PrefabUtility.LoadPrefabContents(AssetDatabase.GetAssetPath(source));
        try {root.name="ArcaneImpact";Tint(root,new Color(1,.35f,.12f),"ArcaneImpact");return PrefabUtility.SaveAsPrefabAsset(root,path);}
        finally {PrefabUtility.UnloadPrefabContents(root);}
    }
    static void Tint(GameObject root,Color color,string prefix)
    {
        var copies=new Dictionary<Material,Material>();
        foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
        {
            var materials=renderer.sharedMaterials;
            for(int i=0;i<materials.Length;i++)
            {
                var original=materials[i];if(original==null)continue;
                if(!copies.TryGetValue(original,out var material))
                {
                    string path=Folder+"/"+prefix+"_"+copies.Count+".mat";material=AssetDatabase.LoadAssetAtPath<Material>(path);
                    if(material==null)
                    {
                        material=new Material(original);if(material.HasProperty("_BaseColor"))material.SetColor("_BaseColor",color);
                        if(material.HasProperty("_Color"))material.SetColor("_Color",color);
                        if(material.HasProperty("_EmissionColor")){material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*1.8f);}
                        AssetDatabase.CreateAsset(material,path);
                    }
                    copies.Add(original,material);
                }
                materials[i]=material;
            }
            renderer.sharedMaterials=materials;
        }
        foreach(var particles in root.GetComponentsInChildren<ParticleSystem>(true)) {var main=particles.main;main.startColor=Color.white;}
        foreach(var light in root.GetComponentsInChildren<Light>(true))light.color=color;
    }
}
