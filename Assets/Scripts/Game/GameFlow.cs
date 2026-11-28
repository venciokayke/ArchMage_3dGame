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
    static int[] buffsEntreMapas;
    static float vidaEntreMapas;
    static string primeiraCena;
    public static int EliminadosAnteriores {get;private set;}
    bool trocandoCena;
    public static void LimparProgressao() {buffsEntreMapas=null;vidaEntreMapas=0;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Classe=0; VeioDoMenu=false;primeiraCena=null;EliminadosAnteriores=0;LimparProgressao(); }
    void Awake()
    {
        GamePause.Limpar();
        UnderdogAudio.RefreshVolumes();
        if(PlayerPrefs.HasKey("Underdog.Quality"))QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("Underdog.Quality"),0,QualitySettings.names.Length-1));
        if(PlayerPrefs.HasKey("Underdog.Width"))Screen.SetResolution(Mathf.Max(640,PlayerPrefs.GetInt("Underdog.Width")),Mathf.Max(360,PlayerPrefs.GetInt("Underdog.Height")),PlayerPrefs.GetInt("Underdog.FullScreen",1)==1);
        else if(PlayerPrefs.HasKey("Underdog.FullScreen"))Screen.fullScreen=PlayerPrefs.GetInt("Underdog.FullScreen")==1;
        if(menu) {LimparProgressao();EliminadosAnteriores=0;return;}
        var manager=FindFirstObjectByType<WaveManager>();
        if(manager==null||definicao==null)return;
        var prefab=Classe==1?definicao.guerreiro:definicao.mago;
        if(prefab==null){Debug.LogError("Prefab da classe selecionada nao configurado.",this);return;}
        if(manager.jogador!=null)
        {
            var old=manager.jogador;
            var replacement=Instantiate(prefab,old.transform.position,old.transform.rotation);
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
        LimparProgressao();EliminadosAnteriores=0;primeiraCena=definicao.cenaArena;
        Classe=classe;VeioDoMenu=true;GamePause.Limpar();SceneManager.LoadScene(definicao.cenaArena);
    }
    public bool Avancar(string cena,WaveManager partida)
    {
        if(trocandoCena || partida==null || partida.jogador.Vida.EstaMorto || partida.Situacao!=WaveManager.Estado.Explorando ||
            string.IsNullOrWhiteSpace(cena) || !Application.CanStreamedLevelBeLoaded(cena))
        {Debug.LogError("Passagem indisponivel: confirme a cena seguinte nos Build Settings.",this);return false;}
        trocandoCena=true;EliminadosAnteriores+=partida.EliminadosTotais;
        buffsEntreMapas=partida.melhorias.ExportarAcumulos();vidaEntreMapas=partida.jogador.Vida.VidaAtual;
        Classe=partida.jogador.GetComponent<PlayerMelee>()!=null?1:0;
        if(string.IsNullOrEmpty(primeiraCena))primeiraCena=gameObject.scene.path;
        VeioDoMenu=true;GamePause.Limpar();GamePause.BloquearAteSoltar();SceneManager.LoadScene(cena);return true;
    }
    public static void RestaurarProgressao(WaveManager partida)
    {
        if(buffsEntreMapas==null)return;
        partida.melhorias.RestaurarAcumulos(buffsEntreMapas);partida.jogador.Vida.RestaurarVida(vidaEntreMapas);
        LimparProgressao();
    }
    public void ReiniciarPartida()
    {
        string destino=string.IsNullOrEmpty(primeiraCena)?gameObject.scene.path:primeiraCena;
        if(!Application.CanStreamedLevelBeLoaded(destino)) {Debug.LogError("Cena inicial fora dos Build Settings.",this);return;}
        LimparProgressao();EliminadosAnteriores=0;VeioDoMenu=true;GamePause.Limpar();SceneManager.LoadScene(destino);
    }
    public void Voltar()
    {
        if(definicao==null||!Application.CanStreamedLevelBeLoaded(definicao.cenaMenu)) { Debug.LogError("Menu ausente nos Build Settings.",this);return; }
        LimparProgressao();EliminadosAnteriores=0;primeiraCena=null;VeioDoMenu=false;Classe=0;GamePause.Limpar();SceneManager.LoadScene(definicao.cenaMenu);
    }
}
