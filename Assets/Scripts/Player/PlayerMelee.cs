using System.Collections.Generic;
using UnityEngine;

// Reutiliza o ciclo de solicitacao/evento/cancelamento e os atributos do PlayerCombat.
[RequireComponent(typeof(PlayerCombat))]
public class PlayerMelee : MonoBehaviour
{
    public string[] estadosCombo = { "Upper Body.Combo0", "Upper Body.Combo1", "Upper Body.Combo2" };
    [Min(0)] public float intervaloReset = 1.1f;
    [Min(0)] public float alcance = 2.4f;
    [Range(1,360)] public float angulo = 110;
    [Min(0)] public float alcancePesado = 3.5f;
    public TrailRenderer rastro;
    public GameObject impacto;
    int combo;
    float ultimo = float.NegativeInfinity;
    PlayerCombat combat;
    void Awake() { combat = GetComponent<PlayerCombat>(); }
    public string EstadoCombo()
    {
        if(Time.time-ultimo>intervaloReset) combo=0;
        return estadosCombo.Length==0 ? combat.estadoPrimario : estadosCombo[combo%estadosCombo.Length];
    }
    public void Aceitar(int tipo)
    {
        if(tipo==0) { combo++; ultimo=Time.time; }
        if(rastro!=null) { rastro.Clear(); rastro.emitting=true; }
    }
    public void Cancelar() { if(rastro!=null) rastro.emitting=false; }
    public void Golpear(int tipo)
    {
        Cancelar();
        float radius=tipo==0?alcance:tipo==1?combat.explosao.raio:alcancePesado;
        float cone=tipo==1?360:tipo==0?angulo:90;
        float damage=tipo==0?combat.danoPrimario:tipo==1?combat.explosao.dano:combat.rajada.dano;
        var own=GetComponent<Vida>();
        if(own==null||own.EstaMorto) return;
        var hits=new HashSet<Vida>();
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
            if(impacto!=null&&target.VidaAtual<before){var feedback=Instantiate(impacto,target.transform.position+Vector3.up*0.3f,Quaternion.identity);feedback.transform.localScale*=0.18f;}
            if(tipo>0&&target.VidaAtual<before&&!target.EstaMorto)
                target.GetComponent<EnemyAI>()?.Empurrar(delta,tipo==1?combat.explosao.empurrao:combat.rajada.empurrao,0.25f);
        }
        var effect=tipo==0?null:tipo==1?combat.explosao.efeito:combat.rajada.efeito;
        if(effect!=null) { var item=Instantiate(effect,transform.position+transform.forward*(tipo==2?1:0)+Vector3.up*0.1f,Quaternion.identity); item.transform.localScale*=radius; }
    }
    void OnDisable() { Cancelar(); combo=0; }
}
