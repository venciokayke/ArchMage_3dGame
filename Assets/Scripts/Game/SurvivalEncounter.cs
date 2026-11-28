using UnityEngine;

[CreateAssetMenu(menuName="Underdog/Continuous Encounter")]
public class SurvivalEncounter : ScriptableObject
{
    public string nomeFase="Masmorra";
    [Min(1)] public int metaEliminacoes=40;
    [Min(0)] public int quantidadeInicial=3;
    [Min(0)] public float atrasoInicial=2;
    [Min(.1f)] public float intervaloInicial=1.8f, intervaloMinimo=.65f;
    [Min(1)] public int maxInicio=4,maxMeio=7,maxFinal=10;
    [Range(.01f,.99f)] public float inicioMeio=.33f,inicioFinal=.67f;
    [Tooltip("X=Warrior, Y=Rogue, Z=Mage. Pesos, nao percentuais.")]
    public Vector3 misturaInicio=new Vector3(7,2,0),misturaMeio=new Vector3(5,3,2),misturaFinal=new Vector3(4,3,3);
    [Tooltip("Eliminacoes para liberar cada especial existente. -1 desativa nesta fase.")]
    public int especialWarrior=15,especialRogue=20,especialMage=28;
    public int[] marcosBuff={10,20,30};
    public int Estagio(int eliminados)=>eliminados/(float)Mathf.Max(1,metaEliminacoes)>=inicioFinal?2:eliminados/(float)Mathf.Max(1,metaEliminacoes)>=inicioMeio?1:0;
    public int Limite(int eliminados)=>Estagio(eliminados)==0?maxInicio:Estagio(eliminados)==1?maxMeio:maxFinal;
    public float Intervalo(int eliminados)=>Mathf.Lerp(intervaloInicial,intervaloMinimo,Mathf.Clamp01(eliminados/(float)Mathf.Max(1,metaEliminacoes)));
    public Vector3 Mistura(int eliminados)=>Estagio(eliminados)==0?misturaInicio:Estagio(eliminados)==1?misturaMeio:misturaFinal;
    public bool Validar(out string erro)
    {
        erro="Configuracao de encontro invalida.";
        bool Finito(float n)=>!float.IsNaN(n)&&!float.IsInfinity(n);
        bool Pesos(Vector3 p)=>Finito(p.x)&&Finito(p.y)&&Finito(p.z)&&p.x>=0&&p.y>=0&&p.z>=0&&p.x+p.y+p.z>0;
        if(metaEliminacoes<1||quantidadeInicial<0||quantidadeInicial>maxInicio||maxInicio<1||maxMeio<maxInicio||maxFinal<maxMeio||
            !Finito(atrasoInicial)||atrasoInicial<0||!Finito(intervaloInicial)||!Finito(intervaloMinimo)||intervaloMinimo<.1f||intervaloInicial<intervaloMinimo||
            !Finito(inicioMeio)||!Finito(inicioFinal)||inicioMeio<=0||inicioFinal<=inicioMeio||inicioFinal>=1||!Pesos(misturaInicio)||!Pesos(misturaMeio)||!Pesos(misturaFinal)||marcosBuff==null)return false;
        int anterior=0;foreach(int marco in marcosBuff) {if(marco<=anterior||marco>=metaEliminacoes)return false;anterior=marco;}
        erro=null;return true;
    }
}
