using UnityEngine;

[DisallowMultipleComponent]
public class EnemySpecialAttack : MonoBehaviour
{
    [System.Serializable]
    public class GolpePesado
    {
        public int ondaMinima = 3;
        [Min(0)] public float cooldown = 6, preparo = 0.9f, recuperacao = 0.5f;
        [Min(0)] public float dano = 25, alcance = 2.8f, empurrao = 7, duracaoEmpurrao = 0.2f;
        [Range(10, 180)] public float angulo = 100;
        public bool circular;
    }
    [System.Serializable]
    public class Investida
    {
        public int ondaMinima = 4;
        [Min(0)] public float aviso = 0.65f, duracao = 0.25f, velocidade = 13, dano = 15, cooldown = 5, recuperacao = 0.4f;
        [Min(0)] public float distanciaMinima = 3, distanciaMaxima = 8, largura = 1;
        [Min(0)] public float intervaloEntreRogues = 0.35f;
        [Min(0)] public float variacaoEntreRogues = 0.15f;
        [Range(1,3)] public int repeticoes = 1;
    }
    [System.Serializable]
    public class Rajada
    {
        public int ondaMinima = 5;
        [Min(0)] public float cooldown = 7, preparo = 0.65f, recuperacao = 0.25f, dano = 12;
        [Range(1, 30)] public float abertura = 12;
        [Range(3,16)] public int quantidade = 3;
        public bool circular;
    }
    [System.Serializable]
    public class TiroExplosivo
    {
        public bool habilitado;
        [Min(.1f)] public float preparo=1.3f,recuperacao=1,cooldown=8,velocidade=8;
        [Min(0)] public float dano=20,raio=2;
        public Projectile projetil;
        public GameObject carga;
    }
    public GolpePesado pesado = new GolpePesado();
    public Investida investida = new Investida();
    public Rajada rajada = new Rajada();
    public TiroExplosivo explosivo = new TiroExplosivo();
    public Material materialAviso;
    public Projectile projetilRajada;
    public GameObject efeitoImpacto;
    public bool habilitado = true;
    public Vector2 atrasoInicial = new Vector2(1, 2);
    enum Fase { Livre, Preparo, Investida, Recuperacao }
    Fase fase;
    EnemyAI owner;
    float until, nextUse;
    Vector3 direction;
    bool hitCharge, movedCharge;
    int investidasRestantes;
    bool usandoExplosivo,proximoExplosivo=true;
    GameObject cargaAtual;
    Vector3 escalaCarga;
    GameObject warning;
    Mesh warningMesh;
    Material fallbackMaterial;
    static float nextRogue;
    int warningAudio;
    public bool Ativo => fase != Fase.Livre;
    public bool Preparando => fase == Fase.Preparo;
    public bool BloqueiaMovimento => Ativo && owner != null && (owner.Tipo != EnemyAI.Comportamento.Distante||usandoExplosivo);
    public Vector3 Passo { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetCoordination() { nextRogue = 0; }
    public void Inicializar(EnemyAI ai) { owner = ai; nextUse = Time.time + Random.Range(Mathf.Max(0,atrasoInicial.x),Mathf.Max(atrasoInicial.x,atrasoInicial.y)); }

    public void Atualizar(float dt)
    {
        Passo = Vector3.zero;
        movedCharge = false;
        if (owner == null || !habilitado || owner.AlvoAtual == null || owner.Inativo)
        { Cancelar(); return; }
        var life = owner.AlvoAtual.GetComponent<Vida>();
        if (!owner.AlvoAtual.gameObject.activeInHierarchy || (life != null && life.EstaMorto)) { Cancelar(); return; }
        float distance = Vector3.ProjectOnPlane(owner.AlvoAtual.position - transform.position, Vector3.up).magnitude;
        bool mage = owner.Tipo == EnemyAI.Comportamento.Distante;
        bool rogue = owner.Tipo == EnemyAI.Comportamento.Flanqueador;
        if (fase == Fase.Livre)
        {
            int wave = mage ? rajada.ondaMinima : rogue ? investida.ondaMinima : pesado.ondaMinima;
            bool range = mage ? distance <= owner.alcanceAtaque : rogue ? distance >= investida.distanciaMinima && distance <= investida.distanciaMaxima : distance <= pesado.alcance;
            if (owner.OndaAtual < wave || Time.time < nextUse || owner.AtaqueBasicoOcupado || !range || !owner.TemLinhaDeVisao() || (rogue && Time.time < nextRogue)) return;
            if (rogue) nextRogue = Time.time + investida.intervaloEntreRogues + Random.Range(0, Mathf.Max(0,investida.variacaoEntreRogues));
            usandoExplosivo=mage&&explosivo.habilitado&&proximoExplosivo;
            direction = Vector3.ProjectOnPlane(owner.AlvoAtual.position - transform.position, Vector3.up).normalized;
            if(usandoExplosivo&&direction.sqrMagnitude<.001f)direction=transform.forward;
            investidasRestantes = rogue ? Mathf.Clamp(investida.repeticoes,1,3)-1 : 0;
            fase = Fase.Preparo;
            SomPreparo();
            float preparo=usandoExplosivo?Mathf.Max(.4f,explosivo.preparo):mage?rajada.preparo:rogue?investida.aviso:pesado.preparo;
            until = Time.time + preparo;
            nextUse = Time.time + Mathf.Max(0.2f, usandoExplosivo?explosivo.cooldown:mage ? rajada.cooldown : rogue ? investida.cooldown : pesado.cooldown);
            owner.AnimarEspecial(preparo);
            if (!mage) MostrarAviso(rogue ? investida.velocidade * investida.duracao : pesado.alcance, rogue ? investida.largura : pesado.alcance);
            else if(rajada.circular||usandoExplosivo) MostrarAviso(1.6f,1.6f);
            if(usandoExplosivo&&explosivo.carga!=null)
            {cargaAtual=Instantiate(explosivo.carga,transform);escalaCarga=cargaAtual.transform.localScale;}
        }
        if (fase == Fase.Preparo)
        {
            if(usandoExplosivo)
            {
                // Trava a mira antes do disparo para permitir esquiva, mantendo a carga visivel.
                if(until-Time.time>.35f)
                {var aim=Vector3.ProjectOnPlane(owner.AlvoAtual.position-transform.position,Vector3.up);if(aim.sqrMagnitude>.001f)direction=aim.normalized;}
                if(direction.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(direction);
                if(cargaAtual!=null)
                {
                    cargaAtual.transform.position=transform.position+Vector3.up*1.1f+direction*.65f;
                    cargaAtual.transform.localScale=escalaCarga*Mathf.Lerp(.35f,1,1-Mathf.Clamp01((until-Time.time)/Mathf.Max(.4f,explosivo.preparo)));
                }
                AtualizarAviso();
            }
            if (rogue)
            {
                Vector3 aim = Vector3.ProjectOnPlane(owner.AlvoAtual.position - transform.position, Vector3.up);
                if (aim.sqrMagnitude > 0.001f) direction = aim.normalized;
                AtualizarAviso();
            }
            if (Time.time < until) return;
            if (warning != null) warning.SetActive(false);
            LimparCarga();
            UnderdogAudio.Stop(warningAudio);warningAudio=0;
            owner.ConcluirAnimacaoEspecial(rogue);
            if (rogue) { fase = Fase.Investida; until = Time.time + investida.duracao; hitCharge = false;UnderdogAudio.Play(AudioCue.RogueDash,transform.position,transform,true); }
            else
            {
                if (owner.TemLinhaDeVisao())
                {
                    if(usandoExplosivo)
                    {
                        if(explosivo.projetil!=null&&distance<=owner.alcanceAtaque)
                        {
                            var shot=Instantiate(explosivo.projetil,transform.position+Vector3.up*1.1f+direction*.65f,Quaternion.LookRotation(direction));
                            shot.Configurar(transform,explosivo.dano,explosivo.velocidade,true);shot.raioExplosao=explosivo.raio;shot.escalaImpacto=explosivo.raio;proximoExplosivo=false;
                            UnderdogAudio.Play(AudioCue.MageBurst,shot.transform.position,gain:.65f);
                        }
                    }
                    else if (mage){DispararRajada();if(explosivo.habilitado)proximoExplosivo=true;}
                    else AcertarPesado();
                }
                Recuperar(usandoExplosivo?explosivo.recuperacao:mage ? rajada.recuperacao : pesado.recuperacao);
            }
        }
        if (fase == Fase.Investida)
        {
            float time = Mathf.Min(dt, Mathf.Max(0, until - Time.time));
            Passo = direction * investida.velocidade * time;
            movedCharge = true;
            transform.rotation = Quaternion.LookRotation(direction);
            if (Time.time + dt >= until) Recuperar(investida.recuperacao);
        }
        else if (fase == Fase.Recuperacao && Time.time >= until)
        {
            if(rogue&&investidasRestantes>0&&distance>=1.2f&&distance<=investida.distanciaMaxima&&owner.TemLinhaDeVisao())
            {
                investidasRestantes--;direction=Vector3.ProjectOnPlane(owner.AlvoAtual.position-transform.position,Vector3.up).normalized;
                fase=Fase.Preparo;until=Time.time+Mathf.Max(.2f,investida.aviso);
                SomPreparo();
                owner.AnimarEspecial(Mathf.Max(.2f,investida.aviso));MostrarAviso(investida.velocidade*investida.duracao,investida.largura);
            }
            else fase=Fase.Livre;
        }
    }

    public void AposMover(Vector3 before, Vector3 after)
    {
        if (!movedCharge || hitCharge || owner == null || owner.AlvoAtual == null) return;
        Vector3 segment = Vector3.ProjectOnPlane(after - before, Vector3.up);
        Vector3 toPlayer = Vector3.ProjectOnPlane(owner.AlvoAtual.position - before, Vector3.up);
        float t = segment.sqrMagnitude > 0.00001f ? Mathf.Clamp01(Vector3.Dot(toPlayer, segment) / segment.sqrMagnitude) : 0;
        var body = owner.AlvoAtual.GetComponent<CharacterController>();
        float radius = GetComponent<CharacterController>().radius + (body != null ? body.radius : 0.4f) + 0.15f;
        if ((toPlayer - segment * t).sqrMagnitude <= radius * radius && Mathf.Abs(owner.AlvoAtual.position.y - after.y) < 1.5f && owner.TemLinhaDeVisao())
        {
            hitCharge = true;
            owner.AlvoAtual.GetComponent<Vida>()?.ReceberDano(investida.dano);
        }
        if (segment.sqrMagnitude < 0.00001f && fase == Fase.Investida) Recuperar(investida.recuperacao);
    }

    void AcertarPesado()
    {
        UnderdogAudio.Play(AudioCue.HeavyImpact,transform.position);
        if(efeitoImpacto!=null)
        {
            var effect=Instantiate(efeitoImpacto,transform.position+Vector3.up*.12f,Quaternion.identity);
            effect.transform.localScale*=pesado.alcance;
        }
        Vector3 delta = Vector3.ProjectOnPlane(owner.AlvoAtual.position - transform.position, Vector3.up);
        if (delta.magnitude > pesado.alcance || (!pesado.circular&&Vector3.Angle(direction, delta) > pesado.angulo * 0.5f)) return;
        var target = owner.AlvoAtual.GetComponent<Vida>();
        if (target == null) return;
        float before = target.VidaAtual;
        target.ReceberDano(pesado.dano);
        if (target.VidaAtual < before && !target.EstaMorto) owner.AlvoAtual.GetComponent<PlayerMovement>()?.Empurrar(delta, pesado.empurrao, pesado.duracaoEmpurrao);
    }
    void DispararRajada()
    {
        if (Vector3.Distance(transform.position, owner.AlvoAtual.position) > owner.alcanceAtaque) return;
        var prefab = projetilRajada != null ? projetilRajada : owner.projetil;
        if (prefab == null) return;
        UnderdogAudio.Play(AudioCue.MageBurst,transform.position,gain:.65f);
        Vector3 aim = Vector3.ProjectOnPlane(owner.AlvoAtual.position - transform.position, Vector3.up).normalized;
        int count=Mathf.Clamp(rajada.quantidade,3,16);
        for (int i = 0; i < count; i++)
        {
            float angle=rajada.circular?i*360f/count:(i-(count-1)*.5f)*rajada.abertura;
            Vector3 forward = Quaternion.Euler(0, angle, 0) * aim;
            var shot = Instantiate(prefab, transform.position + Vector3.up * 1.1f + forward * 0.65f, Quaternion.LookRotation(forward));
            shot.Configurar(transform, rajada.dano, owner.velocidadeProjetil, true);
            foreach (var particles in shot.GetComponentsInChildren<ParticleSystem>())
            { var main = particles.main; main.startColor = new Color(0.7f, 0.3f, 1); }
            foreach (var trail in shot.GetComponentsInChildren<TrailRenderer>())
            { trail.startColor = new Color(0.8f, 0.4f, 1); trail.endColor = new Color(0.4f, 0.1f, 1, 0); trail.widthMultiplier *= 1.3f; }
        }
    }
    void Recuperar(float time) { fase = Fase.Recuperacao; until = Time.time + Mathf.Max(0, time); }
    public void Cancelar()
    {
        UnderdogAudio.Stop(warningAudio);warningAudio=0;
        LimparCarga();usandoExplosivo=false;
        if (warning != null) warning.SetActive(false);
        fase = Fase.Livre; Passo = Vector3.zero; movedCharge = false;investidasRestantes=0;
        nextUse = Mathf.Max(nextUse, Time.time + 0.4f);
    }
    void LimparCarga(){if(cargaAtual!=null){cargaAtual.SetActive(false);Destroy(cargaAtual);}cargaAtual=null;}
    void SomPreparo()
    {
        UnderdogAudio.Stop(warningAudio);
        var cue=owner.Tipo==EnemyAI.Comportamento.Distante?AudioCue.MageWarning:owner.Tipo==EnemyAI.Comportamento.Flanqueador?AudioCue.RogueWarning:AudioCue.WarriorWarning;
        warningAudio=UnderdogAudio.Play(cue,transform.position,transform,true,owner.Tipo==EnemyAI.Comportamento.Distante);
    }
    void MostrarAviso(float length, float width)
    {
        if (warning == null)
        {
            warning = new GameObject("Charge Warning"); warning.transform.SetParent(transform, false);
            warningMesh = new Mesh { name = "Charge trajectory" };
            if(owner.Tipo!=EnemyAI.Comportamento.Flanqueador)
            {
                var vertices=new Vector3[14];var triangles=new int[36];
                float angle=owner.Tipo==EnemyAI.Comportamento.Distante||pesado.circular?360:pesado.angulo;
                for(int i=0;i<=12;i++)vertices[i+1]=Quaternion.Euler(0,Mathf.Lerp(-angle*.5f,angle*.5f,i/12f),0)*Vector3.forward;
                for(int i=0;i<12;i++){triangles[i*3]=0;triangles[i*3+1]=i+1;triangles[i*3+2]=i+2;}
                warningMesh.vertices=vertices;warningMesh.triangles=triangles;
            }
            else
            {
                warningMesh.vertices = new[] { new Vector3(-0.5f,0,0), new Vector3(0.5f,0,0), new Vector3(-0.5f,0,0.8f), new Vector3(0.5f,0,0.8f), new Vector3(0,0,1) };
                warningMesh.triangles = new[] { 0,2,1, 1,2,3, 2,4,3 };
            }
            warningMesh.RecalculateNormals();
            warning.AddComponent<MeshFilter>().sharedMesh = warningMesh;
            var renderer = warning.AddComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (materialAviso == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
                if (shader != null)
                {
                    fallbackMaterial = new Material(shader);
                    fallbackMaterial.SetColor("_BaseColor", new Color(1, 0.08f, 0.04f, 0.4f));
                    fallbackMaterial.SetFloat("_Surface", 1); fallbackMaterial.SetFloat("_ZWrite", 0);
                    fallbackMaterial.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                    fallbackMaterial.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                    fallbackMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); fallbackMaterial.renderQueue = 3000;
                }
            }
            renderer.sharedMaterial = materialAviso != null ? materialAviso : fallbackMaterial;
        }
        var size=transform.lossyScale;
        warning.transform.localScale = new Vector3((owner.Tipo!=EnemyAI.Comportamento.Flanqueador?length:width)/Mathf.Max(.001f,Mathf.Abs(size.x)),1,length/Mathf.Max(.001f,Mathf.Abs(size.z)));
        warning.SetActive(true); AtualizarAviso();
    }
    void AtualizarAviso()
    {
        if (warning == null) return;
        warning.transform.position = transform.position + Vector3.up * 0.08f;
        if (direction.sqrMagnitude > 0.001f) warning.transform.rotation = Quaternion.LookRotation(direction);
    }
    void OnDisable() { Cancelar(); }
    void OnDestroy()
    {
        if (warningMesh != null) Destroy(warningMesh);
        if (fallbackMaterial != null) Destroy(fallbackMaterial);
    }
}
