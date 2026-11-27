using UnityEngine;

[DisallowMultipleComponent]
public class ActorAudio : MonoBehaviour
{
    Vida life;PlayerMovement movement;bool player;Vector3 last;float distance;
    public void Bind()
    {
        if(life!=null)return;life=GetComponent<Vida>();if(life==null)return;
        movement=GetComponent<PlayerMovement>();player=GetComponent<PlayerHp>()!=null;last=transform.position;
        life.aoReceberDano.AddListener(Hit);life.aoMorrer.AddListener(Death);
    }
    void Hit(float amount)
    {if(!life.EstaMorto)UnderdogAudio.Play(player?AudioCue.PlayerHit:AudioCue.EnemyHit,transform.position);}
    void Death(){UnderdogAudio.StopActor(transform);UnderdogAudio.Play(player?AudioCue.PlayerDeath:AudioCue.EnemyDeath,transform.position);}
    void LateUpdate()
    {
        Vector3 delta=Vector3.ProjectOnPlane(transform.position-last,Vector3.up);last=transform.position;
        if(UnderdogAudio.Instance==null||!player||life==null||life.EstaMorto||movement==null||!movement.enabled||movement.EstaDashando||movement.VelocidadeAtual<=.1f||GamePause.BloqueiaComandos||delta.magnitude>3){distance=0;return;}
        var cc=GetComponent<CharacterController>();if(cc==null||!cc.isGrounded)return;
        distance+=delta.magnitude;
        if(distance>=UnderdogAudio.Instance.catalog.footstepDistance){distance=0;UnderdogAudio.Play(AudioCue.Footstep,transform.position);}
    }
    void OnDisable(){UnderdogAudio.StopActor(transform);distance=0;last=transform.position;}
    void OnDestroy(){if(life!=null){life.aoReceberDano.RemoveListener(Hit);life.aoMorrer.RemoveListener(Death);}}
}
