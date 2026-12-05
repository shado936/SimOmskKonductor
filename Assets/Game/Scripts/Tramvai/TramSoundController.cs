using UnityEngine;

public class TramSoundController : MonoBehaviour
{
    [Header("Ссылки")]
    [Tooltip("Контроллер трамвая (если не задан — найдётся автоматически)")]
    public TramController tram;

    [Header("AudioSources")]
    [Tooltip("Источник звука езды (должен быть loop = true, playOnAwake = true)")]
    public AudioSource driveSource;

    [Tooltip("Источник звука торможения (loop = false, playOnAwake = false)")]
    public AudioSource brakeSource;

    [Header("Настройки звука езды")]
    [Tooltip("Громкость при максимальной скорости")]
    [Range(0f, 1f)]
    public float maxDriveVolume = 1f;

    [Tooltip("Громкость при минимальной (но не нулевой) скорости")]
    [Range(0f, 1f)]
    public float minDriveVolume = 0f;

    [Tooltip("Скорость, при которой громкость = maxDriveVolume (обычно = maxSpeed трамвая)")]
    public float maxSpeedForVolume = 5f;

    [Tooltip("Плавность изменения громкости (чем больше — тем быстрее реагирует)")]
    public float volumeLerpSpeed = 8f;

    [Tooltip("Скорость ниже этого значения считается остановкой — звук езды выключается")]
    public float stopSpeedThreshold = 0.05f;

    [Header("Настройки звука торможения")]
    [Range(0f, 1f)]
    public float brakeVolume = 1f;

    [Tooltip("Задержка перед проигрыванием звука торможения (сек), чтобы не срабатывал на микро-подтормаживаниях")]
    public float brakePlayDelay = 0f;

    private float _targetDriveVolume = 0f;
    private float _brakeDelayTimer = 0f;
    private bool _brakePending = false;

    private void Awake()
    {
        if (tram == null)
            tram = GetComponent<TramController>();
        if (tram == null)
            tram = FindObjectOfType<TramController>();

        if (driveSource != null)
        {
            driveSource.loop = true;
            driveSource.playOnAwake = false;
            driveSource.volume = 0f;
            if (!driveSource.isPlaying)
                driveSource.Play();
        }

        if (brakeSource != null)
        {
            brakeSource.loop = false;
            brakeSource.playOnAwake = false;
            brakeSource.volume = brakeVolume;
        }
    }

    private void OnEnable()
    {
        if (tram == null) return;

        tram.Event_OnBrakingStart.AddListener(OnBrakingStart);
        tram.Event_OnStopped.AddListener(OnStopped);
        tram.Event_OnWaitStart.AddListener(OnStopped);
    }

    private void OnDisable()
    {
        if (tram == null) return;

        tram.Event_OnBrakingStart.RemoveListener(OnBrakingStart);
        tram.Event_OnStopped.RemoveListener(OnStopped);
        tram.Event_OnWaitStart.RemoveListener(OnStopped);
    }

    private void Update()
    {
        if (tram == null) return;

        // ===== ГРОМКОСТЬ ЕЗДЫ ОТ СКОРОСТИ =====
        float speed = tram.rb != null ? tram.rb.linearVelocity.magnitude : 0f;

        if (speed <= stopSpeedThreshold)
        {
            _targetDriveVolume = 0f;
        }
        else
        {
            float t = Mathf.Clamp01(speed / Mathf.Max(0.0001f, maxSpeedForVolume));
            _targetDriveVolume = Mathf.Lerp(minDriveVolume, maxDriveVolume, t);
        }

        if (driveSource != null)
        {
            driveSource.volume = Mathf.Lerp(
                driveSource.volume,
                _targetDriveVolume,
                Time.deltaTime * volumeLerpSpeed
            );
        }

        // ===== ОТЛОЖЕННЫЙ ЗАПУСК ТОРМОЖЕНИЯ =====
        if (_brakePending)
        {
            _brakeDelayTimer -= Time.deltaTime;
            if (_brakeDelayTimer <= 0f)
            {
                _brakePending = false;
                PlayBrakeSound();
            }
        }
    }

    private void OnBrakingStart()
    {
        if (brakePlayDelay <= 0f)
        {
            PlayBrakeSound();
            return;
        }

        // Если трамвай уже успел остановиться — не играем
        if (tram != null && tram.IsWaiting) return;

        _brakePending = true;
        _brakeDelayTimer = brakePlayDelay;
    }

    private void OnStopped()
    {
        // Отменяем отложенный звук торможения — трамвай уже встал
        _brakePending = false;
    }

    private void PlayBrakeSound()
    {
        if (brakeSource == null || brakeSource.clip == null) return;

        // Чтобы не «заикалось» при частых событиях — перезапускаем с начала
        brakeSource.Stop();
        brakeSource.volume = brakeVolume;
        brakeSource.Play();
    }
}
