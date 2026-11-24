using UnityEngine;

[DefaultExecutionOrder(-900)]
public class GamePause : MonoBehaviour
{
    public static bool Pausado { get; private set; }
    public static bool EmRecompensa {get;private set;}
    public static bool Suspenso => Pausado||EmRecompensa;
    static float escalaAntesRecompensa=1;
    static int liberarFrame = -1;
    static readonly ReleaseInputGate retorno=new ReleaseInputGate();
    static bool aguardandoSoltura;
    public static bool BloqueiaComandos => Suspenso||Time.timeScale<=0||(Application.isPlaying&&Time.frameCount<=liberarFrame);
    public static bool BloqueiaCombate
    {
        get
        {
            if(BloqueiaComandos)return true;
            if(Application.isPlaying&&aguardandoSoltura)
            {if(!retorno.Atualizar(Time.unscaledTime,Time.frameCount,ReleaseInputGate.Pressionado()))return true;aguardandoSoltura=false;}
            return false;
        }
    }
    public static void BloquearAteSoltar(){retorno.Reiniciar(Time.unscaledTime,0);aguardandoSoltura=true;liberarFrame=Time.frameCount+1;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Pausado=false;EmRecompensa=false;escalaAntesRecompensa=1; liberarFrame=-1; aguardandoSoltura=false; }
    public static void Definir(bool value)
    {
        Pausado=value; Time.timeScale=Suspenso?0:1; liberarFrame=Time.frameCount+1;
    }
    public static void Recompensa(bool value)
    {
        if(EmRecompensa==value)return;
        if(value)escalaAntesRecompensa=Time.timeScale>0?Time.timeScale:1;
        EmRecompensa=value;Time.timeScale=Suspenso?0:escalaAntesRecompensa;
    }
    public static void Limpar(){EmRecompensa=false;escalaAntesRecompensa=1;Definir(false);}
    void OnDestroy() { Limpar(); }
}
