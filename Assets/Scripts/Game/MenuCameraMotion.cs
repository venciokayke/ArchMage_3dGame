using UnityEngine;

public class MenuCameraMotion : MonoBehaviour
{
    public Vector2 deslocamento=new Vector2(0.35f,0.15f);
    public Vector2 rotacao=new Vector2(1.5f,2);
    [Min(0.1f)] public float suavidade=3;
    Vector3 origem;
    Quaternion orientacao;
    void Awake() { origem=transform.localPosition;orientacao=transform.localRotation; }
    void LateUpdate()
    {
        var cursor=new Vector2(Mathf.Clamp(Input.mousePosition.x/Mathf.Max(1,Screen.width)*2-1,-1,1),Mathf.Clamp(Input.mousePosition.y/Mathf.Max(1,Screen.height)*2-1,-1,1));
        float t=1-Mathf.Exp(-suavidade*Time.unscaledDeltaTime);
        transform.localPosition=Vector3.Lerp(transform.localPosition,origem+new Vector3(cursor.x*deslocamento.x,cursor.y*deslocamento.y,0),t);
        transform.localRotation=Quaternion.Slerp(transform.localRotation,orientacao*Quaternion.Euler(-cursor.y*rotacao.x,cursor.x*rotacao.y,0),t);
    }
}
