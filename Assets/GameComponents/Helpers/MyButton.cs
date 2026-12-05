using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class MyButton : MonoBehaviour, 
    IPointerClickHandler, 
    ISubmitHandler,
    IPointerEnterHandler,
    IPointerExitHandler,
    IPointerDownHandler,
    IPointerUpHandler
{
    // События
    public UnityEvent onClick = new UnityEvent();
    public UnityEvent<PointerEventData> onPointerEnter = new UnityEvent<PointerEventData>();
    public UnityEvent<PointerEventData> onPointerExit = new UnityEvent<PointerEventData>();
    public UnityEvent<PointerEventData> onPointerDown = new UnityEvent<PointerEventData>();
    public UnityEvent<PointerEventData> onPointerUp = new UnityEvent<PointerEventData>();
    public UnityEvent<PointerEventData> onPointerClick = new UnityEvent<PointerEventData>();
    public UnityEvent onSubmit = new UnityEvent();

    // Просто вызываем события
    public virtual void OnPointerEnter(PointerEventData eventData)
    {
        onPointerEnter.Invoke(eventData);
    }

    public virtual void OnPointerExit(PointerEventData eventData)
    {
        onPointerExit.Invoke(eventData);
    }

    public virtual void OnPointerDown(PointerEventData eventData)
    {
        onPointerDown.Invoke(eventData);
    }

    public virtual void OnPointerUp(PointerEventData eventData)
    {
        onPointerUp.Invoke(eventData);
    }

    public virtual void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            onPointerClick.Invoke(eventData);
            onClick.Invoke();
        }
    }

    public virtual void OnSubmit(BaseEventData eventData)
    {
        onSubmit.Invoke();
        onClick.Invoke();
    }
}