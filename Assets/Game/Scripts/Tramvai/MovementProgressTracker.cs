using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class MovementProgressTracker : MonoBehaviour
{
    [Header("References")]
    [Tooltip("Ссылка на движущийся объект (трамвай)")]
    public Transform mover;

    [Tooltip("Ссылка на SmoothTargetMover — источник целей и стартовой точки")]
    public TramController moverScript;

    [Tooltip("Slider, отображающий прогресс (0..1)")]
    public Slider progressSlider;

    [Tooltip("Контейнер под иконки остановок (RectTransform)")]
    public RectTransform iconsContainer;

    [Tooltip("Префаб иконки остановки (Image)")]
    public GameObject stopIconPrefab;

    [Header("Icon Visuals")]
    public Color passedColor = Color.green;
    public Color futureColor = new Color(1f, 1f, 1f, 0.5f);
    public Color currentColor = Color.yellow;
    // Внутренние данные
    private float minX;
    private float maxX;
    private List<Image> iconImages = new List<Image>();
    private List<float> iconWorldX = new List<float>();

    private void Start()
    {
        if (mover == null || moverScript == null)
        {
            Debug.LogError("MovementProgressTracker: не заданы mover или moverScript!");
            return;
        }

        if (moverScript.Targets == null || moverScript.Targets.Length == 0)
        {
            Debug.LogError("MovementProgressTracker: у SmoothTargetMover нет целей!");
            return;
        }

        // Берём старт из мувера, а максимум — из крайней правой остановки
        minX = moverScript.transform.position.x;
        maxX = moverScript.FinalTarget.position.x;

        if (progressSlider != null)
        {
            progressSlider.minValue = 0f;
            progressSlider.maxValue = 1f;
            progressSlider.value = 0f;
            progressSlider.interactable = false;
        }

        // Форсируем пересчёт layout, чтобы rect.width был корректным
        Canvas.ForceUpdateCanvases();
        if (iconsContainer != null)
            LayoutRebuilder.ForceRebuildLayoutImmediate(iconsContainer);

        BuildStopIcons();
        UpdateProgress();
    }

    private void Update()
    {
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        if (mover == null) return;

        float currentX = mover.position.x;
        float range = maxX - minX;
        float progress = range > 0.0001f ? Mathf.Clamp01((currentX - minX) / range) : 0f;

        if (progressSlider != null)
            progressSlider.value = progress;

        int currentIdx = moverScript != null ? moverScript.CurrentTargetIndex : -1;

        for (int i = 0; i < iconImages.Count; i++)
        {
            if (iconImages[i] == null) continue;

            bool passed = currentX >= iconWorldX[i] - 0.01f;

            if (i == currentIdx && !moverScript.IsFinished)
                iconImages[i].color = currentColor;
            else if (passed)
                iconImages[i].color = passedColor;
            else
                iconImages[i].color = futureColor;
        }
    }

    private void BuildStopIcons()
    {
        foreach (var img in iconImages)
            if (img != null) Destroy(img.gameObject);
        iconImages.Clear();
        iconWorldX.Clear();

        if (iconsContainer == null || stopIconPrefab == null) return;

        float range = maxX - minX;
        if (range <= 0.0001f) return;

        StopStationController[] stops = moverScript.Targets;
        float width = iconsContainer.rect.width;

        for (int i = 0; i < stops.Length; i++)
        {
            if (stops[i] == null) continue;

            float worldX = stops[i].transform.position.x;
            float t = Mathf.Clamp01((worldX - minX) / range);

            GameObject iconGO = Instantiate(stopIconPrefab, iconsContainer);
            RectTransform rt = iconGO.GetComponent<RectTransform>();
            Image img = iconGO.GetComponent<Image>();

            if (rt != null)
            {
                rt.anchorMin = new Vector2(0f, 0.5f);
                rt.anchorMax = new Vector2(0f, 0.5f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(t * width, 0f);
            }

            if (img != null)
            {
                img.color = futureColor;
                img.raycastTarget = false;
            }

            iconImages.Add(img);
            iconWorldX.Add(worldX);
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        if (iconImages.Count > 0 && iconsContainer != null && maxX - minX > 0.0001f)
            RepositionIcons();
    }

    private void RepositionIcons()
    {
        float range = maxX - minX;
        if (range <= 0.0001f) return;

        float width = iconsContainer.rect.width;
        for (int i = 0; i < iconImages.Count; i++)
        {
            if (iconImages[i] == null) continue;
            float t = Mathf.Clamp01((iconWorldX[i] - minX) / range);
            iconImages[i].rectTransform.anchoredPosition = new Vector2(t * width, 0f);
        }
    }
}