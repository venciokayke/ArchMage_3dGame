using UnityEngine;

public class HealthPickup : MonoBehaviour
{
    [Min(1)] public float cura=20;
    [Min(.2f)] public float alcance=1.25f;
    [Min(1)] public float duracao=45;
    public bool Consumido {get;private set;}
    WaveManager partida;
    Vector3 origem;
    Camera cameraJogo;
    float restante;
    public void Configurar(WaveManager manager)
    {partida=manager;origem=transform.position;restante=duracao;cameraJogo=Camera.main;}
    bool GameplayAtivo => partida!=null && (partida.Situacao==WaveManager.Estado.Jogando||partida.Situacao==WaveManager.Estado.PreparandoOnda||partida.Situacao==WaveManager.Estado.Explorando||partida.Situacao==WaveManager.Estado.ObjetivoConcluido);
    void Update()
    {
        if(GamePause.Suspenso||!GameplayAtivo)return;
        restante-=Time.deltaTime;if(restante<=0) {Destroy(gameObject);return;}
        transform.position=origem+Vector3.up*(Mathf.Sin(Time.time*3)*.1f);
        if(cameraJogo!=null)
            transform.rotation=Quaternion.LookRotation(cameraJogo.transform.position-transform.position,cameraJogo.transform.up)*Quaternion.Euler(0,Mathf.Sin(Time.time*2)*12,Mathf.Sin(Time.time*1.7f)*7);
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
        float before=vida.VidaAtual;vida.Curar(cura);
        if(vida.VidaAtual<=before)return false;
        Consumido=true;Destroy(gameObject);return true;
    }
}
