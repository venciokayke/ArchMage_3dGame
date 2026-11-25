using UnityEngine;
using UnityEngine.AI;

public class HealthPickup : MonoBehaviour
{
    [Min(1)] public float cura=25;
    [Min(.2f)] public float alcance=1.25f;
    [Min(1)] public float duracao=45;
    [Min(0)] public float rotacao=35;
    [Min(0)] public float flutuacao=.12f;
    public HealingFeedback efeitoColeta;
    [HideInInspector] public int versaoVisual;
    public AudioClip somColeta;
    [Range(0,1)] public float volume=.65f;
    public bool Consumido {get;private set;}
    WaveManager partida;
    Vector3 origem;
    Camera cameraJogo;
    float restante;
    public void Configurar(WaveManager manager)
    {partida=manager;origem=transform.position;restante=duracao;cameraJogo=Camera.main;}
    void Start(){if(partida==null)Configurar(FindFirstObjectByType<WaveManager>());}
    public static bool PosicaoSegura(Vector3 morte,out Vector3 posicao)
    {
        posicao=default;
        if(!NavMesh.SamplePosition(morte,out var inicio,1.5f,NavMesh.AllAreas))return false;
        for(int i=0;i<9;i++)
        {
            float angle=(i-1)*Mathf.PI/4;var offset=i==0?Vector3.zero:new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*.8f;
            if(!NavMesh.SamplePosition(inicio.position+offset,out var hit,.4f,NavMesh.AllAreas)||NavMesh.Raycast(inicio.position,hit.position,out _,NavMesh.AllAreas))continue;
            var point=hit.position+Vector3.up*.8f;bool blocked=false;
            foreach(var c in Physics.OverlapSphere(point,.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(c.GetComponentInParent<Vida>()==null){blocked=true;break;}
            if(!blocked){posicao=point;return true;}
        }
        return false;
    }
    bool GameplayAtivo => partida!=null && (partida.Situacao==WaveManager.Estado.Jogando||partida.Situacao==WaveManager.Estado.PreparandoOnda||partida.Situacao==WaveManager.Estado.Explorando||partida.Situacao==WaveManager.Estado.ObjetivoConcluido);
    void Update()
    {
        if(GamePause.Suspenso||!GameplayAtivo)return;
        restante-=Time.deltaTime;if(restante<=0) {Destroy(gameObject);return;}
        transform.position=origem+Vector3.up*(Mathf.Sin(Time.time*2)*flutuacao);
        if(cameraJogo!=null)
            transform.rotation=Quaternion.LookRotation(cameraJogo.transform.position-transform.position,cameraJogo.transform.up)*Quaternion.Euler(0,Time.time*rotacao,Mathf.Sin(Time.time*1.7f)*7);
        TentarColetar();
    }
    public bool TentarColetar()
    {
        if(Consumido||GamePause.BloqueiaComandos||!GameplayAtivo||partida.jogador==null)return false;
        var player=partida.jogador;var vida=player.Vida;
        if(vida.EstaMorto||vida.VidaAtual>=vida.vidaMaxima||Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up).sqrMagnitude>alcance*alcance||Mathf.Abs(player.transform.position.y-transform.position.y)>2)return false;
        var origin=player.transform.position+Vector3.up*.75f;var delta=transform.position-origin;
        foreach(var hit in Physics.RaycastAll(origin,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            if(!hit.transform.IsChildOf(transform)&&hit.collider.GetComponentInParent<Vida>()==null)return false;
        float before=vida.VidaAtual;Consumido=true;vida.Curar(cura);
        if(vida.VidaAtual<=before){Consumido=false;return false;}
        float recuperado=vida.VidaAtual-before;
        if(efeitoColeta!=null)Instantiate(efeitoColeta,player.transform.position,Quaternion.identity).Mostrar(player.transform,recuperado);
        if(somColeta!=null)AudioSource.PlayClipAtPoint(somColeta,player.transform.position,volume);
        Destroy(gameObject);return true;
    }
}
