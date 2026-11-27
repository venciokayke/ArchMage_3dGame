using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.AI;

public static class BuffChecks
{
    static IEnumerator checks;
    static GameObject root;
    static WaveManager manager;
    static PlayerHp player;
    static AnimatorController controller;
    static NavMeshData data;
    static NavMeshDataInstance nav;
    static readonly Vector3 Origin=new Vector3(300,0,300);
    const BindingFlags Private=BindingFlags.Instance|BindingFlags.NonPublic;
    public static bool Running=>checks!=null;
    public static bool Passed{get;private set;}
    [MenuItem("Tools/Underdog/Check Buffs And Five Waves (Play Mode)")]
    public static void Run()
    {
        if(!Application.isPlaying||EditorApplication.isPaused||GamePause.Pausado||Time.timeScale<=0||Running){Debug.LogWarning("Execute em Play Mode sem pausa.");return;}
        Passed=false;checks=Suite();EditorApplication.update+=Tick;
    }
    static void Tick()
    {
        try
        {
            Assert(Application.isPlaying,"Play Mode interrompido.");
            if(checks.MoveNext())return;
            Passed=true;Debug.Log("PASS Buffs: seis efeitos/limites, spam bloqueado, leitura/soltura, selecionar/trocar/confirmar, retorno sem contagem, morte, 40 spawns/quatro escolhas/cinco ondas.");
        }
        catch(Exception error){Debug.LogException(error);}
        EditorApplication.update-=Tick;checks=null;Cleanup();
    }
    static void Cleanup()
    {
        GamePause.Definir(false);
        if(root!=null)UnityEngine.Object.DestroyImmediate(root);
        if(controller!=null)UnityEngine.Object.DestroyImmediate(controller);
        if(nav.valid)nav.Remove();
        if(data!=null)UnityEngine.Object.DestroyImmediate(data);
    }
    static GameObject Item(string name,Vector3 point)
    {var item=new GameObject(name);item.transform.SetParent(root.transform);item.transform.position=Origin+point;return item;}
    static void Fixture()
    {
        Cleanup();root=new GameObject("Buff checks (temporary)");
        var floor=Item("Floor",new Vector3(0,-0.1f,0)).AddComponent<BoxCollider>();floor.size=new Vector3(40,0.2f,40);
        var sources=new List<NavMeshBuildSource>{new NavMeshBuildSource{shape=NavMeshBuildSourceShape.Box,size=floor.size,transform=floor.transform.localToWorldMatrix}};
        data=NavMeshBuilder.BuildNavMeshData(NavMesh.GetSettingsByIndex(0),sources,new Bounds(Origin,new Vector3(44,8,44)),Vector3.zero,Quaternion.identity);
        Assert(data!=null,"NavMesh de teste ausente.");nav=NavMesh.AddNavMeshData(data);
        var actor=Item("Player",Vector3.up*0.05f);actor.SetActive(false);
        actor.AddComponent<Vida>();player=actor.AddComponent<PlayerHp>();actor.AddComponent<PlayerMovement>();
        var body=actor.GetComponent<CharacterController>();body.height=2;body.radius=0.4f;body.center=Vector3.up;
        controller=new AnimatorController();controller.AddLayer("Base Layer");controller.layers[0].stateMachine.AddState("Ranged_Magic_Raise");
        actor.GetComponent<Animator>().runtimeAnimatorController=controller;
        var combat=actor.AddComponent<PlayerCombat>();combat.empurraoProjetil=1;combat.cajado=Item("Staff",Vector3.zero).transform;combat.spellSpawnPoint=combat.cajado;
        combat.projectilePrefab=Item("Shot template",Vector3.right*40);combat.projectilePrefab.SetActive(false);
        actor.SetActive(true);
        var template=Item("Enemy template",Vector3.right*30);template.SetActive(false);
        var ai=template.AddComponent<EnemyAI>();ai.velocidade=0;ai.dano=0;ai.tempoParaSumir=0.05f;
        var cc=template.GetComponent<CharacterController>();cc.height=2;cc.radius=0.4f;cc.center=Vector3.up;
        template.SetActive(true);
        var game=Item("Game",Vector3.zero);game.SetActive(false);manager=game.AddComponent<WaveManager>();manager.jogador=player;
        manager.basico=manager.rapido=manager.distante=ai;manager.intervaloOndas=0.05f;manager.intervaloSpawn=0.1f;
        manager.spawnPoints=new[]{Item("Spawn A",new Vector3(9,0,9)).transform,Item("Spawn B",new Vector3(-9,0,9)).transform,
            Item("Spawn C",new Vector3(9,0,-9)).transform,Item("Spawn D",new Vector3(-9,0,-9)).transform};
        game.SetActive(true);Physics.SyncTransforms();
    }
    static void Apply(PlayerBuffs buffs,TipoBuff type,int wave)
    {
        Assert(buffs.Oferecer(wave),"Oferta precisa ser criada.");
        var all=(DefinicaoBuff[])Get(buffs,"definitions");
        Set(buffs,"ofertas",new[]{all[(int)type],all[((int)type+1)%6],all[((int)type+2)%6]});
        // Fixture de atributos simula soltura anterior; a integracao abaixo testa os tempos reais.
        var gate=(ReleaseInputGate)Get(buffs,"entrada");gate.Reiniciar(Time.unscaledTime-1,0);gate.Atualizar(Time.unscaledTime,Time.frameCount-1,false);
        int count=buffs.EscolhasAplicadas;
        Assert(buffs.Escolher(0)&&buffs.EscolhasAplicadas==count,"Selecionar nao pode aplicar.");
        gate=(ReleaseInputGate)Get(buffs,"confirmacao");gate.Atualizar(Time.unscaledTime,Time.frameCount-1,false);
        Assert(buffs.Confirmar(),"Confirmacao valida deve aplicar.");
        Assert(!buffs.Confirmar(),"Confirmacao duplicada deve ser rejeitada.");
    }
    static IEnumerator Suite()
    {
        Fixture();int frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        player.Vida.invulnerabilidade=0;
        player.Vida.aceitaDano=true;
        var buffs=manager.melhorias;buffs.Inicializar(player,manager);
        var combat=player.GetComponent<PlayerCombat>();var movement=player.GetComponent<PlayerMovement>();
        Apply(buffs,TipoBuff.PoderArcano,1);
        Assert(Mathf.Approximately(combat.danoPrimario,30)&&Mathf.Approximately(combat.explosao.dano,60),"Poder Arcano deve dar +20% a todas as magias.");
        Apply(buffs,TipoBuff.PoderArcano,2);
        Assert(Mathf.Approximately(combat.danoPrimario,35),"Acumulos devem somar sobre a base, sem reaplicar multiplicacao.");
        Apply(buffs,TipoBuff.ExplosaoAprimorada,3);
        Assert(Mathf.Approximately(combat.explosao.dano,84)&&Mathf.Abs(combat.explosao.empurrao-13.8f)<0.01f,"Explosao aprimorada precisa combinar dano e empurrao.");
        player.Vida.ReceberDano(50);Apply(buffs,TipoBuff.Vitalidade,4);
        Assert(player.Vida.vidaMaxima==125&&player.Vida.VidaAtual==75,"Vitalidade deve aumentar maximo e curar 25.");
        Apply(buffs,TipoBuff.Agilidade,5);Assert(Mathf.Approximately(movement.velocidade,5.5f),"Agilidade deve dar +10% de movimento.");
        Apply(buffs,TipoBuff.ConjuracaoRapida,6);Assert(Mathf.Abs(combat.cooldown-0.45f)<0.001f,"Conjuracao deve reduzir cooldown em 10%.");
        Apply(buffs,TipoBuff.Resistencia,7);float hp=player.Vida.VidaAtual;player.Vida.ReceberDano(20);
        Assert(Mathf.Abs(player.Vida.VidaAtual-hp+18)<0.01f,"Resistencia deve reduzir dano em 10%.");
        float power=combat.danoPrimario;float end=Time.time+0.5f;while(Time.time<end)yield return null;
        Assert(combat.danoPrimario==power,"Buffs nao podem multiplicar atributos em Update.");
        buffs.bonusDanoMaximo=0.5f;buffs.reducaoCooldownMaxima=0.2f;
        Apply(buffs,TipoBuff.PoderArcano,8);Assert(Mathf.Approximately(combat.danoPrimario,37.5f),"Limite de dano deve ser respeitado.");
        Apply(buffs,TipoBuff.ConjuracaoRapida,9);Apply(buffs,TipoBuff.ConjuracaoRapida,10);
        Assert(Mathf.Abs(combat.cooldown-0.4f)<0.001f,"Limite de reducao de cooldown deve ser respeitado.");
        float projectilePush=combat.empurraoProjetil;
        Assert(buffs.RecompensarGuardiao(false)&&buffs.Acumulos(TipoBuff.Impacto)==0&&Mathf.Approximately(combat.empurraoProjetil,projectilePush)&&Mathf.Abs(combat.explosao.empurrao-13.8f)<.01f,"Mago nao deve receber Impacto nem aumentar empurrao pela recompensa do guardiao.");
        Assert(buffs.Oferecer(11)&&!buffs.Ofertas.Any(d=>d.tipo==TipoBuff.Impacto),"Impacto nao pode aparecer nas cartas do Mago.");buffs.Cancelar();
        float regeneration=player.regeneracaoPorSegundo,delay=player.atrasoRegeneracao;
        Apply(buffs,TipoBuff.Regeneracao,12);Assert(Mathf.Approximately(player.regeneracaoPorSegundo,regeneration+1),"Regeneracao deve somar1HPs sobre a base.");
        Apply(buffs,TipoBuff.Regeneracao,13);buffs.bonusRegeneracaoMaximo=2.5f;Apply(buffs,TipoBuff.Regeneracao,14);
        Assert(Mathf.Approximately(player.regeneracaoPorSegundo,regeneration+2.5f)&&player.atrasoRegeneracao==delay,"Regeneracao deve respeitar teto e preservar atraso apos dano.");
        Assert(buffs.Oferecer(15)&&!buffs.Ofertas.Any(d=>d.tipo==TipoBuff.AlcanceLamina||d.tipo==TipoBuff.Regeneracao),"Oferta incluiu buff de outra classe ou regeneracao ja no limite.");buffs.Cancelar();
        Assert(buffs.RecompensarGuardiao(true)&&combat.TiroExplosivoHabilitado&&buffs.Acumulos(TipoBuff.ProjetilExplosivo)==1,"Primeiro guardiao deve liberar cadencia explosiva.");
        int rewarded=buffs.EscolhasAplicadas;Assert(buffs.RecompensarGuardiao(true)&&buffs.EscolhasAplicadas==rewarded+1&&buffs.Acumulos(TipoBuff.ProjetilExplosivo)==1,"Habilidade ja liberada deve oferecer outro buff valido sem exceder limite.");
        Debug.Log("PASS: seis buffs, acumulos aditivos, limites, vitalidade e resistencia.");

        Fixture();frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        var blade=player.gameObject.AddComponent<PlayerMelee>();combat=player.GetComponent<PlayerCombat>();buffs=manager.melhorias;buffs.Inicializar(player,manager);
        float reach=blade.alcance,heavy=blade.alcancePesado,area=combat.explosao.raio,push=blade.empurraoPrimario;
        Assert(buffs.RecompensarGuardiao(true)&&Mathf.Approximately(blade.alcance,reach*1.2f)&&!combat.TiroExplosivoHabilitado,"Warrior deve receber alcance em vez de magia.");
        Apply(buffs,TipoBuff.AlcanceLamina,1);Apply(buffs,TipoBuff.AlcanceLamina,2);
        Assert(buffs.RecompensarGuardiao(false)&&buffs.Acumulos(TipoBuff.Impacto)==1,"Guerreiro deve continuar recebendo Impacto.");
        Apply(buffs,TipoBuff.Regeneracao,4);
        Assert(Mathf.Approximately(blade.alcance,reach*1.6f)&&Mathf.Approximately(blade.alcancePesado,heavy*1.6f)&&Mathf.Approximately(combat.explosao.raio,area*1.6f)&&Mathf.Approximately(blade.empurraoPrimario,push*1.2f),"Alcance/impacto melee devem partir da base e respeitar acumulos.");
        var hit=Item("Blade range target",Vector3.forward*(reach*1.4f));var hitLife=hit.AddComponent<Vida>();hit.AddComponent<CapsuleCollider>().center=Vector3.up;Physics.SyncTransforms();
        blade.Golpear(0);Assert(hitLife.VidaAtual<hitLife.vidaMaxima,"Buff de alcance nao ampliou a deteccao real da lamina.");
        int[] saved=buffs.ExportarAcumulos();
        Fixture();frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        blade=player.gameObject.AddComponent<PlayerMelee>();buffs=manager.melhorias;buffs.Inicializar(player,manager);buffs.RestaurarAcumulos(saved);buffs.RestaurarAcumulos(saved);
        Assert(Mathf.Approximately(blade.alcance,reach*1.6f)&&Mathf.Approximately(blade.empurraoPrimario,push*1.2f)&&player.regeneracaoPorSegundo==4&&saved.SequenceEqual(buffs.ExportarAcumulos()),"Restaurar novos buffs duplicou ou perdeu os atributos.");
        Assert(GameIcons.Get((int)TipoBuff.AlcanceLamina)!=GameIcons.Get((int)TipoBuff.Impacto),"Novos buffs precisam de icones distintos.");
        Debug.Log("PASS novos buffs: alcance real/cap,knockback aditivo,duas classes,recompensa automatica/fallback e persistencia sem multiplicacao.");

        Fixture();frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        Assert(player.regeneracaoPorSegundo==3,"Nova partida manteve regeneracao de buff anterior.");
        manager.Iniciar();var seen=new HashSet<int>();var choices=new HashSet<int>();end=Time.unscaledTime+120;
        bool avisoVisto=false;float inicioAviso=-1;
        while(manager.Situacao!=WaveManager.Estado.Vitoria&&Time.unscaledTime<end)
        {
            var alive=(List<EnemyAI>)Get(manager,"vivos");
            foreach(var ai in alive.ToArray())
            {
                if(ai==null)continue;seen.Add(ai.GetInstanceID());
                Assert(ai.OndaAtual==manager.OndaAtual,"Spawn precisa receber sua onda sem mudar a ordem.");
                if((bool)Get(ai,"inicializado"))ai.GetComponent<Vida>().ReceberDano(1000);
            }
            if(manager.Situacao==WaveManager.Estado.OndaConcluida)
            {
                if(inicioAviso<0)inicioAviso=Time.unscaledTime;
                if(!avisoVisto)
                {
                    var attack=player.GetComponent<PlayerCombat>();
                    for(int spam=0;spam<12;spam++)attack.GetType().GetMethod("Atacar",Private).Invoke(attack,null);
                    Assert(!(bool)Get(attack,"ataquePendente"),"Ataques repetidos apos ultimo inimigo nao podem ficar pendentes.");
                }
                avisoVisto=true;int count=manager.melhorias.EscolhasAplicadas;
                manager.EscolherBuff(0);manager.ConfirmarBuff();
                Assert(!manager.melhorias.Pendente&&manager.melhorias.EscolhasAplicadas==count,"Spam ao matar ultimo inimigo nao deve oferecer/aplicar antes do aviso.");
                Assert(!player.GetComponent<PlayerCombat>().enabled,"Combate bloqueado durante aviso.");
            }
            if(manager.Situacao==WaveManager.Estado.EscolhendoBuff)
            {
                int wave=manager.OndaAtual;Assert(choices.Add(wave),"Selecao nao pode aparecer duas vezes para a mesma onda.");
                Assert(inicioAviso>=0&&Time.unscaledTime-inicioAviso>=0.95f,"Aviso deve aparecer por aproximadamente1s antes das cartas.");
                Assert(wave<5&&manager.Restantes==0&&!manager.Surgindo,"Escolha somente entre ondas, sem spawns.");
                Assert(manager.melhorias.Ofertas.Select(o=>o.tipo).Distinct().Count()==3,"Oferta precisa ter tres buffs diferentes.");
                int count=manager.melhorias.EscolhasAplicadas;
                var ui=manager.GetComponentInChildren<BuffSelectionUI>();
                var buttons=(UnityEngine.UI.Button[])Get(ui,"buttons");
                float desbloqueio=(float)Get(Get(manager.melhorias,"entrada"),"liberadoEm");
                while(Time.unscaledTime<desbloqueio)
                {
                    foreach(var button in buttons)button.onClick.Invoke();manager.ConfirmarBuff();
                    Assert(manager.melhorias.Selecionado==-1&&manager.melhorias.EscolhasAplicadas==count,"Spam inicial deve ser ignorado por pelo menos0.75s.");
                    yield return null;
                }
                // O relogio e os controles de selecao devem funcionar com timeScale zero.
                Time.timeScale=0;
                float timeout=Time.unscaledTime+2;
                while(!manager.melhorias.PodeSelecionar&&Time.unscaledTime<timeout)yield return null;
                Assert(manager.melhorias.PodeSelecionar,"Janela de leitura deve usar tempo nao escalonado.");
                GamePause.Definir(true);buttons[0].onClick.Invoke();
                Assert(manager.melhorias.Selecionado==-1,"Pause manual nao deve selecionar cartas por eventos de UI.");
                GamePause.Definir(false);Time.timeScale=0;
                Assert(manager.OndaAtual==wave&&manager.Restantes==0,"Proxima onda nao pode avancar sem confirmar.");
                manager.EscolherBuff(-1);manager.EscolherBuff(3);
                Assert(manager.Situacao==WaveManager.Estado.EscolhendoBuff&&manager.melhorias.EscolhasAplicadas==count,"Indice invalido deve ser rejeitado.");
                buttons[0].onClick.Invoke();buttons[2].onClick.Invoke();
                Assert(manager.melhorias.Selecionado==2&&manager.melhorias.EscolhasAplicadas==count,"Cartas devem somente selecionar, permitindo troca.");
                manager.ConfirmarBuff();Assert(manager.Situacao==WaveManager.Estado.EscolhendoBuff,"Mesmo clique da selecao nao confirma.");
                while(!manager.melhorias.PodeConfirmar)yield return null;
                var chosen=manager.melhorias.Ofertas[2].tipo;int antes=manager.melhorias.Acumulos(chosen);
                var confirm=(UnityEngine.UI.Button)Get(ui,"confirmar");confirm.onClick.Invoke();confirm.onClick.Invoke();
                Assert(manager.Situacao==WaveManager.Estado.PreparandoOnda&&manager.melhorias.EscolhasAplicadas==count+1&&manager.TempoAteProximaOnda==0,"Confirmacao deve aplicar uma vez, sem countdown.");
                Assert(player.GetComponent<PlayerMovement>().enabled&&player.GetComponent<PlayerCombat>().enabled,"Confirmar deve liberar componentes imediatamente.");
                Assert(GamePause.BloqueiaCombate,"Clique de confirmar nao pode ser interpretado como ataque.");
                Assert(manager.melhorias.Acumulos(chosen)==antes+1,"Confirmacao deve aplicar somente a ultima opcao selecionada.");
                while(manager.Situacao==WaveManager.Estado.PreparandoOnda)
                {
                    manager.EscolherBuff(1);confirm.onClick.Invoke();
                    yield return null;
                }
                Time.timeScale=1;
                Assert(player.GetComponent<PlayerMovement>().enabled&&player.GetComponent<PlayerCombat>().enabled,"Iniciar onda nao pode bloquear comandos novamente.");
                inicioAviso=-1;
            }
            yield return null;
        }
        Assert(manager.Situacao==WaveManager.Estado.Vitoria&&manager.OndaAtual==5,"Quinta onda deve concluir em vitoria.");
        Assert(avisoVisto&&seen.Count==40&&choices.SetEquals(new[]{1,2,3,4})&&manager.melhorias.EscolhasAplicadas==4,"Quantidades aprovadas e quatro selecoes devem ser preservadas.");
        Debug.Log("PASS: 40 spawns, quatro pausas sem spawn, selecao unica por botao e quinta onda/vitoria.");

        Fixture();frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        for(int i=0;i<5;i++)manager.ondas[i]=new WaveManager.Onda{basicos=0};manager.Iniciar();
        end=Time.unscaledTime+5;while(manager.Situacao!=WaveManager.Estado.EscolhendoBuff&&Time.unscaledTime<end)yield return null;
        Assert(manager.Situacao==WaveManager.Estado.EscolhendoBuff,"Precisa chegar a selecao.");player.Vida.ReceberDano(1000);
        Assert(manager.Situacao==WaveManager.Estado.Derrota&&!manager.melhorias.Pendente,"Morte deve cancelar selecao.");manager.EscolherBuff(0);
        Assert(manager.Situacao==WaveManager.Estado.Derrota&&manager.melhorias.EscolhasAplicadas==0,"Morto nao pode selecionar nem reiniciar ondas.");
        Debug.Log("PASS: morte durante selecao cancela e bloqueia escolha tardia.");
        Fixture();frame=Time.frameCount;while(Time.frameCount<=frame+1)yield return null;
        for(int i=0;i<5;i++)manager.ondas[i]=new WaveManager.Onda{basicos=0};manager.Iniciar();
        end=Time.unscaledTime+5;while(manager.Situacao!=WaveManager.Estado.OndaConcluida&&Time.unscaledTime<end)yield return null;
        Assert(manager.Situacao==WaveManager.Estado.OndaConcluida,"Deve chegar ao aviso.");player.Vida.ReceberDano(1000);
        Assert(manager.Situacao==WaveManager.Estado.Derrota,"Morte durante aviso deve encerrar partida.");
        Debug.Log("PASS: morte durante aviso cancela transicao.");
    }
    static object Get(object target,string name)=>target.GetType().GetField(name,Private).GetValue(target);
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,Private).SetValue(target,value);
    static void Assert(bool condition,string message){if(!condition)throw new InvalidOperationException(message);}
}
