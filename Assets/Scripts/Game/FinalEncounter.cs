using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent,RequireComponent(typeof(WaveManager))]
public class FinalEncounter : MonoBehaviour
{
    public enum Etapa { Aguardando, Aviso, SemPosicao, EliteVivo, ChavePendente, Concluido, PreparacaoFinal, Cancelado, VitoriaPendente }
    public WaveManager partida;
    public EnemyAI elitePrefab;
    public string nomeElite="Guardiao";
    public Transform[] pontosPreferidos;
    public GameObject avisoPrefab;
    [Min(.2f)] public float tempoAviso=2;
    [Min(1)] public float distanciaSegura=6;
    [Min(8)] public float distanciaMaxima=24;
    [Min(.25f)] public float intervaloTentativa=1;
    [Min(1)] public float recuperarApos=8;
    public bool prepararBatalhaFinal;
    public bool vitoriaAoDerrotar;
    [Header("Recompensas garantidas dos dois primeiros guardioes")]
    [Min(0)] public float curaPrimeiroGuardiao=50,curaSegundoGuardiao=100;
    public float CuraGarantida=>vitoriaAoDerrotar||prepararBatalhaFinal||elitePrefab==null?0:
        elitePrefab.Tipo==EnemyAI.Comportamento.Guerreiro?curaPrimeiroGuardiao:elitePrefab.Tipo==EnemyAI.Comportamento.Flanqueador?curaSegundoGuardiao:0;
    [HideInInspector] public int versaoGuardiao;
    public bool permitirEncerrarTeste=true;
    public UnityEvent aoPrepararBatalhaFinal=new UnityEvent();
    public Etapa Estado {get;private set;}
    public bool Iniciado {get;private set;}
    public bool Concluido {get;private set;}
    public int ElitesGerados {get;private set;}
    public EnemyAI EliteAtual {get;private set;}
    public string Mensagem {get;private set;}
    public bool TesteFinalDisponivel=>prepararBatalhaFinal&&permitirEncerrarTeste&&Estado==Etapa.PreparacaoFinal;
    Vida vidaElite;
    GameObject aviso;
    Vector3 morte;
    float tentarChaveEm,diagnosticoEm;
    float tentarCoracaoEm;
    bool coracaoPendente;
    Coroutine preparo;
    void OnEnable()
    {
        if(partida==null)partida=GetComponent<WaveManager>();
        if(partida.saida!=null)partida.saida.liberarAoConcluirObjetivo=false;
        partida.aoConcluirObjetivo.AddListener(Iniciar);
        if(partida.jogador!=null)partida.jogador.Vida.aoMorrer.AddListener(Cancelar);
        if(EliteAtual!=null){VincularElite();if(vidaElite.EstaMorto)DerrotaElite();}
        else if(Iniciado&&!Concluido&&partida.ObjetivoAtingido&&!partida.jogador.Vida.EstaMorto)preparo=StartCoroutine(Preparar());
    }
    void Start(){if(partida.ObjetivoAtingido)Iniciar();}
    void Iniciar()
    {
        if(Iniciado||!partida.ObjetivoAtingido||partida.jogador.Vida.EstaMorto)return;
        Iniciado=true;UnderdogAudio.RefreshContext();preparo=StartCoroutine(Preparar());
    }
    IEnumerator Preparar()
    {
        Estado=Etapa.Aviso;Mensagem="Objetivo concluido! Uma presenca poderosa se aproxima...";
        if(prepararBatalhaFinal)
        {
            yield return new WaitForSeconds(Mathf.Max(.2f,tempoAviso));
            if(partida.jogador.Vida.EstaMorto)yield break;
            Estado=Etapa.PreparacaoFinal;Concluido=true;Mensagem="Boss ainda nao implementado • modo de teste: Esc para reiniciar ou voltar ao menu";
            aoPrepararBatalhaFinal.Invoke();preparo=null;yield break;
        }
        float inicio=Time.time;diagnosticoEm=Time.time+Mathf.Max(1,recuperarApos);
        while(!partida.jogador.Vida.EstaMorto&&!Concluido&&EliteAtual==null)
        {
            if(GamePause.Suspenso){yield return null;continue;}
            bool recuperar=Time.time-inicio>=Mathf.Max(1,recuperarApos);
            if(elitePrefab!=null&&EscolherPosicao(recuperar,out var point))
            {
                Estado=Etapa.Aviso;Mensagem="Uma presenca poderosa se aproxima • "+nomeElite;
                if(avisoPrefab!=null)aviso=Instantiate(avisoPrefab,point,Quaternion.identity);
                yield return new WaitForSeconds(Mathf.Max(.2f,tempoAviso));
                LimparAviso();
                if(partida.jogador.Vida.EstaMorto)yield break;
                if(PosicaoValida(point,recuperar,out point))
                {
                    var enemy=Instantiate(elitePrefab,point,Quaternion.identity);
                    if(enemy.gameObject.scene!=gameObject.scene)SceneManager.MoveGameObjectToScene(enemy.gameObject,gameObject.scene);
                    if(partida.RegistrarInimigo(enemy,true))
                    {
                        EliteAtual=enemy;ElitesGerados++;enemy.ConfigurarOnda(5);VincularElite();
                        Estado=Etapa.EliteVivo;Mensagem="Elite presente • "+nomeElite;preparo=null;yield break;
                    }
                    Destroy(enemy.gameObject);Debug.LogError("Elite nao registrado; nova tentativa segura sera feita.",this);
                }
            }
            Estado=Etapa.SemPosicao;Mensagem=elitePrefab==null?"Prefab do elite ausente • verifique a configuracao ou reinicie pelo pause":"Elite aguardando area livre • mova-se para um espaco aberto";
            if(Time.time>=diagnosticoEm){Debug.LogWarning(Mensagem+". NavMesh, distancia, caminho e colisao serao reavaliados; pause permite reiniciar/voltar ao menu.",this);diagnosticoEm=Time.time+Mathf.Max(1,recuperarApos);}
            yield return new WaitForSeconds(Mathf.Max(.25f,intervaloTentativa));
        }
        preparo=null;
    }
    public bool PosicaoValida(Vector3 candidate,bool recuperar,out Vector3 point)
    {
        point=default;if(elitePrefab==null||partida.jogador==null)return false;
        if(!NavMesh.SamplePosition(candidate,out var hit,.8f,NavMesh.AllAreas))return false;
        float distance=Vector3.Distance(hit.position,partida.jogador.transform.position);
        float min=recuperar?3:Mathf.Max(1,distanciaSegura);
        if(distance<min||distance>Mathf.Max(8,distanciaMaxima))return false;
        var body=elitePrefab.GetComponent<CharacterController>();if(body==null)return false;
        var scale=elitePrefab.transform.lossyScale;float radius=body.radius*Mathf.Max(Mathf.Abs(scale.x),Mathf.Abs(scale.z));float height=Mathf.Max(radius*2,body.height*Mathf.Abs(scale.y));
        point=hit.position+Vector3.up*.06f;Vector3 center=point+Vector3.Scale(body.center,scale);
        if(Physics.CheckCapsule(center-Vector3.up*(height/2-radius),center+Vector3.up*(height/2-radius),radius,~0,QueryTriggerInteraction.Ignore))return false;
        var path=new NavMeshPath();
        return NavMesh.SamplePosition(partida.jogador.transform.position,out var player,2,NavMesh.AllAreas)&&NavMesh.CalculatePath(hit.position,player.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete;
    }
    bool EscolherPosicao(bool recuperar,out Vector3 point)
    {
        point=default;float score=float.PositiveInfinity;
        if(pontosPreferidos!=null)foreach(var target in pontosPreferidos)
            if(target!=null&&PosicaoValida(target.position,recuperar,out var candidate))
            {float value=Mathf.Abs(Vector3.Distance(candidate,partida.jogador.transform.position)-10);if(value<score){score=value;point=candidate;}}
        if(!float.IsPositiveInfinity(score))return true;
        if(!recuperar)return false;
        for(int radius=6;radius<=12;radius+=3)for(int i=0;i<16;i++)
        {
            float angle=i*Mathf.PI/8;
            if(PosicaoValida(partida.jogador.transform.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*radius,true,out point))return true;
        }
        return false;
    }
    void VincularElite()
    {
        if(vidaElite!=null)vidaElite.aoMorrer.RemoveListener(DerrotaElite);
        vidaElite=EliteAtual.GetComponent<Vida>();vidaElite.aoMorrer.AddListener(DerrotaElite);
    }
    void DerrotaElite()
    {
        if(Concluido||vidaElite==null||!vidaElite.EstaMorto||partida.jogador.Vida.EstaMorto)return;
        Concluido=true;morte=EliteAtual.transform.position;Estado=vitoriaAoDerrotar?Etapa.VitoriaPendente:Etapa.ChavePendente;
        Mensagem=vitoriaAoDerrotar?"Guardiao final derrotado!":"Elite derrotado! Preparando a chave da fase...";
        if(!vitoriaAoDerrotar&&(elitePrefab.Tipo==EnemyAI.Comportamento.Guerreiro||elitePrefab.Tipo==EnemyAI.Comportamento.Flanqueador))
        {
            if(CuraGarantida>0){coracaoPendente=true;TentarCoracao();}
            partida.melhorias.RecompensarGuardiao(elitePrefab.Tipo==EnemyAI.Comportamento.Guerreiro);
        }
        TentarConclusao();
        UnderdogAudio.RefreshContext();
    }
    void TentarCoracao()
    {
        tentarCoracaoEm=Time.time+Mathf.Max(.25f,intervaloTentativa);
        if(partida.TentarCriarCoracao(morte,CuraGarantida,true)){coracaoPendente=false;return;}
        if(Time.time>=diagnosticoEm){Debug.LogWarning("Coracao garantido pendente: verificar prefab e piso/NavMesh livre; nova tentativa sera feita sem bloquear a chave.",this);diagnosticoEm=Time.time+Mathf.Max(1,recuperarApos);}
    }
    void TentarConclusao()
    {
        tentarChaveEm=Time.time+Mathf.Max(.25f,intervaloTentativa);
        if(vitoriaAoDerrotar)
        {
            if(partida.FinalizarPartida()){Estado=Etapa.Concluido;return;}
            if(Time.time>=diagnosticoEm){Debug.LogWarning("Vitoria aguardando objetivo, jogador vivo e conclusao dos encontros especiais.",this);diagnosticoEm=Time.time+Mathf.Max(1,recuperarApos);}
            return;
        }
        if(partida.saida!=null&&(partida.Situacao==WaveManager.Estado.Explorando||partida.LiberarExploracao())&&partida.saida.TentarLiberar(morte))
        {Estado=Etapa.Concluido;Mensagem="Elite derrotado • chave disponivel!";return;}
        if(Time.time>=diagnosticoEm){Debug.LogWarning("Chave garantida pendente: procurando piso livre e acessivel perto da morte/jogador/inicio; reiniciar/voltar disponiveis no pause.",this);diagnosticoEm=Time.time+Mathf.Max(1,recuperarApos);}
    }
    void Update()
    {
        if(!Iniciado||GamePause.Suspenso||partida.jogador==null||partida.jogador.Vida.EstaMorto)return;
        if(coracaoPendente&&Time.time>=tentarCoracaoEm)TentarCoracao();
        if((Estado==Etapa.ChavePendente||Estado==Etapa.VitoriaPendente)&&Time.time>=tentarChaveEm)TentarConclusao();
        if(Estado==Etapa.EliteVivo&&EliteAtual!=null&&!EliteAtual.gameObject.activeSelf)
        {Debug.LogWarning("Elite desativado sem morte; reativando a mesma instancia, sem nova chave.",this);EliteAtual.gameObject.SetActive(true);}
        if(Estado==Etapa.EliteVivo&&EliteAtual==null)
        {
            if(vidaElite!=null)vidaElite.aoMorrer.RemoveListener(DerrotaElite);vidaElite=null;
            Debug.LogWarning("Elite removido sem morte valida; recuperando o mesmo encontro sem conceder chave.",this);
            if(preparo==null)preparo=StartCoroutine(Preparar());
        }
    }
    public bool EncerrarTesteFinal()
    {
        if(!TesteFinalDisponivel||partida.jogador.Vida.EstaMorto||GamePause.Pausado)return false;
        var flow=FindFirstObjectByType<GameFlow>();if(flow==null)return false;
        Debug.Log("Fim EXPLICITO do teste de preparacao; nao representa vitoria nem boss implementado.");flow.Voltar();return true;
    }
    void LimparAviso(){if(aviso!=null)Destroy(aviso);aviso=null;}
    void Cancelar(){StopAllCoroutines();preparo=null;LimparAviso();Estado=Etapa.Cancelado;Mensagem="";}
    void OnDisable()
    {
        StopAllCoroutines();preparo=null;LimparAviso();
        if(partida!=null){partida.aoConcluirObjetivo.RemoveListener(Iniciar);if(partida.jogador!=null)partida.jogador.Vida.aoMorrer.RemoveListener(Cancelar);}
        if(vidaElite!=null)vidaElite.aoMorrer.RemoveListener(DerrotaElite);
    }
}
