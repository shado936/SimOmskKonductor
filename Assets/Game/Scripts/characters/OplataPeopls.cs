using UnityEngine;
using UnityEngine.Events;

public class OplataPeopls : MonoBehaviour
{
    public bool IsOplatil = false;

    public UnityEvent Event_Oplata;
    public UnityEvent Event_IYzeOplata;

    public void Oplata()
    {
        if (!IsOplatil)
        {
            IsOplatil = true;
            Event_Oplata?.Invoke();
        }
        else
        {
            ScoreController.instance.AddPowtor();
            Event_IYzeOplata?.Invoke();
        }
    }
}
