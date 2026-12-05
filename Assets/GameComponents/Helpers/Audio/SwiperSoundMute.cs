using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

public class SwiperSoundMute : MonoBehaviour
{
    [SerializeField] AudioMixer muteMixer;
    [SerializeField] Image image;
    [SerializeField] Sprite onSprite;
    [SerializeField] Sprite offSprite;

    bool isMuted = false;

    public void Swipe()
    {
        // Переключаем состояние звука
        isMuted = !isMuted;

        // Устанавливаем громкость в соответствии с состоянием
        muteMixer.SetFloat("mainVolume", isMuted ? -80f : 0f);

        // Меняем изображение в зависимости от состояния
        image.sprite = isMuted ? offSprite : onSprite;
    }
}
