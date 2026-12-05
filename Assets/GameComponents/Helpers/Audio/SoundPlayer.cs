using UnityEngine;

public class SoundPlayer : MonoBehaviour
{
    [SerializeField] AudioClip AudioClip;

    public void PlaySound()
    {
        SoundPrefabSpawner.Instance.Play(AudioClip,gameObject.transform.position);
    }
}
