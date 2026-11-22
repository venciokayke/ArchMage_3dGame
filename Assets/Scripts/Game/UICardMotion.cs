using UnityEngine;
using UnityEngine.EventSystems;

public class UICardMotion : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    CanvasGroup group;
    float age;
    bool hover;
    void Awake() { group=gameObject.AddComponent<CanvasGroup>(); }
    void OnEnable() { age=0;hover=false; }
    public void OnPointerEnter(PointerEventData data) { hover=true; }
    public void OnPointerExit(PointerEventData data) { hover=false; }
    void Update()
    {
        if(GamePause.Pausado)return;
        age+=Time.unscaledDeltaTime;group.alpha=Mathf.Clamp01(age/0.2f);
        transform.localScale=Vector3.Lerp(transform.localScale,Vector3.one*(hover?1.035f:1),1-Mathf.Exp(-12*Time.unscaledDeltaTime));
    }
}
