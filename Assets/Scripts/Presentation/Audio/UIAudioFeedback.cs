using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
public sealed class UIAudioFeedback : MonoBehaviour,IPointerEnterHandler,ISelectHandler
{
    private double next;
    void Awake()=>GetComponent<Button>().onClick.AddListener(Sound);
    void Sound(){if(Time.unscaledTimeAsDouble<next)return;next=Time.unscaledTimeAsDouble+.09;GameAudio.Play(GameSound.UI,Vector3.zero);}
    public void OnPointerEnter(PointerEventData data){if(GetComponent<Button>().IsInteractable())Sound();}
    public void OnSelect(BaseEventData data){if(GetComponent<Button>().IsInteractable())Sound();}
}
