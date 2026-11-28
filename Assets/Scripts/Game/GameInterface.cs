using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;

// uGUI compartilhado por menu, pausa e partida; logica de ondas/buffs permanece nos donos atuais.
public class GameInterface : MonoBehaviour
{
    public GameFlow fluxo;
    GameObject home,select,settings,pause,result,hud;
    GameObject credits;
    UnityEngine.UI.ScrollRect creditsScroll;
    UnityEngine.UI.Text status,health,skills,buffs,summary,selection,objective;
    UnityEngine.UI.Image hpFill,staminaFill;
    readonly UnityEngine.UI.Image[] cooldowns=new UnityEngine.UI.Image[3];
    readonly UnityEngine.UI.Text[] skillLabels=new UnityEngine.UI.Text[3];
    readonly UnityEngine.UI.Image[] skillBorders=new UnityEngine.UI.Image[3];
    float feedbackDano,feedbackCura;
    Vida vidaHUD;
    FinalEncounter encontroFinal;
    UnityEngine.UI.Text avisoEncontro;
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
        var item=Box(label,parent,new Vector2(0.36f,y),new Vector2(0.64f,y+0.062f),Color.white);
        var button=item.AddComponent<UnityEngine.UI.Button>();var colors=button.colors;
        colors.normalColor=new Color(0.065f,0.065f,0.09f,0.72f);colors.highlightedColor=new Color(0.28f,0.22f,0.12f,0.88f);colors.selectedColor=colors.highlightedColor;colors.pressedColor=new Color(0.42f,0.32f,0.16f,0.95f);button.colors=colors;
        Border(item.transform,0.45f);
        item.AddComponent<UICardMotion>();
        Text(item.transform,label,20,new Vector2(0.04f,0),new Vector2(0.96f,1));button.onClick.AddListener(()=>{if(button.interactable&&button.GetComponentInParent<BuffSelectionUI>()==null)UnderdogAudio.Play(AudioCue.UIClick,Vector3.zero);action();});return button;
    }
    static GameObject Frame(string name,Transform parent,Vector2 min,Vector2 max)
    {
        var frame=Box(name,parent,min,max,new Color(0.025f,0.028f,0.045f,0.84f));frame.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
        Border(frame.transform,0.5f);return frame;
    }
    static void Border(Transform parent,float alpha)
    {
        // Outline sobre um quad transparente colore tambem o centro; bordas usam tiras reais.
        for(int i=0;i<4;i++)
        {
            bool vertical=i<2;float side=i%2;
            var edge=Box("Border",parent,vertical?new Vector2(side,0):new Vector2(0,side),vertical?new Vector2(side,1):new Vector2(1,side),new Color(Ouro.r,Ouro.g,Ouro.b,alpha));
            ((RectTransform)edge.transform).sizeDelta=vertical?new Vector2(1,0):new Vector2(0,1);edge.GetComponent<UnityEngine.UI.Image>().raycastTarget=false;
        }
    }
    GameObject Panel(string name,string title)
    {
        var panel=Box(name,transform,Vector2.zero,Vector2.one,new Color(0.015f,0.02f,0.035f,0.5f));
        Frame("Surface",panel.transform,new Vector2(0.28f,0.025f),new Vector2(0.72f,0.95f));
        Text(panel.transform,title,30,new Vector2(0.1f,0.79f),new Vector2(0.9f,0.9f));panel.SetActive(false);return panel;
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
        home.transform.Find("Surface").gameObject.SetActive(false);
        if(fluxo.definicao.logo!=null)
        {
            home.GetComponentInChildren<UnityEngine.UI.Text>().gameObject.SetActive(false);
            var logo=Box("UnderdogLogo",home.transform,new Vector2(0.055f,0.66f),new Vector2(0.47f,0.94f)).AddComponent<UnityEngine.UI.Image>();logo.sprite=fluxo.definicao.logo;logo.preserveAspect=true;logo.raycastTarget=false;
        }
        Button(home.transform,"Jogar",0.56f,()=>Show(select));Button(home.transform,"Configurações",0.44f,()=>Show(settings));
        credits=Panel("Credits","CRÉDITOS");
        var creditsSurface=(RectTransform)credits.transform.Find("Surface");creditsSurface.anchorMin=new Vector2(.16f,.025f);creditsSurface.anchorMax=new Vector2(.84f,.95f);
        BuildCredits(credits.transform,fluxo.definicao.creditos);Button(credits.transform,"Voltar",0.1f,()=>Show(home));
        Button(home.transform,"Créditos",0.32f,()=>Show(credits));Button(home.transform,"Sair",0.20f,()=>Application.Quit());
        select=Panel("ClassSelection","ESCOLHA SEU CAMINHO");select.GetComponent<UnityEngine.UI.Image>().color=new Color(0.02f,0.02f,0.04f,0.45f);
        Button(select.transform,"Mago",0.57f,()=>Choose(0));Button(select.transform,"Guerreiro",0.45f,()=>Choose(1));
        selection=Text(select.transform,"",22,new Vector2(0.15f,0.25f),new Vector2(0.85f,0.43f));Choose(0);
        Button(select.transform,"Iniciar partida",0.14f,()=>fluxo.Jogar(classe));Button(select.transform,"Voltar",0.03f,()=>Show(home));
        foreach(var button in home.GetComponentsInChildren<UnityEngine.UI.Button>())
        {var rect=(RectTransform)button.transform;rect.anchorMin=new Vector2(0.12f,rect.anchorMin.y);rect.anchorMax=new Vector2(0.37f,rect.anchorMax.y);}
    }
    void BuildCredits(Transform parent,string value)
    {
        var root=Box("CreditsScroll",parent,new Vector2(.18f,.20f),new Vector2(.82f,.755f));
        creditsScroll=root.AddComponent<UnityEngine.UI.ScrollRect>();creditsScroll.horizontal=false;creditsScroll.vertical=true;
        creditsScroll.movementType=UnityEngine.UI.ScrollRect.MovementType.Clamped;creditsScroll.scrollSensitivity=36;

        var viewport=Box("Viewport",root.transform,Vector2.zero,new Vector2(.95f,1),new Color(0,0,0,0));
        viewport.AddComponent<UnityEngine.UI.RectMask2D>();creditsScroll.viewport=(RectTransform)viewport.transform;
        var content=Box("Content",viewport.transform,new Vector2(0,1),new Vector2(1,1));
        var contentRect=(RectTransform)content.transform;contentRect.pivot=new Vector2(.5f,1);contentRect.sizeDelta=Vector2.zero;
        var layout=content.AddComponent<UnityEngine.UI.VerticalLayoutGroup>();layout.padding=new RectOffset(20,20,18,18);
        layout.childAlignment=TextAnchor.UpperCenter;layout.childControlWidth=true;layout.childControlHeight=true;
        layout.childForceExpandWidth=true;layout.childForceExpandHeight=false;
        var fitter=content.AddComponent<UnityEngine.UI.ContentSizeFitter>();fitter.horizontalFit=UnityEngine.UI.ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit=UnityEngine.UI.ContentSizeFitter.FitMode.PreferredSize;creditsScroll.content=contentRect;

        var textObject=Box("CreditsText",content.transform,new Vector2(0,1),new Vector2(1,1));
        var label=textObject.AddComponent<UnityEngine.UI.Text>();label.text=value;label.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        label.fontSize=22;label.color=Ouro;label.alignment=TextAnchor.UpperCenter;label.horizontalOverflow=HorizontalWrapMode.Wrap;
        label.verticalOverflow=VerticalWrapMode.Overflow;label.lineSpacing=1.12f;label.raycastTarget=false;

        var track=Box("VerticalScrollbar",root.transform,new Vector2(.97f,0),Vector2.one,new Color(.06f,.055f,.075f,.9f));
        var scrollbar=track.AddComponent<UnityEngine.UI.Scrollbar>();scrollbar.direction=UnityEngine.UI.Scrollbar.Direction.BottomToTop;
        scrollbar.numberOfSteps=0;
        var handle=Box("Handle",track.transform,Vector2.zero,Vector2.one,new Color(Ouro.r,Ouro.g,Ouro.b,.9f));
        scrollbar.handleRect=(RectTransform)handle.transform;scrollbar.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();creditsScroll.verticalScrollbar=scrollbar;
        var colors=scrollbar.colors;colors.normalColor=new Color(Ouro.r,Ouro.g,Ouro.b,.8f);colors.highlightedColor=new Color(1,.86f,.58f,1);
        colors.pressedColor=new Color(.72f,.5f,.2f,1);colors.disabledColor=new Color(Ouro.r,Ouro.g,Ouro.b,.35f);scrollbar.colors=colors;
        creditsScroll.verticalScrollbarVisibility=UnityEngine.UI.ScrollRect.ScrollbarVisibility.AutoHide;
    }
    void Choose(int value)
    {
        classe=value;var prefab=value==0?fluxo.definicao.mago:fluxo.definicao.guerreiro;
        var hp=prefab.GetComponent<Vida>();var speed=prefab.GetComponent<PlayerMovement>().velocidade;
        selection.text=(value==0?"MAGO • Projétil / Explosão / Rajada":"GUERREIRO • Combo / Circular / Golpe pesado")+$"\n{hp.vidaMaxima:0} HP • velocidade {speed:0.#} • resistência {hp.reducaoDano:P0}";
    }
    void Show(GameObject target)
    {
        UnderdogAudio.Play(target==home?AudioCue.UIBack:AudioCue.UIOpen,Vector3.zero);
        foreach(Transform child in transform)if(child.gameObject!=hud)child.gameObject.SetActive(child.gameObject==target);
        target.SetActive(true);
        if(target==credits)
        {
            Canvas.ForceUpdateCanvases();UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(creditsScroll.content);
            creditsScroll.content.GetComponent<UnityEngine.UI.ContentSizeFitter>().SetLayoutVertical();Canvas.ForceUpdateCanvases();
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(creditsScroll.content);Canvas.ForceUpdateCanvases();
            creditsScroll.velocity=Vector2.zero;creditsScroll.verticalNormalizedPosition=1;creditsScroll.Rebuild(UnityEngine.UI.CanvasUpdate.PostLayout);
        }
        var button=target.GetComponentInChildren<UnityEngine.UI.Button>();if(button!=null&&EventSystem.current!=null)EventSystem.current.SetSelectedGameObject(button.gameObject);
    }
    void BuildSettings()
    {
        settings=Panel("Settings","CONFIGURAÇÕES");
        var labels=new[]{"Geral","Música","Efeitos","Ambiente","Interface"};
        foreach(AudioBus bus in System.Enum.GetValues(typeof(AudioBus)))VolumeSlider(bus,labels[(int)bus],.71f-(int)bus*.078f);
        var fullscreen=Button(settings.transform,"",0.29f,()=>{bool full=!Screen.fullScreen;Screen.fullScreen=full;PlayerPrefs.SetInt("Underdog.FullScreen",full?1:0);PlayerPrefs.Save();});
        fullscreen.GetComponentInChildren<UnityEngine.UI.Text>().text="Alternar tela cheia / janela";
        var resolutions=Screen.resolutions.Select(r=>new Vector2Int(r.width,r.height)).Distinct().ToArray();int current=System.Array.FindIndex(resolutions,r=>r.x==Screen.width&&r.y==Screen.height);
        var resolution=Button(settings.transform,$"Resolução {Screen.width}×{Screen.height}",0.20f,()=>{});
        resolution.interactable=resolutions.Length>0;resolution.onClick.AddListener(()=>{current=(current+1)%resolutions.Length;var r=resolutions[current];Screen.SetResolution(r.x,r.y,Screen.fullScreen);resolution.GetComponentInChildren<UnityEngine.UI.Text>().text=$"Resolução {r.x}×{r.y}";PlayerPrefs.SetInt("Underdog.Width",r.x);PlayerPrefs.SetInt("Underdog.Height",r.y);PlayerPrefs.Save();});
        var quality=Button(settings.transform,"Qualidade: "+QualitySettings.names[QualitySettings.GetQualityLevel()],0.11f,()=>{});
        quality.onClick.AddListener(()=>{int level=(QualitySettings.GetQualityLevel()+1)%QualitySettings.names.Length;QualitySettings.SetQualityLevel(level);quality.GetComponentInChildren<UnityEngine.UI.Text>().text="Qualidade: "+QualitySettings.names[level];PlayerPrefs.SetInt("Underdog.Quality",level);PlayerPrefs.Save();});
        Button(settings.transform,"Voltar",0.02f,()=>Show(fluxo.menu?home:pause));
    }
    void VolumeSlider(AudioBus bus,string label,float y)
    {
        float value=UnderdogAudio.GetVolume(bus);
        var text=Text(settings.transform,label+$" {value:P0}",18,new Vector2(.30f,y),new Vector2(.51f,y+.045f));
        var track=Box(bus+"Volume",settings.transform,new Vector2(.54f,y+.01f),new Vector2(.69f,y+.035f),new Color(.12f,.12f,.16f));
        var slider=track.AddComponent<UnityEngine.UI.Slider>();slider.minValue=0;slider.maxValue=1;slider.value=value;
        slider.fillRect=(RectTransform)Box("Fill",track.transform,Vector2.zero,Vector2.one,Ouro).transform;
        var handle=Box("Handle",track.transform,Vector2.zero,new Vector2(.04f,1),Color.white);slider.handleRect=(RectTransform)handle.transform;slider.targetGraphic=handle.GetComponent<UnityEngine.UI.Image>();
        slider.onValueChanged.AddListener(v=>{UnderdogAudio.SetVolume(bus,v);text.text=label+$" {v:P0}";});
    }
    void BuildArena()
    {
        manager=FindFirstObjectByType<WaveManager>();combat=manager.jogador.GetComponent<PlayerCombat>();movement=manager.jogador.GetComponent<PlayerMovement>();
        vidaHUD=manager.jogador.Vida;vidaHUD.aoReceberDano.AddListener(DanoHUD);vidaHUD.aoCurar.AddListener(CuraHUD);
        hud=Box("HUD",transform,Vector2.zero,Vector2.one);
        encontroFinal=manager.GetComponent<FinalEncounter>();
        if(encontroFinal!=null)
        {
            avisoEncontro=Text(hud.transform,"",18,new Vector2(.15f,.82f),new Vector2(.85f,.89f));
        }
        Frame("Vitals",hud.transform,new Vector2(0.025f,0.025f),new Vector2(0.275f,0.16f));
        health=Text(hud.transform,"",20,new Vector2(0.035f,0.112f),new Vector2(0.265f,0.15f));
        hpFill=Bar(hud.transform,new Vector2(0.045f,0.085f),new Vector2(0.255f,0.106f),new Color(0.65f,0.1f,0.15f));
        staminaFill=Bar(hud.transform,new Vector2(0.045f,0.052f),new Vector2(0.255f,0.067f),new Color(0.2f,0.65f,0.38f));
        Text(hud.transform,"FOLEGO  •  CTRL",10,new Vector2(0.045f,0.027f),new Vector2(0.255f,0.05f));
        Frame("WaveFrame",hud.transform,new Vector2(0.34f,0.90f),new Vector2(0.66f,0.99f));
        status=Text(hud.transform,"",20,new Vector2(0.35f,0.90f),new Vector2(0.65f,0.99f));
        skills=Text(hud.transform,"",16,new Vector2(0.025f,0.17f),new Vector2(0.275f,0.21f));
        string[] abilityNames=combat.CorpoACorpo?new[]{"Combo","Giro","Pesado"}:new[]{"Projétil","Explosão","Rajada"};
        for(int i=0;i<3;i++)
        {
            var card=Frame("Ability"+i,hud.transform,new Vector2(0.38f+i*0.12f,0.025f),new Vector2(0.485f+i*0.12f,0.16f));
            skillBorders[i]=card.GetComponent<UnityEngine.UI.Image>();
            var icon=Box("AbilityIcon",card.transform,new Vector2(0.31f,0.34f),new Vector2(0.69f,0.8f),combat.CorpoACorpo?Ouro:new Color(0.5f,0.68f,1)).GetComponent<UnityEngine.UI.Image>();icon.sprite=GameIcons.Get(combat.CorpoACorpo?i==0?0:i==1?4:5:i==0?2:i==1?4:0);icon.preserveAspect=true;icon.raycastTarget=false;
            var ring=Box("Cooldown",card.transform,new Vector2(0.18f,0.28f),new Vector2(0.82f,0.92f),new Color(Ouro.r,Ouro.g,Ouro.b,0.65f)).GetComponent<UnityEngine.UI.Image>();ring.sprite=GameIcons.Get(4);ring.type=UnityEngine.UI.Image.Type.Filled;ring.fillMethod=UnityEngine.UI.Image.FillMethod.Radial360;ring.raycastTarget=false;cooldowns[i]=ring;
            Text(card.transform,i==0?"LMB":i==1?"RMB":"Q",11,new Vector2(0.63f,0.76f),new Vector2(0.96f,0.98f));
            skillLabels[i]=Text(card.transform,abilityNames[i],13,new Vector2(0.03f,0.02f),new Vector2(0.97f,0.28f));
        }
        buffs=Text(hud.transform,"",16,new Vector2(0.72f,0.74f),new Vector2(0.99f,0.93f));
        if(manager.saida!=null) objective=Text(hud.transform,"",17,new Vector2(0.17f,0.80f),new Vector2(0.83f,0.89f));
        pause=Panel("Pause","PAUSA");Button(pause.transform,"Continuar",0.59f,Resume);Button(pause.transform,"Configurações",0.47f,()=>Show(settings));Button(pause.transform,"Reiniciar",0.35f,Restart);Button(pause.transform,"Menu principal",0.23f,()=>fluxo.Voltar());
        result=Panel("Result","FIM DA PARTIDA");summary=Text(result.transform,"",28,new Vector2(0.15f,0.43f),new Vector2(0.85f,0.76f));Button(result.transform,"Reiniciar",0.27f,Restart);Button(result.transform,"Menu principal",0.13f,()=>fluxo.Voltar());
    }
    static UnityEngine.UI.Image Bar(Transform root,Vector2 min,Vector2 max,Color color)
    {
        var bg=Box("Bar",root,min,max,new Color(0.07f,0.06f,0.09f));var fill=Box("Fill",bg.transform,Vector2.zero,Vector2.one,color).GetComponent<UnityEngine.UI.Image>();
        fill.raycastTarget=false;return fill;
    }
    static void Fill(UnityEngine.UI.Image image,float value){var rect=(RectTransform)image.transform;rect.anchorMax=new Vector2(Mathf.Clamp01(value),1);}
    void Resume(){UnderdogAudio.Play(AudioCue.UIClose,Vector3.zero);GamePause.Definir(false);pause.SetActive(false);settings.SetActive(false);}
    void Restart(){GamePause.Definir(false);manager.Reiniciar();}
    void Update()
    {
        if(manager==null)return;
        if(Input.GetKeyDown(KeyCode.Escape)&&!ended&&(manager.Situacao==WaveManager.Estado.Jogando||manager.Situacao==WaveManager.Estado.EscolhendoBuff||manager.Situacao==WaveManager.Estado.OndaConcluida||manager.Situacao==WaveManager.Estado.PreparandoOnda||manager.Situacao==WaveManager.Estado.Explorando||manager.Situacao==WaveManager.Estado.ObjetivoConcluido))
        {if(GamePause.Pausado)Resume();else {GamePause.Definir(true);Show(pause);} }
        if(manager.Situacao==WaveManager.Estado.Inicio&&!GameFlow.VeioDoMenu) { manager.Iniciar();return; }
        if(started==0&&manager.Situacao==WaveManager.Estado.Jogando)started=Time.time;
        var life=manager.jogador.Vida;
        feedbackDano=Mathf.Max(0,feedbackDano-Time.unscaledDeltaTime);
        feedbackCura=Mathf.Max(0,feedbackCura-Time.unscaledDeltaTime);
        health.text=$"VIDA {life.VidaAtual:0} / {life.vidaMaxima:0}";Fill(hpFill,life.VidaAtual/life.vidaMaxima);Fill(staminaFill,movement.StaminaAtual/Mathf.Max(1,movement.staminaMaxima));
        hpFill.color=feedbackDano>0?Color.Lerp(new Color(0.65f,0.1f,0.15f),new Color(1,0.45f,0.28f),feedbackDano/.3f):Color.Lerp(new Color(0.65f,0.1f,0.15f),new Color(.3f,1,.5f),feedbackCura/.4f);
        status.text=$"ONDA {manager.OndaAtual}/{manager.ondas.Length}  •  {manager.Restantes} inimigos"+(manager.TempoAteProximaOnda>0?$"\nPróxima onda em {Mathf.CeilToInt(manager.TempoAteProximaOnda)}":"");
        if(manager.Continuo) {status.fontSize=17;status.text=$"{manager.encontro.nomeFase} • {manager.Eliminados}/{manager.Meta} eliminações\n{manager.Restantes} ativos • "+(manager.ProximoBuff>0?$"Melhoria em {Mathf.Max(0,manager.ProximoBuff-manager.Eliminados)}":"Melhorias concluídas");}
        if(objective!=null) {objective.text=manager.saida.Objetivo;objective.enabled=manager.Situacao==WaveManager.Estado.Jogando||manager.Situacao==WaveManager.Estado.Explorando;}
        if(manager.Situacao==WaveManager.Estado.Explorando)status.text="ÁREA CONCLUÍDA • SAÍDA LIBERADA";
        if(manager.Situacao==WaveManager.Estado.ObjetivoConcluido)status.text="META CONCLUÍDA • AGUARDANDO ENCONTRO FINAL";
        if(encontroFinal!=null)
        {
            avisoEncontro.text=encontroFinal.Iniciado?encontroFinal.Mensagem:"";
            if(manager.saida!=null&&manager.saida.ComChave)avisoEncontro.text="";
            if(encontroFinal.Estado==FinalEncounter.Etapa.EliteVivo&&encontroFinal.EliteAtual!=null)
            {var elite=encontroFinal.EliteAtual.GetComponent<Vida>();status.text=$"ELITE • {encontroFinal.nomeElite}\n{elite.VidaAtual:0} / {elite.vidaMaxima:0} HP";}
            if(encontroFinal.Estado==FinalEncounter.Etapa.PreparacaoFinal)status.text="PREPARAÇÃO FINAL • MODO DE TESTE";
            if(encontroFinal.Estado==FinalEncounter.Etapa.ChavePendente)status.text="ELITE DERROTADO • PREPARANDO CHAVE";
        }
        string[] names=combat.CorpoACorpo?new[]{"Combo","Giro","Pesado"}:new[]{"Projétil","Explosão","Rajada"};
        for(int i=0;i<3;i++)
        {
            float remaining=combat.TempoRestante(i),total=i==0?combat.cooldown:i==1?combat.explosao.cooldown:combat.rajada.cooldown;
            cooldowns[i].fillAmount=Mathf.Clamp01(remaining/Mathf.Max(0.01f,total));
            string name=i==0&&combat.ProximoPrimarioExplosivo?(remaining>0?"Explosivo":"Explosivo pronto"):names[i];
            skillLabels[i].text=remaining>0?$"{name}  {remaining:0.0}s":name;
            skillBorders[i].color=remaining>0?new Color(0.025f,0.028f,0.045f,0.84f):new Color(0.13f,0.105f,0.06f,0.92f);
        }
        var melee=manager.jogador.GetComponent<PlayerMelee>();skills.text=melee!=null&&melee.Defendendo?"DEFESA ATIVA":"";
        buffs.text=string.Join("\n",System.Enum.GetValues(typeof(TipoBuff)).Cast<TipoBuff>().Where(t=>manager.melhorias.Acumulos(t)>0).Select(t=>$"{manager.melhorias.Nome(t)} ×{manager.melhorias.Acumulos(t)}"));
        if(!ended&&(manager.Situacao==WaveManager.Estado.Vitoria||manager.Situacao==WaveManager.Estado.Derrota))
        { ended=true;finished=Time.time;GamePause.Definir(false);Show(result);summary.text=(manager.Situacao==WaveManager.Estado.Vitoria?"VITÓRIA":"GAME OVER")+(manager.Continuo?$"\n{manager.encontro.nomeFase} • {manager.Eliminados}/{manager.Meta}":$"\nOnda {manager.OndaAtual}/{manager.ondas.Length}")+$"\n{GameFlow.EliminadosAnteriores+manager.EliminadosTotais} inimigos eliminados • {finished-started:0}s"; }
    }
    void DanoHUD(float valor){feedbackDano=.3f;feedbackCura=0;}
    void CuraHUD(float valor){feedbackCura=.4f;feedbackDano=0;}
    void OnDestroy()
    {if(vidaHUD!=null){vidaHUD.aoReceberDano.RemoveListener(DanoHUD);vidaHUD.aoCurar.RemoveListener(CuraHUD);}}
}
