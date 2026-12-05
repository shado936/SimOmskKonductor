using UnityEngine;
using UnityEngine.Events;

public class ScoreController : MonoBehaviour
{
    public static ScoreController instance;

    [HideInInspector] public int CountStealers = 0;
    [HideInInspector] public int CountPowtors = 0;

    [Header("Scoring")]
    [Tooltip("Базовый счёт, от которого отнимаются потери")]
    [SerializeField] private int baseScore = 100;
    [SerializeField] public int stealerPenalty = 3;
    [SerializeField] public int powtorPenalty = 1;

    [Header("Quality Thresholds")]
    [Tooltip("Пороги по УБЫВАНИЮ (от лучшего к худшему). " +
             "qualityThresholds[i] — минимальный счёт, при котором активен уровень i. " +
             "Пример: {100, 90, 35} → 100..∞ = ур.0, 90..99 = ур.1, 35..89 = ур.2, <35 = ур.3.")]
    [SerializeField] private int[] qualityThresholds = { 100, 90, 35 };

    // === События ===

    // Старое событие (оставлено для обратной совместимости)
    public event System.Action OnScoreChanged;

    [Header("Unity Events")]
    [Tooltip("Вызывается при любом изменении счёта")]
    public UnityEvent onScoreChanged = new UnityEvent();

    [Tooltip("Вызывается при понижении счёта. Передаёт величину потери (положительное число)")]
    public UnityEvent<int> onScoreDecreased = new UnityEvent<int>();

    [Tooltip("Вызывается при повышении счёта. Передаёт величину прироста (положительное число)")]
    public UnityEvent<int> onScoreIncreased = new UnityEvent<int>();

    [Tooltip("Вызывается при смене уровня качества. Передаёт новый индекс уровня")]
    public UnityEvent<int> onQualityLevelChanged = new UnityEvent<int>();

    [Tooltip("Вызывается при добавлении Stealer")]
    public UnityEvent onStealerAdded = new UnityEvent();

    [Tooltip("Вызывается при добавлении Powtor")]
    public UnityEvent onPowtorAdded = new UnityEvent();

    // === Свойства ===

    public int CountStealersTotal => CountStealers;
    public int CountPowtorsTotal => CountPowtors;
    public int StealerLoss => CountStealers * stealerPenalty;
    public int PowtorLoss => CountPowtors * powtorPenalty;
    public int TotalLoss => StealerLoss + PowtorLoss;
    public int CurrentScore => baseScore - TotalLoss;
    public int BaseScore => baseScore;

    public int QualityLevel
    {
        get
        {
            int level = qualityThresholds.Length;
            for (int i = 0; i < qualityThresholds.Length; i++)
            {
                if (CurrentScore >= qualityThresholds[i])
                {
                    level = i;
                    break;
                }
            }
            return level;
        }
    }

    // Для отслеживания изменений счёта
    private int _lastScore;
    private int _lastQualityLevel;

    private void Awake()
    {
        instance = this;
        _lastScore = CurrentScore;
        _lastQualityLevel = QualityLevel;
    }

    // === Публичные методы ===

    public void AddStealer()
    {
        CountStealers++;
        onStealerAdded?.Invoke();
        NotifyScoreChanged();
    }

    public void AddPowtor()
    {
        CountPowtors++;
        onPowtorAdded?.Invoke();
        NotifyScoreChanged();
    }

    // === Внутренняя логика ===

    private void NotifyScoreChanged()
    {
        int newScore = CurrentScore;
        int delta = newScore - _lastScore;

        // Старое событие
        OnScoreChanged?.Invoke();

        // Новое общее событие
        onScoreChanged?.Invoke();

        // События повышения/понижения
        if (delta < 0)
            onScoreDecreased?.Invoke(-delta);
        else if (delta > 0)
            onScoreIncreased?.Invoke(delta);

        // Смена уровня качества
        int newLevel = QualityLevel;
        if (newLevel != _lastQualityLevel)
        {
            onQualityLevelChanged?.Invoke(newLevel);
            _lastQualityLevel = newLevel;
        }

        _lastScore = newScore;
    }
}