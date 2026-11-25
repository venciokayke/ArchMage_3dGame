using UnityEngine;

public class HealingFeedback : MonoBehaviour
{
    public UnityEngine.UI.Text texto;
    [Min(.1f)] public float duracao=1;
    [Min(0)] public float subida=.8f;
    public float Recuperado {get;private set;}
    [HideInInspector] public int versaoVisual;
    Transform alvo;
    Camera cameraJogo;
    Vector3 inicioTexto;
    Color cor;
    float tempo;
    public void Mostrar(Transform jogador,float quantidade)
    {
        alvo=jogador;Recuperado=quantidade;cameraJogo=Camera.main;
        if(texto!=null)
        {
            texto.text="+"+(quantidade<.1f?"<0,1":quantidade.ToString("0.#"))+" HP";
            inicioTexto=texto.transform.parent.localPosition+(cameraJogo!=null?cameraJogo.transform.up:Vector3.up)*.65f;cor=texto.color;
            texto.transform.parent.localPosition=inicioTexto;
        }
    }
    void Update()
    {
        if(GamePause.Suspenso)return;
        if(alvo==null){Destroy(gameObject);return;}
        tempo+=Time.deltaTime;float t=Mathf.Clamp01(tempo/Mathf.Max(.1f,duracao));
        transform.position=alvo.position;
        if(texto!=null)
        {
            var canvas=texto.transform.parent;var up=cameraJogo!=null?cameraJogo.transform.up:Vector3.up;
            canvas.localPosition=inicioTexto+up*(subida*(1-(1-t)*(1-t)));
            if(cameraJogo!=null)canvas.rotation=cameraJogo.transform.rotation;
            var color=cor;color.a*=1-t;texto.color=color;
        }
        if(t>=1)Destroy(gameObject);
    }
}
