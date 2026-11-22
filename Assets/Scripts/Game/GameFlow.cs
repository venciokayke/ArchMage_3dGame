using System.Collections;
using Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

[DefaultExecutionOrder(-1000)]
public class GameFlow : MonoBehaviour
{
    public GameDefinition definicao;
    public bool menu;
    public static int Classe { get; private set; }
    public static bool VeioDoMenu { get; private set; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Classe=0; VeioDoMenu=false; }
    void Awake()
    {
        GamePause.Definir(false);
        AudioListener.volume=Mathf.Clamp01(PlayerPrefs.GetFloat("Underdog.Volume",1));
        if(PlayerPrefs.HasKey("Underdog.Quality"))QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("Underdog.Quality"),0,QualitySettings.names.Length-1));
        if(PlayerPrefs.HasKey("Underdog.Width"))Screen.SetResolution(Mathf.Max(640,PlayerPrefs.GetInt("Underdog.Width")),Mathf.Max(360,PlayerPrefs.GetInt("Underdog.Height")),PlayerPrefs.GetInt("Underdog.FullScreen",1)==1);
        else if(PlayerPrefs.HasKey("Underdog.FullScreen"))Screen.fullScreen=PlayerPrefs.GetInt("Underdog.FullScreen")==1;
        if(menu)return;
        var manager=FindFirstObjectByType<WaveManager>();
        if(manager==null||definicao==null)return;
        if(Classe==1)
        {
            if(definicao.guerreiro==null) { Debug.LogError("Guerreiro nao configurado.",this);return; }
            var old=manager.jogador;
            var replacement=Instantiate(definicao.guerreiro,old.transform.position,old.transform.rotation);
            old.gameObject.SetActive(false);
            foreach(var camera in FindObjectsOfType<CinemachineVirtualCamera>())
            {
                if(camera.Follow!=null&&camera.Follow.IsChildOf(old.transform))camera.Follow=replacement.transform;
                if(camera.LookAt!=null&&camera.LookAt.IsChildOf(old.transform))camera.LookAt=replacement.transform;
            }
            manager.jogador=replacement;
            Destroy(old.gameObject);
        }
    }
    IEnumerator Start()
    {
        if(!menu&&VeioDoMenu) { yield return null; FindFirstObjectByType<WaveManager>()?.Iniciar(); }
    }
    public void Jogar(int classe)
    {
        if(definicao==null||classe<0||classe>1||!Application.CanStreamedLevelBeLoaded(definicao.cenaArena)) { Debug.LogError("Arena ausente nos Build Settings.",this);return; }
        Classe=classe;VeioDoMenu=true;GamePause.Definir(false);SceneManager.LoadScene(definicao.cenaArena);
    }
    public void Voltar()
    {
        if(definicao==null||!Application.CanStreamedLevelBeLoaded(definicao.cenaMenu)) { Debug.LogError("Menu ausente nos Build Settings.",this);return; }
        VeioDoMenu=false;Classe=0;GamePause.Definir(false);SceneManager.LoadScene(definicao.cenaMenu);
    }
}
