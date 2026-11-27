using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

public class WaveManager : MonoBehaviour
{
    public enum Estado { Inicio, Jogando, Vitoria, Derrota, EscolhendoBuff, OndaConcluida, PreparandoOnda, Explorando, ObjetivoConcluido }
    public SurvivalEncounter encontro;
    public bool Continuo => encontro!=null;
    public UnityEvent aoConcluirObjetivo=new UnityEvent();
    public bool ObjetivoAtingido {get;private set;}
    public int EliminadosEspeciais {get;private set;}
    public int EliminadosTotais => Eliminados+EliminadosEspeciais;
    public int Gerados {get;private set;}
    public int Estagio => Continuo?encontro.Estagio(Eliminados):Mathf.Max(0,OndaAtual-1);
    public int Meta => Continuo?encontro.metaEliminacoes:0;
    public int NormaisVivos => ContarVivos(false);
    public int EspeciaisVivos => ContarVivos(true);
    public int ProximoBuff => Continuo&&proximoMarco<encontro.marcosBuff.Length?encontro.marcosBuff[proximoMarco]:0;
    public int RecompensasConcluidas {get;private set;}
    public Vector3 PosicaoUltimaEliminacao => ultimaEliminacao;
    public int RecompensasPendentes
    {
        get {int count=0;if(Continuo)for(int i=proximoMarco;i<encontro.marcosBuff.Length&&encontro.marcosBuff[i]<=Eliminados;i++)count++;return count;}
    }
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
    [Range(0,1)] public float chanceCoracao=.1f;
    public HealthPickup coracaoPrefab;
    public PlayerHp jogador;
    public PlayerBuffs melhorias;
    public Transform[] spawnPoints;
    [Min(0)] public float intervaloOndas = 4;
    [Min(0.1f)] public float intervaloSpawn = 0.7f;
    [Min(1f)] public float distanciaSegura = 6;
    [Header("Intervalo de melhorias (tempo de interface)")]
    [Min(0)] public float avisoOndaConcluida = 1;
    float esperaInterface;
    public float TempoAteProximaOnda => Situacao==Estado.PreparandoOnda?esperaInterface:Mathf.Max(0,ProximaOndaEm-Time.time);
    public Estado Situacao { get; private set; }
    public int OndaAtual { get; private set; }
    public float ProximaOndaEm { get; private set; }
    public int Restantes => NormaisVivos+EspeciaisVivos;
    public bool Surgindo { get; private set; }
    public int Eliminados { get; private set; }
    private readonly List<EnemyAI> vivos = new List<EnemyAI>();
    private PlayerMovement movement;
    private PlayerCombat combat;
    Vector3 ultimaEliminacao;
    sealed class Registro
    {
        public EnemyAI ai;public Vida vida;public bool especial,contado,permitiaEspecial;public EnemySpecialAttack ataque;public UnityAction morreu;
    }
    readonly Dictionary<EnemyAI,Registro> registros=new Dictionary<EnemyAI,Registro>();
    Camera cameraSpawn;
    int proximoMarco,ultimoTipo=-1,repetidos;
    bool pausaRecompensa;

    int ContarVivos(bool especial)
    {
        int count=0;
        foreach(var ai in vivos)
            if(ai!=null&&ai.gameObject.activeInHierarchy&&!ai.GetComponent<Vida>().EstaMorto&&
                (registros.TryGetValue(ai,out var r)?r.especial==especial:!especial))count++;
        return count;
    }
    public bool RegistrarInimigo(EnemyAI ai,bool encontroEspecial=false)
    {
        if(ai==null||ai.gameObject.scene!=gameObject.scene||registros.ContainsKey(ai))return false;
        var life=ai.GetComponent<Vida>();if(life==null||life.EstaMorto)return false;
        var attack=ai.GetComponent<EnemySpecialAttack>();
        if(Continuo&&!encontroEspecial&&attack==null)attack=ai.gameObject.AddComponent<EnemySpecialAttack>();
        var registro=new Registro{ai=ai,vida=life,especial=encontroEspecial,ataque=attack,permitiaEspecial=attack!=null&&attack.habilitado};
        registro.morreu=()=>ContarEliminado(ai);registros.Add(ai,registro);vivos.Add(ai);life.aoMorrer.AddListener(registro.morreu);
        if(Continuo&&!encontroEspecial)
        {
            if(attack!=null) {attack.pesado.ondaMinima=1;attack.investida.ondaMinima=1;attack.rajada.ondaMinima=1;}
            AtualizarEspecial(registro);
        }
        return true;
    }
    void AtualizarEspecial(Registro r)
    {
        r.ai.ConfigurarOnda(Estagio+1);
        if(r.ataque==null)return;
        int marco=r.ai.Tipo==EnemyAI.Comportamento.Flanqueador?encontro.especialRogue:r.ai.Tipo==EnemyAI.Comportamento.Distante?encontro.especialMage:encontro.especialWarrior;
        r.ataque.habilitado=r.permitiaEspecial&&marco>=0&&Eliminados>=marco;
    }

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
        if(Continuo&&!encontro.Validar(out var erro)) {Debug.LogError(erro,this);return;}
        if (basico == null || rapido == null || distante == null || spawnPoints == null || spawnPoints.Length == 0 || (!Continuo&&ondas.Length == 0) ||
            NavMesh.CalculateTriangulation().vertices.Length == 0)
        { Debug.LogError("Partida nao preparada: prefabs, ondas, spawns ou NavMesh ausentes.", this); return; }
        Situacao = Estado.Jogando;
        melhorias.Inicializar(jogador, this);
        GameFlow.RestaurarProgressao(this);
        jogador.Vida.aceitaDano = true;
        Comandos(true);
        cameraSpawn=Camera.main;
        StartCoroutine(Continuo?CombateContinuo():Partida());
    }

    IEnumerator CombateContinuo()
    {
        float spawnEm=Time.time+encontro.atrasoInicial;
        while(Situacao==Estado.Jogando)
        {
            if(GamePause.Pausado) {yield return null;continue;}
            if(RecompensasPendentes>0)
            {
                int marco=encontro.marcosBuff[proximoMarco++];
                yield return RecompensaContinua(marco);
                if(Situacao!=Estado.Jogando)yield break;
                spawnEm=Time.time+encontro.Intervalo(Eliminados);continue;
            }
            if(Eliminados>=Meta)
            {
                ObjetivoAtingido=true;Situacao=Estado.ObjetivoConcluido;Surgindo=false;
                UnderdogAudio.Play(AudioCue.Objective,Vector3.zero);aoConcluirObjetivo.Invoke();yield break;
            }
            OndaAtual=Estagio+1;
            if(Time.time>=spawnEm&&Restantes<encontro.Limite(Eliminados)&&Eliminados+NormaisVivos<Meta)
            {
                var prefab=EscolherArquetipo();Surgindo=true;
                bool spawned=TentarSpawn(prefab);Surgindo=false;
                if(spawned) {Gerados++;spawnEm=Time.time+(Gerados<encontro.quantidadeInicial?Mathf.Min(.5f,encontro.Intervalo(Eliminados)):encontro.Intervalo(Eliminados));}
                else spawnEm=Time.time+.4f;
            }
            yield return null;
        }
    }
    EnemyAI EscolherArquetipo()
    {
        var pesos=encontro.Mistura(Eliminados);
        if(repetidos>=2)
        {
            float outros=pesos.x+pesos.y+pesos.z-(ultimoTipo==0?pesos.x:ultimoTipo==1?pesos.y:pesos.z);
            if(outros>0) {if(ultimoTipo==0)pesos.x=0;else if(ultimoTipo==1)pesos.y=0;else pesos.z=0;}
        }
        float roll=Random.value*(pesos.x+pesos.y+pesos.z);
        int tipo=pesos.x>0&&roll<pesos.x?0:pesos.y>0&&roll<pesos.x+pesos.y?1:pesos.z>0?2:pesos.y>0?1:0;
        return tipo==0?basico:tipo==1?rapido:distante;
    }
    IEnumerator RecompensaContinua(int marco)
    {
        pausaRecompensa=true;GamePause.Recompensa(true);Comandos(false);
        Situacao=Estado.OndaConcluida;melhorias.Aviso($"Melhoria disponível!\n{marco} eliminações");
        yield return EsperarInterface(avisoOndaConcluida);
        if(Situacao!=Estado.OndaConcluida)yield break;
        Situacao=Estado.EscolhendoBuff;
        if(!melhorias.Oferecer(marco)) {Debug.LogError("Recompensa indisponivel; combate mantido suspenso.",this);yield break;}
        while(Situacao==Estado.EscolhendoBuff)yield return null;
        if(Situacao!=Estado.PreparandoOnda)yield break;
        melhorias.OcultarAviso();Situacao=Estado.Jogando;
        if(RecompensasPendentes==0) {LiberarPausaRecompensa();GamePause.BloquearAteSoltar();Comandos(true);}
    }
    void LiberarPausaRecompensa()
    {if(!pausaRecompensa)return;pausaRecompensa=false;GamePause.Recompensa(false);}
    public bool LiberarExploracao()
    {
        if(!ObjetivoAtingido||Situacao!=Estado.ObjetivoConcluido||jogador.Vida.EstaMorto||EspeciaisVivos>0)return false;
        Situacao=Estado.Explorando;return true;
    }
    public bool FinalizarPartida()
    {
        if(!ObjetivoAtingido||jogador.Vida.EstaMorto||EspeciaisVivos>0||(Situacao!=Estado.ObjetivoConcluido&&Situacao!=Estado.Explorando))return false;
        Encerrar(true);return true;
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
                yield return EsperarInterface(avisoOndaConcluida);
                if(Situacao!=Estado.OndaConcluida)yield break;
                Situacao = Estado.EscolhendoBuff;
                if (!melhorias.Oferecer(i + 1)) { Debug.LogError("Nao foi possivel oferecer melhorias.", this); yield break; }
                while (Situacao == Estado.EscolhendoBuff) yield return null;
                if (Situacao != Estado.PreparandoOnda) yield break;
                melhorias.OcultarAviso();
                Situacao=Estado.Jogando;
            }
        }
        Encerrar(true);
    }
    IEnumerator EsperarInterface(float segundos)
    {
        esperaInterface=Mathf.Max(0,segundos);
        while(esperaInterface>0)
        {
            yield return null;
            // Pause manual suspende ondas; timeScale de uma interface nao bloqueia seu relogio.
            if(!GamePause.Pausado)esperaInterface=Mathf.Max(0,esperaInterface-Time.unscaledDeltaTime);
        }
    }

    bool TentarSpawn(EnemyAI prefab)
    {
        if(prefab==null||spawnPoints==null||spawnPoints.Length==0)return false;
        var path = new NavMeshPath();
        if (!NavMesh.SamplePosition(jogador.transform.position, out var target, 2, NavMesh.AllAreas)) return false;
        int start = Random.Range(0, spawnPoints.Length);
        for(int pass=0;pass<(Continuo&&cameraSpawn!=null?2:1);pass++)
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            var point = spawnPoints[(start + i) % spawnPoints.Length];
            if (point == null || !NavMesh.SamplePosition(point.position, out var hit, 2, NavMesh.AllAreas)) continue;
            if (Vector3.Distance(hit.position, jogador.transform.position) < distanciaSegura) continue;
            Vector3 position = hit.position + Vector3.up * 0.06f;
            if(Continuo&&cameraSpawn!=null&&pass==0)
            {var screen=cameraSpawn.WorldToViewportPoint(position+Vector3.up);if(screen.z>0&&screen.x>=0&&screen.x<=1&&screen.y>=0&&screen.y<=1)continue;}
            var body=prefab.GetComponent<CharacterController>();var scale=prefab.transform.lossyScale;
            float radius=body!=null?Mathf.Max(.2f,body.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z))):.43f;
            float height=body!=null?Mathf.Max(radius*2,body.height*Mathf.Abs(scale.y)):2;
            Vector3 center=position+(body!=null?Vector3.Scale(body.center,scale):Vector3.up);
            if (Physics.CheckCapsule(center+Vector3.down*(height/2-radius),center+Vector3.up*(height/2-radius),radius,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
            if (!NavMesh.CalculatePath(hit.position, target.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
            var instance = Instantiate(prefab, position, Quaternion.identity);
            instance.ConfigurarOnda(OndaAtual);
            RegistrarInimigo(instance);
            int tipo=prefab==basico?0:prefab==rapido?1:2;repetidos=tipo==ultimoTipo?repetidos+1:1;ultimoTipo=tipo;
            return true;
        }
        return false;
    }

    void Perder() { Encerrar(false); }
    void ContarEliminado(EnemyAI enemy)
    {
        if(Continuo)
        {
            if(enemy==null||!registros.TryGetValue(enemy,out var r)||r.contado||r.vida==null||!r.vida.EstaMorto||Situacao==Estado.Derrota||Situacao==Estado.Vitoria||Situacao==Estado.Inicio)return;
            r.contado=true;vivos.Remove(enemy);
            if(r.especial)
            {
                EliminadosEspeciais++;var final=GetComponent<FinalEncounter>();
                if(final==null||final.EliteAtual!=enemy||final.CuraGarantida<=0)DroparCoracao(enemy.transform.position);
                return;
            }
        }
        else if(Situacao!=Estado.Jogando)return;
        Eliminados++;ultimaEliminacao=enemy.transform.position;
        if(Continuo)foreach(var ai in vivos)if(ai!=null&&registros.TryGetValue(ai,out var r)&&!r.especial&&!r.vida.EstaMorto)AtualizarEspecial(r);
        DroparCoracao(ultimaEliminacao);
    }
    void DroparCoracao(Vector3 origem)
    {
        if(coracaoPrefab==null||chanceCoracao<=0||(chanceCoracao<1&&Random.value>=chanceCoracao))return;
        TentarCriarCoracao(origem,coracaoPrefab.cura);
    }
    public bool TentarCriarCoracao(Vector3 origem,float cura,bool permitirFallback=false)
    {
        if(coracaoPrefab==null||cura<=0)return false;
        bool seguro=HealthPickup.PosicaoSegura(origem,out var posicao);
        if(!seguro&&permitirFallback&&jogador!=null)seguro=HealthPickup.PosicaoSegura(jogador.transform.position,out posicao);
        if(!seguro)return false;
        var heart=Instantiate(coracaoPrefab,posicao,Quaternion.identity);heart.cura=cura;heart.Configurar(this);return true;
    }
    public void EscolherBuff(int indice)
    {
        if(Situacao==Estado.EscolhendoBuff&&melhorias!=null&&!jogador.Vida.EstaMorto)melhorias.Escolher(indice);
    }
    public void ConfirmarBuff()
    {
        if(Situacao!=Estado.EscolhendoBuff||melhorias==null||jogador.Vida.EstaMorto||!melhorias.Confirmar())return;
        esperaInterface=0;ProximaOndaEm=Time.time;
        Situacao=Estado.PreparandoOnda;
        RecompensasConcluidas++;
        if(!Continuo||RecompensasPendentes==0) {LiberarPausaRecompensa();GamePause.BloquearAteSoltar();Comandos(true);}
    }
    void Encerrar(bool venceu)
    {
        if (Situacao == Estado.Inicio || Situacao == Estado.Vitoria || Situacao == Estado.Derrota) return;
        ProximaOndaEm=Time.time;esperaInterface=0;
        LiberarPausaRecompensa();
        if(venceu && !Continuo && saida!=null && saida.Configurada)
        {
            Situacao=Estado.Explorando;Surgindo=false;melhorias.Cancelar();StopAllCoroutines();
            saida.Liberar(Eliminados>0?ultimaEliminacao:jogador.transform.position);Comandos(true);return;
        }
        Situacao = venceu ? Estado.Vitoria : Estado.Derrota;
        UnderdogAudio.RefreshContext();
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
        GamePause.Limpar();
        int index = gameObject.scene.buildIndex;
        if (index < 0) { Debug.LogError("Cena fora dos Build Settings; execute Prepare Survival Game.", this); return; }
        SceneManager.LoadScene(index);
    }
    void OnDestroy()
    {
        LiberarPausaRecompensa();
        foreach(var registro in registros.Values)if(registro.vida!=null)registro.vida.aoMorrer.RemoveListener(registro.morreu);
        if (jogador == null) return;
        var life = jogador.Vida;
        if (life != null) life.aoMorrer.RemoveListener(Perder);
    }
}
