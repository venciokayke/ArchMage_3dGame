using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

// uGUI compartilhado por menu, pausa e partida; logica de ondas/buffs permanece nos donos atuais.
public class GameInterface : MonoBehaviour
{
    public GameFlow fluxo;
    GameObject home,select,settings,pause,result,hud;
    UnityEngine.UI.Text status,health,skills,buffs,summary,selection;
    UnityEngine.UI.Image hpFill,staminaFill;
    readonly UnityEngine.UI.Image[] cooldowns=new UnityEngine.UI.Image[3];
    WaveManager manager;
    PlayerCombat combat;
    PlayerMovement movement;
    int classe;
    float started,finished;
    bool ended;
    public static readonly Color Ouro=new Color(0.86f,0.69f,0.36f);
    public static GameObject Box(string name,Transform parent,Vector2 min,Vector2 max,Color? color=null)
    {
        var item=new GameObject(name,typeof(RectTransform));item.transform.SetParent(parent,false);
        var rect=item.GetComponent<RectTransform>();rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=rect.offsetMax=Vector2.zero;
        if(color.HasValue)item.AddComponent<UnityEngine.UI.Image>().color=color.Value;
        return item;
    }
    public static UnityEngine.UI.Text Text(Transform parent,string value,int size,Vector2 min,Vector2 max)
    {
        var label=Box("Text",parent,min,max).AddComponent<UnityEngine.UI.Text>();label.text=value;
        label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");label.fontSize=size;label.color=Ouro;label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;
        return label;
    }
    public static UnityEngine.UI.Button Button(Transform parent,string label,float y,UnityEngine.Events.UnityAction action)
    {
        var item=Box(label,parent,new Vector2(0.2f,y),new Vector2(0.8f,y+0.085f),new Color(0.13f,0.12f,0.16f));
        var button=item.AddComponent<UnityEngine.UI.Button>();var colors=button.colors;colors.highlightedColor=Ouro;colors.selectedColor=Ouro;button.colors=colors;
        Text(item.transform,label,24,Vector2.zero,Vector2.one);button.onClick.AddListener(action);return button;
    }
    GameObject Panel(string name,string title)
    {
        var panel=Box(name,transform,Vector2.zero,Vector2.one,new Color(0.025f,0.025f,0.045f,0.94f));
        Text(panel.transform,title,42,new Vector2(0.1f,0.78f),new Vector2(0.9f,0.94f));panel.SetActive(false);return panel;
    }
    void Start()
    {
        if(fluxo==null) { Debug.LogError("Interface sem fluxo.",this);enabled=false;return; }
        var canvas=gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=200;
        var scale=gameObject.AddComponent<UnityEngine.UI.CanvasScaler>();scale.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scale.referenceResolution=new Vector2(1280,720);scale.matchWidthOrHeight=0.5f;
        gameObject.AddComponent<UnityEngine.UI.GraphicRaycaster>();
        if(EventSystem.current==null)new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
        if(fluxo.menu) BuildMenu();else BuildArena();
        BuildSettings();
    }
    void BuildMenu()
    {
        home=Panel("MainMenu","UNDERDOG 3D");home.GetComponent<UnityEngine.UI.Image>().color=new Color(0.02f,0.02f,0.04f,0.30f);home.SetActive(true);
        Button(home.transform,"Jogar",0.56f,()=>Show(select));Button(home.transform,"Configurações",0.44f,()=>Show(settings));
        var credits=Panel("Credits","CRÉDITOS");Text(credits.transform,fluxo.definicao.creditos,24,new Vector2(0.12f,0.28f),new Vector2(0.88f,0.73f));Button(credits.transform,"Voltar",0.1f,()=>Show(home));
        Button(home.transform,"Créditos",0.32f,()=>Show(credits));Button(home.transform,"Sair",0.20f,()=>Application.Quit());
        select=Panel("ClassSelection","ESCOLHA SEU CAMINHO");select.GetComponent<UnityEngine.UI.Image>().color=new Color(0.02f,0.02f,0.04f,0.45f);
        Button(select.transform,"Mago",0.57f,()=>Choose(0));Button(select.transform,"Guerreiro",0.45f,()=>Choose(1));
        selection=Text(select.transform,"",22,new Vector2(0.15f,0.25f),new Vector2(0.85f,0.43f));Choose(0);
        Button(select.transform,"Iniciar partida",0.14f,()=>fluxo.Jogar(classe));Button(select.transform,"Voltar",0.03f,()=>Show(home));
    }
    void Choose(int value)
    {
        classe=value;var prefab=value==0?fluxo.definicao.mago:fluxo.definicao.guerreiro;
        var hp=prefab.GetComponent<Vida>();var speed=prefab.GetComponent<PlayerMovement>().velocidade;
        selection.text=(value==0?"MAGO • Projétil / Explosão / Rajada":"GUERREIRO • Combo / Circular / Golpe pesado")+$"\n{hp.vidaMaxima:0} HP • velocidade {speed:0.#} • resistência {hp.reducaoDano:P0}";
    }
    void Show(GameObject target)
    {
        foreach(Transform child in transform)if(child.gameObject!=hud)child.gameObject.SetActive(child.gameObject==target);
        target.SetActive(true);
        var button=target.GetComponentInChildren<UnityEngine.UI.Button>();if(button!=null&&EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
    void BuildSettings()
    {
        settings=Panel("Settings","CONFIGURAÇÕES");
        Text(settings.transform,"Volume geral",24,new Vector2(0.2f,0.64f),new Vector2(0.8f,0.72f));
        var track=Box("MasterVolume",settings.transform,new Vector2(0.25f,0.57f),new Vector2(0.75f,0.61f),Color.gray);
        var slider=track.AddComponent<UnityEngine.UI.Slider>();slider.minValue=0;slider.maxValue=1;slider.value=PlayerPrefs.GetFloat("Underdog.Volume",1);
        var fill=Box("Fill",track.transform,Vector2.zero,Vector2.one,Ouro);slider.fillRect=(RectTransform)fill.transform;
        var handle=Box("Handle",track.transform,Vector2.zero,new Vector2(0.04f,1),Color.white);slider.handleRect=(RectTransform)handle.transform;slider.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();
        AudioListener.volume=slider.value;slider.onValueChanged.AddListener(v=>{AudioListener.volume=v;PlayerPrefs.SetFloat("Underdog.Volume",v);PlayerPrefs.Save();});
        var fullscreen=Button(settings.transform,"",0.44f,()=>{bool full=!Screen.fullScreen;Screen.fullScreen=full;PlayerPrefs.SetInt("Underdog.FullScreen",full?1:0);PlayerPrefs.Save();});
        fullscreen.GetComponentInChildren<UnityEngine.UI.Text>().text="Alternar tela cheia / janela";
        var resolutions=Screen.resolutions.Select(r=>new Vector2Int(r.width,r.height)).Distinct().ToArray();int current=System.Array.FindIndex(resolutions,r=>r.x==Screen.width&&r.y==Screen.height);
        var resolution=Button(settings.transform,$"Resolução {Screen.width}×{Screen.height}",0.32f,()=>{});
        resolution.interactable=resolutions.Length>0;resolution.onClick.AddListener(()=>{current=(current+1)%resolutions.Length;var r=resolutions[current];Screen.SetResolution(r.x,r.y,Screen.fullScreen);resolution.GetComponentInChildren<UnityEngine.UI.Text>().text=$"Resolução {r.x}×{r.y}";PlayerPrefs.SetInt("Underdog.Width",r.x);PlayerPrefs.SetInt("Underdog.Height",r.y);PlayerPrefs.Save();});
        var quality=Button(settings.transform,"Qualidade: "+QualitySettings.names[QualitySettings.GetQualityLevel()],0.20f,()=>{});
        quality.onClick.AddListener(()=>{int level=(QualitySettings.GetQualityLevel()+1)%QualitySettings.names.Length;QualitySettings.SetQualityLevel(level);quality.GetComponentInChildren<UnityEngine.UI.Text>().text="Qualidade: "+QualitySettings.names[level];PlayerPrefs.SetInt("Underdog.Quality",level);PlayerPrefs.Save();});
        Button(settings.transform,"Voltar",0.06f,()=>Show(fluxo.menu?home:pause));
    }
    void BuildArena()
    {
        manager=FindFirstObjectByType<WaveManager>();combat=manager.jogador.GetComponent<PlayerCombat>();movement=manager.jogador.GetComponent<PlayerMovement>();
        hud=Box("HUD",transform,Vector2.zero,Vector2.one);
        health=Text(hud.transform,"",22,new Vector2(0.02f,0.04f),new Vector2(0.25f,0.09f));
        hpFill=Bar(hud.transform,new Vector2(0.02f,0.015f),new Vector2(0.25f,0.04f),new Color(0.65f,0.1f,0.15f));
        staminaFill=Bar(hud.transform,new Vector2(0.02f,0.005f),new Vector2(0.25f,0.015f),new Color(0.2f,0.65f,0.38f));
        status=Text(hud.transform,"",23,new Vector2(0.25f,0.92f),new Vector2(0.75f,0.99f));
        skills=Text(hud.transform,"",21,new Vector2(0.30f,0.04f),new Vector2(0.98f,0.13f));
        for(int i=0;i<3;i++)
        {
            cooldowns[i]=Bar(hud.transform,new Vector2(0.32f+i*0.22f,0.02f),new Vector2(0.51f+i*0.22f,0.035f),Ouro);
            var icon=Box("AbilityIcon",hud.transform,new Vector2(0.39f+i*0.22f,0.13f),new Vector2(0.43f+i*0.22f,0.19f),Ouro).GetComponent<UnityEngine.UI.Image>();icon.sprite=GameIcons.Get(combat.CorpoACorpo?i==0?0:i==1?4:5:i==0?2:i==1?4:0);icon.preserveAspect=true;icon.raycastTarget=false;
        }
        buffs=Text(hud.transform,"",16,new Vector2(0.72f,0.74f),new Vector2(0.99f,0.93f));
        pause=Panel("Pause","PAUSA");Button(pause.transform,"Continuar",0.59f,Resume);Button(pause.transform,"Configurações",0.47f,()=>Show(settings));Button(pause.transform,"Reiniciar",0.35f,Restart);Button(pause.transform,"Menu principal",0.23f,()=>fluxo.Voltar());
        result=Panel("Result","FIM DA PARTIDA");summary=Text(result.transform,"",28,new Vector2(0.15f,0.43f),new Vector2(0.85f,0.76f));Button(result.transform,"Reiniciar",0.27f,Restart);Button(result.transform,"Menu principal",0.13f,()=>fluxo.Voltar());
    }
    static UnityEngine.UI.Image Bar(Transform root,Vector2 min,Vector2 max,Color color)
    {
        var bg=Box("Bar",root,min,max,new Color(0.07f,0.06f,0.09f));var fill=Box("Fill",bg.transform,Vector2.zero,Vector2.one,color).GetComponent<UnityEngine.UI.Image>();
        fill.raycastTarget=false;return fill;
    }
    static void Fill(UnityEngine.UI.Image image,float value){var rect=(RectTransform)image.transform;rect.anchorMax=new Vector2(Mathf.Clamp01(value),1);}
    void Resume(){GamePause.Definir(false);pause.SetActive(false);settings.SetActive(false);}
    void Restart(){GamePause.Definir(false);manager.Reiniciar();}
    void Update()
    {
        if(manager==null)return;
        if(Input.GetKeyDown(KeyCode.Escape)&&!ended&&(manager.Situacao==WaveManager.Estado.Jogando||manager.Situacao==WaveManager.Estado.EscolhendoBuff))
        {if(GamePause.Pausado)Resume();else {GamePause.Definir(true);Show(pause);} }
        if(manager.Situacao==WaveManager.Estado.Inicio&&!GameFlow.VeioDoMenu) { manager.Iniciar();return; }
        if(started==0&&manager.Situacao==WaveManager.Estado.Jogando)started=Time.time;
        var life=manager.jogador.Vida;health.text=$"VIDA {life.VidaAtual:0} / {life.vidaMaxima:0}";Fill(hpFill,life.VidaAtual/life.vidaMaxima);Fill(staminaFill,movement.StaminaAtual/Mathf.Max(1,movement.staminaMaxima));
        status.text=$"ONDA {manager.OndaAtual}/{manager.ondas.Length} • {manager.Restantes} inimigos"+(manager.ProximaOndaEm>Time.time?$"\nPróxima onda em {manager.ProximaOndaEm-Time.time:0}":"");
        string[] names=combat.CorpoACorpo?new[]{"Combo","Circular","Pesado"}:new[]{"Projétil","Explosão","Rajada"};
        skills.text=string.Join("     ",names.Select((n,i)=>$"{(i==0?"LMB":i==1?"RMB":"Q")} {n} "+(combat.TempoRestante(i)>0?$"{combat.TempoRestante(i):0.0}s":"Pronto")));
        for(int i=0;i<3;i++)Fill(cooldowns[i],1-combat.TempoRestante(i)/Mathf.Max(0.01f,i==0?combat.cooldown:i==1?combat.explosao.cooldown:combat.rajada.cooldown));
        buffs.text=string.Join("\n",System.Enum.GetValues(typeof(TipoBuff)).Cast<TipoBuff>().Where(t=>manager.melhorias.Acumulos(t)>0).Select(t=>$"{t} ×{manager.melhorias.Acumulos(t)}"));
        if(!ended&&(manager.Situacao==WaveManager.Estado.Vitoria||manager.Situacao==WaveManager.Estado.Derrota))
        { ended=true;finished=Time.time;GamePause.Definir(false);Show(result);summary.text=(manager.Situacao==WaveManager.Estado.Vitoria?"VITÓRIA":"GAME OVER")+$"\nOnda {manager.OndaAtual}/{manager.ondas.Length}\n{manager.Eliminados} inimigos eliminados • {finished-started:0}s"; }
    }
}
