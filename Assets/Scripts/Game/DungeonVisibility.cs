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
        if (Time.unscaledTime < updateAt || partida == null || partida.jogador == null || cameraJogo == null) return;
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
        foreach (var renderer in hidden) if (renderer != null && !next.Contains(renderer)) renderer.forceRenderingOff = false;
        foreach (var renderer in next) renderer.forceRenderingOff = true;
        hidden.Clear(); foreach (var renderer in next) hidden.Add(renderer);
    }
    void Include(Collider collider)
    {
        if(modules.TryGetValue(collider,out var renderers))
            foreach(var renderer in renderers)if(renderer!=null)next.Add(renderer);
    }
    void OnDisable()
    {
        foreach (var renderer in hidden) if (renderer != null) renderer.forceRenderingOff = false;
        hidden.Clear();
    }
}
