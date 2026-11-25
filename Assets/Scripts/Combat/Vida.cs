using UnityEngine;
using UnityEngine.Events;

public class Vida : MonoBehaviour
{
    [Min(1f)] public float vidaMaxima = 100f;
    [Min(0f)] public float invulnerabilidade;
    [Range(0, 0.8f)] public float reducaoDano;
    public UnityEvent<float> aoReceberDano = new UnityEvent<float>();
    public UnityEvent<float> aoCurar = new UnityEvent<float>();
    public UnityEvent aoMorrer = new UnityEvent();
    public float VidaAtual { get; private set; }
    public bool EstaMorto { get; private set; }
    private float vulneravelEm = float.NegativeInfinity;
    private float protecaoAte = float.NegativeInfinity;
    private float protecao;
    public float ProtecaoAtual => !EstaMorto && Time.time < protecaoAte ? protecao : 0;
    public void Proteger(float reducao, float duracao)
    {
        if (EstaMorto || duracao <= 0 || float.IsNaN(reducao) || float.IsInfinity(reducao)) return;
        protecao = Mathf.Clamp(reducao, 0, 0.75f);
        protecaoAte = Time.time + duracao;
    }
    public void CancelarProtecao() { protecaoAte = float.NegativeInfinity; }
    [System.NonSerialized] public bool aceitaDano = true;

    void Awake() { VidaAtual = vidaMaxima; }

    public void ReceberDano(float quantidade)
    {
        if (GamePause.EmRecompensa || !aceitaDano || EstaMorto || quantidade <= 0 || float.IsNaN(quantidade) || float.IsInfinity(quantidade) || Time.time < vulneravelEm) return;
        quantidade *= 1 - Mathf.Clamp(reducaoDano, 0, 0.8f);
        quantidade *= 1 - ProtecaoAtual;
        VidaAtual = Mathf.Max(0, VidaAtual - quantidade);
        vulneravelEm = Time.time + Mathf.Max(0, invulnerabilidade);
        bool morreu = VidaAtual <= 0;
        EstaMorto = morreu;
        aoReceberDano?.Invoke(quantidade);
        if (morreu) aoMorrer?.Invoke();
    }

    public void Curar(float quantidade)
    {
        if (!EstaMorto && quantidade > 0 && !float.IsInfinity(quantidade) && !float.IsNaN(quantidade))
        {
            float antes=VidaAtual;
            VidaAtual = Mathf.Min(vidaMaxima, VidaAtual + quantidade);
            if(VidaAtual>antes)aoCurar?.Invoke(VidaAtual-antes);
        }
    }

    public void DefinirMaximo(float maximo, bool preencher = false)
    {
        vidaMaxima = Mathf.Max(1, maximo);
        if (!EstaMorto) VidaAtual = preencher ? vidaMaxima : Mathf.Min(VidaAtual, vidaMaxima);
    }
    public void RestaurarVida(float atual)
    {
        if(!EstaMorto && !float.IsNaN(atual) && !float.IsInfinity(atual)) VidaAtual=Mathf.Clamp(atual,1,vidaMaxima);
    }
}
