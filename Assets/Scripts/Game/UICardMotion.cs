using UnityEngine;
using UnityEngine.EventSystems;

public class UICardMotion : MonoBehaviour,IPointerEnterHandler,IPointerExitHandler
{
    CanvasGroup group;
    float age;
    bool hover;
    void Awake() { group=gameObject.AddComponent<CanvasGroup>(); }
    void OnEnable() { age=0;hover=false; }
    public void OnPointerEnter(PointerEventData data) { hover=true;var button=GetComponent<UnityEngine.UI.Button>();if(button!=null&&button.interactable)UnderdogAudio.Play(AudioCue.UIHover,Vector3.zero); }
    public void OnPointerExit(PointerEventData data) { hover=false; }
    void Update()
    {
        age+=Time.unscaledDeltaTime;group.alpha=Mathf.Clamp01(age/0.2f);
        transform.localScale=Vector3.Lerp(transform.localScale,Vector3.one*(hover?1.035f:1),1-Mathf.Exp(-12*Time.unscaledDeltaTime));
    }
}
