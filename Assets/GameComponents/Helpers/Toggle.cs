using UnityEngine;
using UnityEngine.Events;

public class Toggle : MonoBehaviour
{
    public bool CurrentState = false;

    public UnityEvent Event_ToggleOn;
    public UnityEvent Event_ToggleOff;
    public UnityEvent Event_ToggleChanget;

    public void ChangeToggle()
    {
        CurrentState = !CurrentState;
        Event_ToggleChanget?.Invoke();
        if( CurrentState)
        {
            Event_ToggleOn?.Invoke();
        }
        else
        {
            Event_ToggleOff?.Invoke();
        }
    }
}
