using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

public class WaveManager : MonoBehaviour
{
    public enum Estado { Inicio, Jogando, Vitoria, Derrota, EscolhendoBuff, OndaConcluida, PreparandoOnda, Explorando }
    public LevelExit saida;
    public enum PerfilMapa { Personalizado, Tutorial, Guarnicao, Patio }
    public PerfilMapa perfilMapa;
    [HideInInspector] public int versaoOndas;
    [System.Serializable]
    public class Onda
    {
        [Min(0)] public int basicos = 4;
        [Min(0)] public int rapidos;
        [Min(0)] public int distantes;
    }
    public Onda[] ondas = {
        new Onda { basicos = 4 }, new Onda { basicos = 4, rapidos = 2 },
        new Onda { basicos = 4, rapidos = 2, distantes = 2 },
        new Onda { basicos = 4, rapidos = 4, distantes = 2 },
        new Onda { basicos = 5, rapidos = 4, distantes = 3 }
    };
    public static Onda[] OndasDoMapa(PerfilMapa perfil)
    {
        if(perfil==PerfilMapa.Tutorial)return new[]{new Onda{basicos=4}};
        if(perfil==PerfilMapa.Guarnicao)return new[]{new Onda{basicos=4,rapidos=1},new Onda{basicos=4,rapidos=2},
            new Onda{basicos=4,rapidos=2,distantes=2},new Onda{basicos=5,rapidos=3,distantes=3},new Onda{basicos=6,rapidos=4,distantes=3}};
        if(perfil==PerfilMapa.Patio)return new[]{new Onda{basicos=5,rapidos=3,distantes=2},new Onda{basicos=6,rapidos=4,distantes=3},
            new Onda{basicos=7,rapidos=5,distantes=4},new Onda{basicos=8,rapidos=6,distantes=4},new Onda{basicos=9,rapidos=7,distantes=5}};
        return new[]{new Onda{basicos=4},new Onda{basicos=4,rapidos=2},new Onda{basicos=4,rapidos=2,distantes=2},
            new Onda{basicos=4,rapidos=4,distantes=2},new Onda{basicos=5,rapidos=4,distantes=3}};
    }
    [ContextMenu("Restaurar ondas do perfil selecionado")]
    public void AplicarPerfil() { if(perfilMapa!=PerfilMapa.Personalizado) {ondas=OndasDoMapa(perfilMapa);versaoOndas=1;} }
    public EnemyAI basico;
    public EnemyAI rapido;
    public EnemyAI distante;
    [Header("Corações dos inimigos")]
    [Range(0,1)] public float chanceCoracao=.2f;
    public HealthPickup coracaoPrefab;
    public PlayerHp jogador;
    public PlayerBuffs melhorias;
    public Transform[] spawnPoints;
    [Min(0)] public float intervaloOndas = 4;
    [Min(0.1f)] public float intervaloSpawn = 0.7f;
    [Min(1f)] public float distanciaSegura = 6;
    [Header("Intervalo de melhorias (tempo de interface)")]
    [Min(0)] public float avisoOndaConcluida = 1;
    [Min(0)] public float contagemDepoisBuff = 3;
    float esperaInterface;
    public float TempoAteProximaOnda => Situacao==Estado.PreparandoOnda?esperaInterface:Mathf.Max(0,ProximaOndaEm-Time.time);
    public Estado Situacao { get; private set; }
    public int OndaAtual { get; private set; }
    public float ProximaOndaEm { get; private set; }
    public int Restantes => vivos.Count;
    public bool Surgindo { get; private set; }
    public int Eliminados { get; private set; }
    private readonly List<EnemyAI> vivos = new List<EnemyAI>();
    private PlayerMovement movement;
    private PlayerCombat combat;
    Vector3 ultimaEliminacao;

    void Awake()
    {
        if (jogador == null) { Debug.LogError("WaveManager sem jogador.", this); enabled = false; return; }
        movement = jogador.GetComponent<PlayerMovement>();
        combat = jogador.GetComponent<PlayerCombat>();
        if (melhorias == null) melhorias = GetComponent<PlayerBuffs>() ?? gameObject.AddComponent<PlayerBuffs>();
        Comandos(false);
        jogador.Vida.aceitaDano = false;
        jogador.Vida.aoMorrer.AddListener(Perder);
    }

    void Update()
    {
        if (GamePause.Pausado) return;
        vivos.RemoveAll(ai => ai == null || ai.GetComponent<Vida>().EstaMorto);
        if (Situacao == Estado.Inicio && Input.GetKeyDown(KeyCode.Return)) Iniciar();
        if ((Situacao == Estado.Derrota || Situacao == Estado.Vitoria) && Input.GetKeyDown(KeyCode.R)) Reiniciar();
    }

    void Comandos(bool habilitar)
    {
        if (movement != null) movement.enabled = habilitar;
        if (combat != null) combat.enabled = habilitar;
    }

    public void Iniciar()
    {
        if (!enabled || Situacao != Estado.Inicio) return;
        if (basico == null || rapido == null || distante == null || spawnPoints == null || spawnPoints.Length == 0 || ondas.Length == 0 ||
            NavMesh.CalculateTriangulation().vertices.Length == 0)
        { Debug.LogError("Partida nao preparada: prefabs, ondas, spawns ou NavMesh ausentes.", this); return; }
        Situacao = Estado.Jogando;
        melhorias.Inicializar(jogador, this);
        GameFlow.RestaurarProgressao(this);
        jogador.Vida.aceitaDano = true;
        Comandos(true);
        StartCoroutine(Partida());
    }

    IEnumerator Partida()
    {
        for (int i = 0; i < ondas.Length; i++)
        {
            if(i==0)
            {
                ProximaOndaEm = Time.time + Mathf.Max(0, intervaloOndas);
                yield return new WaitForSeconds(Mathf.Max(0, intervaloOndas));
            }
            OndaAtual = i + 1;
            var wave = ondas[i];
            Surgindo = true;
            int total = Mathf.Max(0, wave.basicos) + Mathf.Max(0, wave.rapidos) + Mathf.Max(0, wave.distantes);
            for (int n = 0; n < total; n++)
            {
                var prefab = n < wave.basicos ? basico : n < wave.basicos + wave.rapidos ? rapido : distante;
                // Reavalia os pontos enquanto o jogador se move; nunca forca um spawn inseguro.
                while (!TentarSpawn(prefab))
                {
                    if (Situacao != Estado.Jogando) yield break;
                    yield return new WaitForSeconds(0.4f);
                }
                yield return new WaitForSeconds(Mathf.Max(0.1f, intervaloSpawn));
            }
            Surgindo = false;
            while (vivos.Count > 0) yield return null;
            bool proximaOnda=i+1<ondas.Length;
            if (proximaOnda || (saida!=null && saida.tutorial))
            {
                Situacao = Estado.OndaConcluida;
                Comandos(false);
                melhorias.Aviso("Onda concluída!");
                yield return EsperarInterface(avisoOndaConcluida,false);
                if(Situacao!=Estado.OndaConcluida)yield break;
                Situacao = Estado.EscolhendoBuff;
                if (!melhorias.Oferecer(i + 1)) { Debug.LogError("Nao foi possivel oferecer melhorias.", this); yield break; }
                while (Situacao == Estado.EscolhendoBuff) yield return null;
                if (Situacao != Estado.PreparandoOnda) yield break;
                if(proximaOnda)yield return EsperarInterface(contagemDepoisBuff,true);
                if(Situacao!=Estado.PreparandoOnda)yield break;
                melhorias.OcultarAviso();
                Situacao=Estado.Jogando;
            }
        }
        Encerrar(true);
    }
    IEnumerator EsperarInterface(float segundos,bool contagem)
    {
        esperaInterface=Mathf.Max(0,segundos);
        while(esperaInterface>0)
        {
            if(contagem)melhorias.Aviso($"Melhoria aplicada: {melhorias.UltimaEscolha}\nPróxima onda em {Mathf.CeilToInt(esperaInterface)}");
            yield return null;
            // Pause manual suspende ondas; timeScale de uma interface nao bloqueia seu relogio.
            if(!GamePause.Pausado)esperaInterface=Mathf.Max(0,esperaInterface-Time.unscaledDeltaTime);
        }
    }

    bool TentarSpawn(EnemyAI prefab)
    {
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(jogador.transform.position, out var target, 2, NavMesh.AllAreas)) return false;
        int start = Random.Range(0, spawnPoints.Length);
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            var point = spawnPoints[(start + i) % spawnPoints.Length];
            if (point == null || !NavMesh.SamplePosition(point.position, out var hit, 2, NavMesh.AllAreas)) continue;
            if (Vector3.Distance(hit.position, jogador.transform.position) < distanciaSegura) continue;
            Vector3 position = hit.position + Vector3.up * 0.06f;
            if (Physics.CheckCapsule(position + Vector3.up * 0.5f, position + Vector3.up * 1.5f, 0.43f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (!NavMesh.CalculatePath(hit.position, target.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            var instance = Instantiate(prefab, position, Quaternion.identity);
            instance.ConfigurarOnda(OndaAtual);
            instance.GetComponent<Vida>().aoMorrer.AddListener(()=>ContarEliminado(instance));
            vivos.Add(instance);
            return true;
        }
        return false;
    }

    void Perder() { Encerrar(false); }
    void ContarEliminado(EnemyAI enemy)
    {
        if(Situacao!=Estado.Jogando)return;
        Eliminados++;ultimaEliminacao=enemy.transform.position;
        if(coracaoPrefab==null||chanceCoracao<=0||(chanceCoracao<1&&Random.value>=chanceCoracao))return;
        if(NavMesh.SamplePosition(ultimaEliminacao,out var hit,1.5f,NavMesh.AllAreas))
            Instantiate(coracaoPrefab,hit.position+Vector3.up*.7f,Quaternion.identity).Configurar(this);
    }
    public void EscolherBuff(int indice)
    {
        if(Situacao==Estado.EscolhendoBuff&&melhorias!=null&&!jogador.Vida.EstaMorto)melhorias.Escolher(indice);
    }
    public void ConfirmarBuff()
    {
        if(Situacao!=Estado.EscolhendoBuff||melhorias==null||jogador.Vida.EstaMorto||!melhorias.Confirmar())return;
        esperaInterface=Mathf.Max(0,contagemDepoisBuff);ProximaOndaEm=Time.time+esperaInterface;
        Situacao=Estado.PreparandoOnda;
        GamePause.BloquearAteSoltar();Comandos(true);
    }
    void Encerrar(bool venceu)
    {
        if (Situacao == Estado.Inicio || Situacao == Estado.Vitoria || Situacao == Estado.Derrota) return;
        ProximaOndaEm=Time.time;esperaInterface=0;
        if(venceu && saida!=null && saida.Configurada)
        {
            Situacao=Estado.Explorando;Surgindo=false;melhorias.Cancelar();StopAllCoroutines();
            saida.Liberar(Eliminados>0?ultimaEliminacao:jogador.transform.position);Comandos(true);return;
        }
        Situacao = venceu ? Estado.Vitoria : Estado.Derrota;
        Comandos(false);
        jogador.Vida.aceitaDano = false;
        Surgindo = false;
        if (melhorias != null) melhorias.Cancelar();
        foreach (var ai in vivos) if (ai != null) ai.Desarmar();
        StopAllCoroutines();
    }

    public void Reiniciar()
    {
        var flow=FindFirstObjectByType<GameFlow>();
        if(flow!=null&&!flow.menu) {flow.ReiniciarPartida();return;}
        Time.timeScale = 1;
        int index = gameObject.scene.buildIndex;
        if (index < 0) { Debug.LogError("Cena fora dos Build Settings; execute Prepare Survival Game.", this); return; }
        SceneManager.LoadScene(index);
    }
    void OnDestroy()
    {
        if (jogador == null) return;
        var life = jogador.Vida;
        if (life != null) life.aoMorrer.RemoveListener(Perder);
    }
}
