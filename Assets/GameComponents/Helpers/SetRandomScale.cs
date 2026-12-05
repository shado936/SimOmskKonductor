using UnityEngine;

public class SetRandomScale : MonoBehaviour
{
    [SerializeField] float MaxScale = 1.2f;
    [SerializeField] float MinScale = 0.8f;

    private void Start()
    {
        transform.localScale = Vector3.one * Random.Range(MinScale, MaxScale);
    }
}
