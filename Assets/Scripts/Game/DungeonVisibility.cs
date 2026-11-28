using System;
using System.Collections.Generic;
using UnityEngine;

public class DungeonVisibility : MonoBehaviour
{
    [Serializable] public class Module { public Collider[] colliders; public Renderer[] renderers; }
    public WaveManager partida;
    public Camera cameraJogo;
    public Module[] modulos;
    [Min(0.02f)] public float intervalo = 0.06f;
    [Min(0.1f)] public float raio = 0.6f;
    [Min(0.05f)] public float duracaoFade = 0.3f;
    sealed class Fade
    {
        public Renderer renderer;
        public Material[] originals, transparent;
        public Color[] colors;
        public float opacity = 1;
        public bool swapped;
    }
    readonly Dictionary<Renderer, Fade> fades = new Dictionary<Renderer, Fade>();
    readonly Dictionary<Collider, Renderer[]> modules = new Dictionary<Collider, Renderer[]>();
    readonly HashSet<Renderer> hidden = new HashSet<Renderer>();
    readonly HashSet<Renderer> next = new HashSet<Renderer>();
    readonly RaycastHit[] hits = new RaycastHit[96];
    readonly Collider[] touching = new Collider[24];
    float updateAt;
    void Awake()
    {
        if (modulos == null) return;
        foreach (var module in modulos)
            foreach (var collider in module.colliders)
                if (collider != null) modules[collider] = module.renderers;
    }
    void LateUpdate()
    {
        if (Time.unscaledTime >= updateAt && partida != null && partida.jogador != null && cameraJogo != null) Detectar();
        AtualizarFade(Time.unscaledDeltaTime);
    }
    void Detectar()
    {
        updateAt = Time.unscaledTime + intervalo;
        next.Clear();
        var origin = partida.jogador.transform.position + Vector3.up;
        var delta = cameraJogo.transform.position - origin;
        // Sphere casts do not report colliders already overlapping their starting sphere.
        int overlaps=Physics.OverlapSphereNonAlloc(origin,raio,touching,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
        for(int i=0;i<overlaps;i++)Include(touching[i]);
        int count = Physics.SphereCastNonAlloc(origin, raio, delta.normalized, hits, delta.magnitude,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i=0;i<count;i++)
            Include(hits[i].collider);
        foreach (var renderer in next)
            if (!fades.ContainsKey(renderer) && !renderer.forceRenderingOff) PrepararFade(renderer);
        hidden.Clear(); foreach (var renderer in next) hidden.Add(renderer);
    }
    void PrepararFade(Renderer renderer)
    {
        var originals = renderer.sharedMaterials;
        var fade = new Fade { renderer=renderer, originals=originals, transparent=new Material[originals.Length], colors=new Color[originals.Length] };
        for (int i=0;i<originals.Length;i++)
        {
            var source=originals[i];
            if(source==null)continue;
            var material=new Material(source) { name=source.name+" (occlusion)", hideFlags=HideFlags.HideAndDontSave };
            // URP opaque materials ignore alpha; the temporary copy needs transparent blending too.
            material.SetFloat("_Surface",1);material.SetFloat("_SrcBlend",(float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend",(float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite",0);material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHAPREMULTIPLY_ON");material.SetOverrideTag("RenderType","Transparent");
            material.renderQueue=(int)UnityEngine.Rendering.RenderQueue.Transparent;material.SetShaderPassEnabled("ShadowCaster",false);
            fade.transparent[i]=material;fade.colors[i]=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):Color.white;
        }
        fades.Add(renderer,fade);
    }
    void AtualizarFade(float delta)
    {
        foreach(var fade in fades.Values)
        {
            if(fade.renderer==null)continue;
            float target=hidden.Contains(fade.renderer)?0:1;
            fade.opacity=Mathf.MoveTowards(fade.opacity,target,Mathf.Max(0,delta)/Mathf.Max(0.05f,duracaoFade));
            if(fade.opacity>=1)
            {
                if(fade.swapped) { fade.renderer.sharedMaterials=fade.originals;fade.swapped=false; }
                fade.renderer.forceRenderingOff=false;continue;
            }
            if(!fade.swapped) {fade.renderer.sharedMaterials=fade.transparent;fade.swapped=true;}
            for(int i=0;i<fade.transparent.Length;i++)
                if(fade.transparent[i]!=null) {var color=fade.colors[i];color.a*=fade.opacity;fade.transparent[i].SetColor("_BaseColor",color);}
            fade.renderer.forceRenderingOff=fade.opacity<=0;
        }
    }
    void Include(Collider collider)
    {
        if(modules.TryGetValue(collider,out var renderers))
            foreach(var renderer in renderers)if(renderer!=null)next.Add(renderer);
    }
    void OnDisable()
    {
        foreach(var fade in fades.Values)
        {
            if(fade.renderer!=null) {fade.renderer.sharedMaterials=fade.originals;fade.renderer.forceRenderingOff=false;}
            foreach(var material in fade.transparent)
                if(material!=null) {if(Application.isPlaying)Destroy(material);else DestroyImmediate(material);}
        }
        fades.Clear();next.Clear();updateAt=0;
        hidden.Clear();
    }
}
