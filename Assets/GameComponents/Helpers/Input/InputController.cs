using UnityEngine;
using UnityEngine.InputSystem;

public class InputController : MonoBehaviour,ILoaded
{
    [field: SerializeField] public int PriorityLoad { get; private set; } = 999;
    public static InputController Instance { get; private set; }
    [field: SerializeField] public PlayerInput PlayerInput { get; private set;  }

    public void Load()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
    }
    public void LastLoad()
    {
    }
}
