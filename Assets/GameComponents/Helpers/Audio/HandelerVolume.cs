using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class HandlerVolume : MonoBehaviour
{
    [SerializeField] Slider Slider;
    [SerializeField] AudioMixer AudioMixer;
    [SerializeField] string Path;

    private bool isChanget;

    private void Start()
    {
        if (!isChanget)
        {
            AudioMixer.GetFloat(Path, out float currentVolume);
            Slider.value = Mathf.Clamp01((currentVolume + 20f) / 40f);
        }
    }

    public void SetVolume(float volume)
    {
        isChanget = true;
        AudioMixer.SetFloat(Path, volume != 0 ? Mathf.Lerp(-20,20,volume): -80);
        AudioMixer.GetFloat(Path, out float currentVolume);
    }
}
