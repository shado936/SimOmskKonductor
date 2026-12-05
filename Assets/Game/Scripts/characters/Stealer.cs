using UnityEngine;
using UnityEngine.Events;

public class Stealer : MonoBehaviour
{
    public OplataPeopls OplataPeopls;

    public UnityEvent Event_Stealer;

    public void CheckSteal()
    {
        if (!OplataPeopls.IsOplatil)
        {
            ScoreController.instance.AddStealer();
            Event_Stealer?.Invoke();
        }
    }
}
