using UnityEngine;

// A entrada precisa ficar neutra por um frame; soltar um clique antigo nao e um novo clique.
public sealed class ReleaseInputGate
{
    float liberadoEm;
    int frameSoltura=int.MaxValue;
    public void Reiniciar(float agora,float atraso)
    {liberadoEm=agora+Mathf.Max(0,atraso);frameSoltura=int.MaxValue;}
    public bool Atualizar(float agora,int frame,bool pressionado)
    {
        if(agora<liberadoEm)return false;
        if(frameSoltura==int.MaxValue&&!pressionado)frameSoltura=frame;
        return frame>frameSoltura;
    }
    public static bool Pressionado()
    {
        return Input.GetMouseButton(0)||Input.GetMouseButton(1)||Input.GetMouseButton(2)||
            Input.GetKey(KeyCode.Alpha1)||Input.GetKey(KeyCode.Alpha2)||Input.GetKey(KeyCode.Alpha3)||
            Input.GetKey(KeyCode.Keypad1)||Input.GetKey(KeyCode.Keypad2)||Input.GetKey(KeyCode.Keypad3)||
            Input.GetKey(KeyCode.Return)||Input.GetKey(KeyCode.KeypadEnter)||Input.GetKey(KeyCode.Space)||Input.GetKey(KeyCode.Q);
    }
}
