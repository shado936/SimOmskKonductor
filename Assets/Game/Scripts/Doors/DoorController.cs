using UnityEngine;

public class DoorController : MonoBehaviour
{
    public static DoorController Instance { get; private set; }

    [SerializeField] Door[] Doors;

    private void Awake()
    {
        Instance = this;
    }

    public void OpenDoors()
    {
        foreach(var door in Doors)
        {
            door.Animator.SetBool("IsOpen", true);
            door.AudioSourceOpen.Play();
        }
    }


    public void ClousDoors()
    {
        foreach (var door in Doors)
        {
            door.Animator.SetBool("IsOpen", false);
            door.AudioSourceClouse.Play();
        }
    }

    public Transform GetRandomDoor()
    {
        return Doors[Random.Range(0, Doors.Length)].MovPoint;
    }
}

[System.Serializable]
public class Door
{
    public Transform MovPoint;
    public Animator Animator;
    public AudioSource AudioSourceOpen;
    public AudioSource AudioSourceClouse;
}
