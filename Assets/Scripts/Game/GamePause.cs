using UnityEngine;

[DefaultExecutionOrder(-900)]
public class GamePause : MonoBehaviour
{
    public static bool Pausado { get; private set; }
    static int liberarFrame = -1;
    public static bool BloqueiaComandos => Pausado || Time.timeScale<=0 || (Application.isPlaying && Time.frameCount<=liberarFrame);
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Pausado=false; liberarFrame=-1; }
    public static void Definir(bool value)
    {
        Pausado=value; Time.timeScale=value?0:1; liberarFrame=Time.frameCount+1;
    }
    void OnDestroy() { Definir(false); }
}
