using UnityEngine;
using UnityEngine.AI;

public class LevelExit : MonoBehaviour
{
    public WaveManager partida;
    public GameFlow fluxo;
    public string proximaCena;
    public Transform porta, chave;
    public bool tutorial;
    public bool liberarAoConcluirObjetivo=true;
    WaveManager inscrito;
    [Min(0.5f)] public float alcanceChave=1.5f;
    [Min(1)] public float alcancePorta=3;
    public bool Configurada => partida!=null && fluxo!=null && porta!=null && chave!=null && !string.IsNullOrWhiteSpace(proximaCena);
    public bool Liberada {get;private set;}
    public bool ComChave {get;private set;}
    public string FaseDaChave {get;private set;}
    Vector3 baseChave, inicio;
    int etapa;
    bool carregando;
    public string Objetivo {get;private set;}
    void OnEnable(){Vincular();}
    void Vincular()
    {
        if(inscrito==partida)return;
        if(inscrito!=null)inscrito.aoConcluirObjetivo.RemoveListener(ReceberObjetivo);
        inscrito=partida;if(inscrito!=null)inscrito.aoConcluirObjetivo.AddListener(ReceberObjetivo);
    }
    void OnDisable(){if(inscrito!=null)inscrito.aoConcluirObjetivo.RemoveListener(ReceberObjetivo);inscrito=null;}
    void ReceberObjetivo()
    {
        if(liberarAoConcluirObjetivo&&Configurada&&partida.EspeciaisVivos==0&&partida.LiberarExploracao())Liberar(partida.PosicaoUltimaEliminacao);
    }

    void Start()
    {
        Vincular();
        if(!Configurada) {Debug.LogError("Saida incompleta: configure partida, fluxo, porta, chave e proxima cena.",this);return;}
        chave.gameObject.SetActive(false);inicio=partida.jogador.transform.position;
    }
    public void Liberar(Vector3 ultimaPosicao)
    {
        TentarLiberar(ultimaPosicao);
    }
    public bool TentarLiberar(Vector3 ultimaPosicao)
    {
        if(!Configurada||partida.jogador.Vida.EstaMorto)return false;
        if(Liberada)return true;
        var origin=partida.jogador.transform.position;
        var path=new NavMeshPath();
        if(!NavMesh.SamplePosition(origin,out var player,2,NavMesh.AllAreas))return false;
        bool encontrou=false;
        foreach(var candidate in new[]{ultimaPosicao,origin,inicio})
            if(HealthPickup.PosicaoSegura(candidate,out var point)&&NavMesh.SamplePosition(point,out var hit,2,NavMesh.AllAreas)&&
                NavMesh.CalculatePath(player.position,hit.position,NavMesh.AllAreas,path)&&path.status==NavMeshPathStatus.PathComplete)
            {origin=point;encontrou=true;break;}
        if(!encontrou)return false;
        FaseDaChave=gameObject.scene.path;baseChave=origin;chave.position=baseChave;chave.gameObject.SetActive(true);
        Liberada=true;Objetivo="Encontro concluído! Recolha a chave dourada.";
        return true;
    }
    void Update()
    {
        if(!Configurada || GamePause.BloqueiaComandos || partida.jogador.Vida.EstaMorto)return;
        if(partida.Situacao==WaveManager.Estado.Jogando && tutorial) AtualizarTutorial();
        if(!Liberada || partida.Situacao!=WaveManager.Estado.Explorando)return;
        var position=partida.jogador.transform.position;
        if(!ComChave)
        {
            chave.position=baseChave+Vector3.up*(Mathf.Sin(Time.time*2.5f)*0.12f);chave.Rotate(Vector3.up,65*Time.deltaTime,Space.World);
            if(Perto(position,chave.position,alcanceChave)) {ComChave=true;chave.gameObject.SetActive(false);UnderdogAudio.Play(AudioCue.KeyPickup,chave.position);UnderdogAudio.Play(AudioCue.DoorUnlock,porta.position);}
        }
        if(ComChave)Objetivo=Perto(position,porta.position,alcancePorta)?"Porta desbloqueada • E — abrir e continuar":"Chave recolhida! Porta desbloqueada. Vá até a saída iluminada.";
        if(ComChave && !carregando && Perto(position,porta.position,alcancePorta) && Input.GetKeyDown(KeyCode.E)) TentarEntrar();
        else if(!ComChave&&Perto(position,porta.position,alcancePorta)&&Input.GetKeyDown(KeyCode.E))UnderdogAudio.Play(AudioCue.DoorLocked,porta.position);
    }
    public bool TentarEntrar()
    {
        if(!Configurada || carregando || !ComChave || FaseDaChave!=partida.gameObject.scene.path || GamePause.BloqueiaComandos || partida.jogador.Vida.EstaMorto ||
            !Perto(partida.jogador.transform.position,porta.position,alcancePorta))return false;
        var soundPoint=porta.position;carregando=fluxo.Avancar(proximaCena,partida);if(carregando)UnderdogAudio.Play(AudioCue.DoorOpen,soundPoint);return carregando;
    }
    void AtualizarTutorial()
    {
        var player=partida.jogador;var movement=player.GetComponent<PlayerMovement>();var combat=player.GetComponent<PlayerCombat>();
        switch(etapa)
        {
            case 0: Objetivo="WASD — mover • Mouse — mirar independentemente";if(Vector3.Distance(inicio,player.transform.position)>2)etapa++;break;
            case 1: Objetivo="Shift — dash para escapar • respeita paredes";if(movement.EstaDashando)etapa++;break;
            case 2: Objetivo="Ctrl + WASD — correr • observe o fôlego";if(movement.Correndo)etapa++;break;
            case 3: Objetivo="Clique esquerdo — ataque principal";if(combat.TempoRestante(0)>0)etapa++;break;
            case 4: Objetivo="Clique direito — ataque em área";if(combat.TempoRestante(1)>0)etapa++;break;
            case 5: Objetivo="Q — habilidade especial • Escape — pausa";if(combat.TempoRestante(2)>0)etapa++;break;
            default: Objetivo=partida.Continuo?$"Elimine {partida.Meta} inimigos. Escolha melhorias nos marcos.\nAo final, recolha a chave e use E na porta iluminada.":$"Conclua {(partida.ondas.Length==1?"a onda":$"as {partida.ondas.Length} ondas")}, escolha uma melhoria e confirme.\nAo final, recolha a chave e use E na porta iluminada.";break;
        }
    }
    static bool Perto(Vector3 a,Vector3 b,float alcance)=>Mathf.Abs(a.y-b.y)<3 && Vector3.ProjectOnPlane(a-b,Vector3.up).sqrMagnitude<=alcance*alcance;
}
