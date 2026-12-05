using UnityEngine;
using UnityEngine.Events;

public class GameController : MonoBehaviour
{
    public static GameController instance;

    public GameState CurrentGameState = GameState.Start;

    public UnityEvent Event_ChangeGameState;

    private void Awake()
    {
        instance = this;
    }

    public void SetGameState(GameState nesGameState)
    {
        CurrentGameState = nesGameState;
        Event_ChangeGameState?.Invoke();
    }
}

public enum GameState
{
    Start,
    Gameplay,
    Final,
}
