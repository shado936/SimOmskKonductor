using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class IteractController : MonoBehaviour
{
    [SerializeField] CircleZone2D CircleZone2D;

    [HideInInspector] public IteractObject CurrentIteractObject;
    public UnityEvent Event_PressE;

    private void Update()
    {
        UpdateIteract();
        if (Input.GetKeyDown(KeyCode.E))
        {
            InvokeIteract();
            Event_PressE?.Invoke();
        }
    }

    public void UpdateIteract()
    {
        IteractObject newIteractObject = CircleZone2D.GetAllObjects<IteractObject>()
            .OrderBy(obj => Vector2.Distance(transform.position, obj.transform.position))
            .FirstOrDefault();

        // Если текущий объект изменился (в т.ч. стал null) — снимаем выделение со старого
        if (CurrentIteractObject != newIteractObject)
        {
            if (CurrentIteractObject != null)
            {
                CurrentIteractObject.NotSelect();
            }

            CurrentIteractObject = newIteractObject;

            if (CurrentIteractObject != null)
            {
                CurrentIteractObject.Select();
            }
        }
    }

    public void InvokeIteract()
    {
        if (CurrentIteractObject != null)
        {
            CurrentIteractObject.InvokeIteract();
        }
    }
}