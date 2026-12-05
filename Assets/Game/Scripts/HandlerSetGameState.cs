using UnityEngine;

public class HandlerSetGameState : MonoBehaviour
{
    public GameState gameState;

    public void Set()
    {
        GameController.instance.SetGameState(gameState);
    }
}
