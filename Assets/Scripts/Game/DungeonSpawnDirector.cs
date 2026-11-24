using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

// Restricts the existing wave spawner to the connected neighborhood of this dungeon.
public class DungeonSpawnDirector : MonoBehaviour
{
    public WaveManager partida;
    public Transform[] pontos;
    public Camera cameraJogo;
    [Min(0.2f)] public float intervalo = 0.8f;
    [Min(8)] public float distanciaMaxima = 14;
    [Min(8)] public float caminhoMaximo = 24;
    readonly List<Transform> perto = new List<Transform>();
    readonly List<Transform> foraDaTela = new List<Transform>();
    NavMeshPath path;
    float proximaAtualizacao;

    void Start() { Atualizar(); }
    void Update()
    {
        if (GamePause.Pausado || partida == null || partida.jogador == null || Time.time < proximaAtualizacao) return;
        Atualizar();
    }
    public void Atualizar()
    {
        proximaAtualizacao = Time.time + intervalo;
        if (partida == null || partida.jogador == null || pontos == null) return;
        if (path == null) path = new NavMeshPath();
        perto.Clear(); foraDaTela.Clear();
        float max = distanciaMaxima;
        foreach (var enemy in new[] { partida.basico, partida.rapido, partida.distante })
            if (enemy != null) max = Mathf.Min(max, enemy.raioDeteccao - 0.5f);
        if (!NavMesh.SamplePosition(partida.jogador.transform.position, out var alvo, 2, NavMesh.AllAreas))
        { partida.spawnPoints = System.Array.Empty<Transform>(); return; }
        foreach (var point in pontos)
        {
            if (point == null) continue;
            float distance = Vector3.Distance(point.position, alvo.position);
            if (distance < partida.distanciaSegura || distance > max) continue;
            if (!NavMesh.CalculatePath(point.position, alvo.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            float length = 0; var corners = path.corners;
            for (int i=1;i<corners.Length;i++) length += Vector3.Distance(corners[i-1],corners[i]);
            if (length > caminhoMaximo) continue;
            perto.Add(point);
            if (cameraJogo != null)
            {
                var viewport = cameraJogo.WorldToViewportPoint(point.position + Vector3.up);
                if (viewport.z <= 0 || viewport.x < 0 || viewport.x > 1 || viewport.y < 0 || viewport.y > 1) foraDaTela.Add(point);
            }
        }
        // Continuous spawning ranks visibility after checking collision, keeping safe fallbacks.
        partida.spawnPoints = (partida.Continuo?perto:foraDaTela.Count>=2?foraDaTela:perto).ToArray();
    }
}
