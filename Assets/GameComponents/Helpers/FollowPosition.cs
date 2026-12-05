using UnityEngine;

public class FollowPosition : MonoBehaviour
{
    [SerializeField] Transform Target;

    private void Update()
    {
        transform.position = Target.position;
    }
}