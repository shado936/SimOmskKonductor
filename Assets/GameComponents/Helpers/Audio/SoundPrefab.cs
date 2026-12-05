using UnityEngine;

public class SoundPrefab : MonoBehaviour
{
    [SerializeField] AudioSource audioSource;


    public void PlaySound(AudioClip sound)
    {
        if (sound != null)
        {
            audioSource.clip = sound;
            audioSource.Play(); // Воспроизводим звук

            InvokeFuncInDelayController.Instance.InvokeFuncDelay(audioSource.clip.length, Destroy);
        }
    }

    private void Destroy()
    {
        Destroy(gameObject);
    }
}