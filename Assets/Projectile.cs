using System.Collections.Generic;
using UnityEngine;

public class Projectile : MonoBehaviour
{
    public float velocidade = 18f;
    public float tempoDeVida = 3f;
    public float dano = 25f;
    public float raio = 0.15f;
    public bool atingirJogador;
    public GameObject impactoPrefab;
    [Min(0)] public float raioExplosao;
    [Min(0.1f)] public float escalaImpacto=1;
    [Min(0)] public float empurrao;
    [Min(0)] public float duracaoEmpurrao=.28f;
    [HideInInspector] public Transform dono;
    private bool consumido;
    private bool tinhaDono;
    private Vida vidaDono;

    public void Configurar(Transform origem, float damage, float speed, bool contraJogador = false)
    {
        dono = origem;
        dano = damage;
        velocidade = speed;
        atingirJogador = contraJogador;
        tinhaDono = origem != null;
        vidaDono = origem != null ? origem.GetComponent<Vida>() : null;
    }

    void Start()
    {
        tinhaDono = dono != null;
        vidaDono = dono != null ? dono.GetComponent<Vida>() : null;
        Destroy(gameObject, tempoDeVida);
    }

    bool Ignorar(Collider collider)
    {
        if (collider.transform.IsChildOf(transform) || (dono != null && collider.transform.IsChildOf(dono))) return true;
        var vida = collider.GetComponentInParent<Vida>();
        return vida != null && (vida.EstaMorto || (vida.GetComponent<PlayerHp>() != null) != atingirJogador);
    }

    void Update()
    {
        if (GamePause.Suspenso) return;
        Avancar(Time.deltaTime);
    }

    public void Avancar(float deltaTime)
    {
        if (consumido||GamePause.EmRecompensa) return;
        if (tinhaDono && (dono == null || (vidaDono != null && vidaDono.EstaMorto)))
        { Destroy(gameObject); return; }
        // SphereCast nao informa colliders que ja envolvem a origem.
        Collider contato=null;
        foreach (var collider in Physics.OverlapSphere(transform.position, raio, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if(!Ignorar(collider))
            {
                if(collider.GetComponentInParent<Vida>()==null) {contato=collider;break;}
                if(contato==null)contato=collider;
            }
        // An explosion originating inside a solid could bypass its raycast; consume it safely instead.
        if(contato!=null) {Acertar(contato,transform.position,contato.GetComponentInParent<Vida>()!=null);return;}
        float distancia = Mathf.Max(0, velocidade) * Mathf.Max(0, deltaTime);
        RaycastHit? proximo = null;
        foreach (var hit in Physics.SphereCastAll(transform.position, raio, transform.forward, distancia,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!Ignorar(hit.collider) && (proximo == null || hit.distance < proximo.Value.distance)) proximo = hit;
        if (proximo != null)
        {
            transform.position+=transform.forward*proximo.Value.distance;
            Acertar(proximo.Value.collider, proximo.Value.point);return;
        }
        transform.position += transform.forward * distancia;
    }

    void Acertar(Collider alvo, Vector3 ponto,bool permitirArea=true)
    {
        if (consumido) return;
        consumido = true;
        UnderdogAudio.Play(raioExplosao>0?AudioCue.MageExplosion:alvo.GetComponentInParent<Vida>()!=null?AudioCue.MagicImpact:AudioCue.WallImpact,ponto);
        var vida = alvo.GetComponentInParent<Vida>();
        if (vida != null) AplicarDano(vida);
        if(raioExplosao>0&&permitirArea)DanoEmArea(vida);
        if (impactoPrefab != null)
        {
            var efeito=Instantiate(impactoPrefab,raioExplosao>0?transform.position:ponto,Quaternion.identity);
            efeito.transform.localScale*=escalaImpacto;
        }
        Destroy(gameObject);
    }
    void DanoEmArea(Vida direto)
    {
        var atingidos=new HashSet<Vida>();if(direto!=null)atingidos.Add(direto);
        foreach(var collider in Physics.OverlapSphere(transform.position,raioExplosao,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            if(Ignorar(collider))continue;
            var target=collider.GetComponentInParent<Vida>();if(target==null||atingidos.Contains(target))continue;
            // The cast center is outside the wall; starting at its surface could miss that same wall.
            var delta=target.transform.position+Vector3.up-transform.position;bool bloqueado=false;
            if(delta.sqrMagnitude>.0001f)
                foreach(var hit in Physics.RaycastAll(transform.position,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    if(!hit.transform.IsChildOf(transform)&&!((dono!=null)&&hit.transform.IsChildOf(dono))&&hit.collider.GetComponentInParent<Vida>()==null)bloqueado=true;
            if(bloqueado)continue;
            atingidos.Add(target);AplicarDano(target);
        }
    }
    void AplicarDano(Vida target)
    {
        float before=target.VidaAtual;target.ReceberDano(dano);
        if(atingirJogador||empurrao<=0||target.EstaMorto||target.VidaAtual>=before)return;
        var direction=raioExplosao>0?target.transform.position-transform.position:transform.forward;
        target.GetComponent<EnemyAI>()?.ImpactoLeve(direction.sqrMagnitude>.0001f?direction:transform.forward,empurrao,duracaoEmpurrao);
    }
}
