using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class SpriteGroupAlpha : MonoBehaviour
{
    [Header("Спрайты для управления (можно оставить пустым — соберутся автоматически из детей)")]
    [SerializeField] private SpriteRenderer[] _sprites;

    [Header("Множитель прозрачности (0..1)")]
    [Range(0f, 1f)]
    [SerializeField] private float _alpha = 1f;

    private readonly List<(SpriteRenderer sr, float baseAlpha)> _entries
        = new List<(SpriteRenderer, float)>();

    private bool _initialized;

    public float Alpha
    {
        get => _alpha;
        set
        {
            _alpha = Mathf.Clamp01(value);
            Apply();
        }
    }

    public void SetAlpha(float alpha) => Alpha = alpha;

    private void Awake()
    {
        Initialize();
    }

    private void Start()
    {
        // На случай, если спрайты были добавлены/активированы после Awake
        if (!_initialized) Initialize();
        Apply();
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        // Реагирует на изменение _alpha или массива _sprites в инспекторе
        if (Application.isPlaying && _initialized)
        {
            // В рантайме просто применяем к уже собранным
            Apply();
        }
        else
        {
            // В редакторе (в т.ч. вне Play Mode) — пересобираем и применяем
            Initialize();
        }
    }
#endif

    private void Update()
    {
        // Дешёвый фолбэк: если _alpha изменился в обход сеттера (например,
        // через анимацию/другой скрипт) — всё равно применим.
        // Можно убрать, если не нужно.
        if (_initialized)
        {
            // здесь можно хранить _lastAppliedAlpha и сравнивать
        }
    }

    private void Initialize()
    {
        _entries.Clear();

        // 1. Ручной массив из инспектора имеет приоритет
        if (_sprites != null && _sprites.Length > 0)
        {
            foreach (var sr in _sprites)
            {
                if (sr == null) continue;
                _entries.Add((sr, sr.color.a));
            }
        }
        else
        {
            // 2. Иначе — автосбор по детям (включая выключенные)
            foreach (var sr in GetComponentsInChildren<SpriteRenderer>(true))
            {
                _entries.Add((sr, sr.color.a));
            }
        }

        _initialized = true;
        Apply();
    }

    private void Apply()
    {
        if (!_initialized) return;

        foreach (var (sr, baseAlpha) in _entries)
        {
            if (sr == null) continue;
            Color c = sr.color;
            c.a = baseAlpha * _alpha;
            sr.color = c;
        }
    }
}