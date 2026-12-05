using UnityEngine;
using TMPro;

public class ViewScore : MonoBehaviour
{
    [Header("Texts")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text stealersText;
    [SerializeField] private TMP_Text powtorsText;
    [SerializeField] private TMP_Text lossText;

    [Header("Loss Text Format")]
    [Tooltip("{0} — сумма потерь, {1} — безбилетники, {2} — разозлённые")]
    [SerializeField] private string lossFormat = "Потери: -{0}  (зайцы: {1}, злые: {2})";

    [Header("Quality Levels")]
    [Tooltip("Объекты уровней качества. Индекс 0 — лучший, последний — худший. Активен ровно один.")]
    [SerializeField] private GameObject[] qualityLevelObjects;

    private void OnEnable()
    {
        if (ScoreController.instance != null)
            ScoreController.instance.OnScoreChanged += Refresh;

        Refresh();
    }

    private void OnDisable()
    {
        if (ScoreController.instance != null)
            ScoreController.instance.OnScoreChanged -= Refresh;
    }

    private void Refresh()
    {
        var sc = ScoreController.instance;
        if (sc == null) return;

        if (scoreText != null)
            scoreText.text = "Счёт:" + sc.CurrentScore.ToString();

        if (stealersText != null)
            stealersText.text = "зайцы:" + sc.CountStealersTotal.ToString();

        if (powtorsText != null)
            powtorsText.text = "недовольные:" + sc.CountPowtorsTotal.ToString();

        if (lossText != null)
            lossText.text = string.Format(lossFormat, sc.TotalLoss, sc.CountStealersTotal * -(sc.stealerPenalty), sc.CountPowtorsTotal * -(sc.powtorPenalty));

        UpdateQualityLevel(sc.QualityLevel);
    }

    private void UpdateQualityLevel(int activeIndex)
    {
        if (qualityLevelObjects == null || qualityLevelObjects.Length == 0) return;

        // Страховка: индекс всегда в пределах массива
        if (activeIndex < 0) activeIndex = 0;
        if (activeIndex >= qualityLevelObjects.Length) activeIndex = qualityLevelObjects.Length - 1;

        // Активен ровно один объект
        for (int i = 0; i < qualityLevelObjects.Length; i++)
        {
            if (qualityLevelObjects[i] != null)
                qualityLevelObjects[i].SetActive(i == activeIndex);
        }
    }
}