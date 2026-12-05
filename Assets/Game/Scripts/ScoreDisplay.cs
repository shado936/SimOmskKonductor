using System.Collections.Generic;
using UnityEngine;
using TMPro;
using DG.Tweening;

public class ScoreDisplay : MonoBehaviour
{
    [Header("Ссылки")]
    [SerializeField] private ScoreController scoreController;
    [Tooltip("Текст текущего счёта")]
    [SerializeField] private TextMeshProUGUI scoreText;

    [Tooltip("Родитель для всплывающих циферок (обычно RectTransform этого же Canvas)")]
    [SerializeField] private RectTransform spawnParent;

    [Tooltip("Префаб всплывающей циферки (TextMeshProUGUI + CanvasGroup)")]
    [SerializeField] private GameObject popupPrefab;

    [Header("Пул")]
    [SerializeField] private int initialPoolSize = 10;

    [Header("Анимация поп-апа")]
    [SerializeField] private float popupDuration = 0.8f;
    [SerializeField] private float popupRise = 80f;
    [SerializeField] private float popupScaleFrom = 0.6f;
    [SerializeField] private float popupScaleTo = 1.2f;

    [Header("Спавн")]
    [Tooltip("Отступ от краёв родителя, чтобы поп-ап не вылезал за границы")]
    [SerializeField] private Vector2 spawnPadding = new Vector2(20f, 20f);

    private readonly Queue<GameObject> _pool = new Queue<GameObject>();
    private readonly List<GameObject> _allPopups = new List<GameObject>();

    private void Awake()
    {
        if (scoreController == null)
            scoreController = ScoreController.instance;

        // Предзаполняем пул
        for (int i = 0; i < initialPoolSize; i++)
        {
            var go = CreatePopupInstance();
            go.SetActive(false);
            _pool.Enqueue(go);
        }
    }

    private void OnEnable()
    {
        if (scoreController != null)
        {
            scoreController.onScoreChanged.AddListener(RefreshScoreText);
            scoreController.onScoreDecreased.AddListener(OnScoreDecreased);
        }
        RefreshScoreText();
    }

    private void OnDisable()
    {
        if (scoreController != null)
        {
            scoreController.onScoreChanged.RemoveListener(RefreshScoreText);
            scoreController.onScoreDecreased.RemoveListener(OnScoreDecreased);
        }
    }

    // === Обновление текста ===

    private void RefreshScoreText()
    {
        if (scoreText != null && scoreController != null)
            scoreText.text = "Счёт:" + scoreController.CurrentScore.ToString();
    }

    // === Поп-ап потери счёта ===

    private void OnScoreDecreased(int loss)
    {
        if (loss <= 0) return;
        SpawnPopup(loss);
    }

    private void SpawnPopup(int loss)
    {
        GameObject go = GetFromPool();
        go.transform.SetParent(spawnParent, false);
        go.SetActive(true);

        var rt = go.GetComponent<RectTransform>();

        // Случайная точка внутри RectTransform родителя с учётом отступа
        rt.anchoredPosition = GetRandomAnchoredPosition();

        // Настраиваем текст
        var tmp = go.GetComponent<TextMeshProUGUI>();
        if (tmp != null)
            tmp.text = "-" + loss;

        // Анимация через DOTween
        var cg = go.GetComponent<CanvasGroup>();
        if (cg == null) cg = go.AddComponent<CanvasGroup>();
        cg.alpha = 1f;

        rt.localScale = Vector3.one * popupScaleFrom;

        Sequence seq = DOTween.Sequence();
        seq.Join(rt.DOAnchorPosY(rt.anchoredPosition.y + popupRise, popupDuration).SetEase(Ease.OutCubic));
        seq.Join(rt.DOScale(popupScaleTo, popupDuration * 0.4f).SetEase(Ease.OutBack));
        seq.Append(rt.DOScale(1f, popupDuration * 0.2f));
        seq.Join(cg.DOFade(0f, popupDuration * 0.5f).SetDelay(popupDuration * 0.5f));
        seq.OnComplete(() => ReturnToPool(go));
    }

    /// <summary>
    /// Случайная точка в локальных координатах RectTransform родителя,
    /// с учётом pivot-а и отступа от краёв.
    /// </summary>
    private Vector2 GetRandomAnchoredPosition()
    {
        if (spawnParent == null)
            return Vector2.zero;

        Rect rect = spawnParent.rect;

        // Доступная область с учётом отступа
        float minX = rect.xMin + spawnPadding.x;
        float maxX = rect.xMax - spawnPadding.x;
        float minY = rect.yMin + spawnPadding.y;
        float maxY = rect.yMax - spawnPadding.y;

        // Если отступ больше размеров — схлопываем в центр
        if (minX > maxX) { minX = maxX = rect.center.x; }
        if (minY > maxY) { minY = maxY = rect.center.y; }

        return new Vector2(
            Random.Range(minX, maxX),
            Random.Range(minY, maxY)
        );
    }

    // === Пул ===

    private GameObject CreatePopupInstance()
    {
        var go = Instantiate(popupPrefab, spawnParent);
        _allPopups.Add(go);
        return go;
    }

    private GameObject GetFromPool()
    {
        if (_pool.Count > 0)
            return _pool.Dequeue();

        // Пул пуст — создаём новый
        var go = CreatePopupInstance();
        return go;
    }

    private void ReturnToPool(GameObject go)
    {
        go.SetActive(false);
        _pool.Enqueue(go);
    }
}