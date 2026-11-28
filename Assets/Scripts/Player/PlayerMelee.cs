using System.Collections.Generic;
using UnityEngine;

// Reutiliza o ciclo de solicitacao/evento/cancelamento e os atributos do PlayerCombat.
[DefaultExecutionOrder(50)]
[RequireComponent(typeof(PlayerCombat))]
public class PlayerMelee : MonoBehaviour
{
    public string[] estadosCombo = { "Upper Body.Combo0", "Upper Body.Combo1", "Upper Body.Combo2" };
    [Min(0)] public float intervaloReset = 1.1f;
    [Min(0)] public float alcance = 2.4f;
    [Range(1,360)] public float angulo = 110;
    [Min(0)] public float alcancePesado = 3.5f;
    [Header("Impacto defensivo do combo")]
    [Min(0)] public float empurraoPrimario = 9;
    [Min(0)] public float duracaoEmpurraoPrimario = 0.28f;
    [Min(0.1f)] public float intervaloEmpurraoPrimario = 1.2f;
    float proximoEmpurraoPrimario = float.NegativeInfinity;
    [SerializeField,HideInInspector] int versaoImpacto;
    public TrailRenderer rastro;
    public GameObject impacto;
    [Header("Giro e defesa do circular")]
    public Transform pivoVisual;
    [Min(0.1f)] public float duracaoGiro = 0.65f;
    [Range(0,0.75f)] public float mitigacaoCircular = 0.5f;
    [Min(0)] public float duracaoDefesa = 0.85f;
    float inicioGiro = float.NegativeInfinity;
    Quaternion rotacaoVisual;
    bool girando;
    Vida vida;
    public bool EmGiro => girando && Time.time < inicioGiro + duracaoGiro;
    public bool Defendendo => vida != null && vida.ProtecaoAtual > 0;
    int combo;
    float ultimo = float.NegativeInfinity;
    PlayerCombat combat;
    void Awake()
    {
        combat = GetComponent<PlayerCombat>(); vida = GetComponent<Vida>();
        if(versaoImpacto==0)
        {
            if(Mathf.Approximately(empurraoPrimario,6)&&Mathf.Approximately(duracaoEmpurraoPrimario,.16f)){empurraoPrimario=9;duracaoEmpurraoPrimario=.28f;}
            versaoImpacto=1;
        }
    }
    public string EstadoCombo()
    {
        if(Time.time-ultimo>intervaloReset) combo=0;
        return estadosCombo.Length==0 ? combat.estadoPrimario : estadosCombo[combo%estadosCombo.Length];
    }
    public void Aceitar(int tipo)
    {
        if(tipo==0) { combo++; ultimo=Time.time; }
        if(tipo==1)
        {
            inicioGiro=Time.time;girando=true;
            if(pivoVisual!=null)rotacaoVisual=pivoVisual.localRotation;
            if(vida!=null)vida.Proteger(mitigacaoCircular,duracaoDefesa);
        }
        if(rastro!=null) { rastro.Clear(); rastro.emitting=true; }
    }
    public void Cancelar()
    {
        if(rastro!=null)rastro.emitting=false;
        if(girando&&pivoVisual!=null)pivoVisual.localRotation=rotacaoVisual;
        girando=false;
        if(vida!=null)vida.CancelarProtecao();
    }
    void LateUpdate()
    {
        if(GamePause.Suspenso||!girando)return;
        if(vida!=null&&vida.EstaMorto){Cancelar();return;}
        float t=Mathf.Clamp01((Time.time-inicioGiro)/Mathf.Max(0.1f,duracaoGiro));
        if(pivoVisual!=null)pivoVisual.localRotation=rotacaoVisual*Quaternion.Euler(0,t*360,0);
        if(t>=1){girando=false;if(pivoVisual!=null)pivoVisual.localRotation=rotacaoVisual;if(rastro!=null)rastro.emitting=false;}
    }
    public void Golpear(int tipo)
    {
        if(!isActiveAndEnabled||GamePause.Suspenso)return;
        if(tipo!=1&&rastro!=null)rastro.emitting=false;
        float radius=tipo==0?alcance:tipo==1?combat.explosao.raio:alcancePesado;
        float cone=tipo==1?360:tipo==0?angulo:90;
        float damage=tipo==0?combat.danoPrimario:tipo==1?combat.explosao.dano:combat.rajada.dano;
        var own=GetComponent<Vida>();
        if(own==null||own.EstaMorto) return;
        var hits=new HashSet<Vida>();
        bool podeEmpurrar=tipo==0&&Time.time>=proximoEmpurraoPrimario&&empurraoPrimario>0&&duracaoEmpurraoPrimario>0;
        bool empurrou=false;
        bool somImpacto=false;
        UnderdogAudio.Play(tipo==0?AudioCue.WarriorSwing:tipo==1?AudioCue.WarriorSpin:AudioCue.WarriorHeavy,transform.position,transform,true);
        foreach(var collider in Physics.OverlapSphere(transform.position,radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
        {
            var target=collider.GetComponentInParent<Vida>();
            if(target==null||target==own||target.EstaMorto||target.GetComponent<PlayerHp>()!=null||!hits.Add(target))continue;
            Vector3 delta=Vector3.ProjectOnPlane(target.transform.position-transform.position,Vector3.up);
            if(Vector3.Angle(transform.forward,delta)>cone*0.5f)continue;
            bool blocked=false;
            foreach(var hit in Physics.RaycastAll(transform.position+Vector3.up,delta.normalized,delta.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                if(!hit.transform.IsChildOf(transform)&&hit.collider.GetComponentInParent<Vida>()==null)blocked=true;
            if(blocked)continue;
            float before=target.VidaAtual; target.ReceberDano(damage);
            if(!somImpacto&&target.VidaAtual<before){somImpacto=true;UnderdogAudio.Play(AudioCue.BladeImpact,target.transform.position);}
            if(impacto!=null&&target.VidaAtual<before){var feedback=Instantiate(impacto,target.transform.position+Vector3.up*0.3f,Quaternion.identity);feedback.transform.localScale*=0.18f;}
            if(tipo==0&&target.VidaAtual<before&&!target.EstaMorto)
            {
                var enemy=target.GetComponent<EnemyAI>();
                if(enemy!=null&&enemy.ImpactoLeve(delta.sqrMagnitude>.0001f?delta:transform.forward,podeEmpurrar?empurraoPrimario:0,duracaoEmpurraoPrimario))empurrou=true;
            }
            if(tipo>0&&target.VidaAtual<before&&!target.EstaMorto)
                target.GetComponent<EnemyAI>()?.Empurrar(delta,tipo==1?combat.explosao.empurrao:combat.rajada.empurrao,0.25f);
        }
        if(empurrou)proximoEmpurraoPrimario=Time.time+Mathf.Max(.1f,intervaloEmpurraoPrimario);
        var effect=tipo==0?null:tipo==1?combat.explosao.efeito:combat.rajada.efeito;
        if(effect!=null) { var item=Instantiate(effect,transform.position+transform.forward*(tipo==2?1:0)+Vector3.up*0.1f,Quaternion.identity); item.transform.localScale*=radius; }
    }
    void OnDisable() { Cancelar(); combo=0; }
}
