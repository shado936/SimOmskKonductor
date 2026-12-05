using UnityEngine;
using UnityEngine.Events;

public class IteractObject : MonoBehaviour
{
    [SerializeField] SpriteRenderer target;

    public UnityEvent Event_Iteract;
    public UnityEvent Event_SelectTarget;
    public UnityEvent Event_NotSelectTarget;

    public void InvokeIteract()
    {
        Event_Iteract?.Invoke();
    }

    public void Select()
    {
        target.material.SetFloat("_EnableGlow", 1);
        Event_SelectTarget?.Invoke();
    }

    public void NotSelect()
    {
        target.material.SetFloat("_EnableGlow", 0);
        Event_NotSelectTarget?.Invoke();
    }
}