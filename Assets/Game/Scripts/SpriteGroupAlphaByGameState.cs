using System.Collections;
using UnityEngine;

[RequireComponent(typeof(SpriteGroupAlpha))]
public class SpriteGroupAlphaByGameState : MonoBehaviour
{
    [SerializeField] private float _duration = 0.5f;

    [Tooltip("Целевая альфа, когда состояние == Gameplay")]
    [Range(0f, 1f)]
    [SerializeField] private float _gameplayAlpha = 0f;

    [Tooltip("Целевая альфа в остальных состояниях")]
    [Range(0f, 1f)]
    [SerializeField] private float _otherAlpha = 1f;

    private SpriteGroupAlpha _group;
    private Coroutine _fadeRoutine;
    private float _currentAlpha = 1f;

    private void Awake()
    {
        _group = GetComponent<SpriteGroupAlpha>();
        _currentAlpha = _group.Alpha;
    }

    private void Start()
    {
        if (GameController.instance != null)
            GameController.instance.Event_ChangeGameState.AddListener(OnGameStateChanged);

        // применяем текущее состояние сразу (например, если объект включился посреди игры)
        if (GameController.instance != null)
            OnGameStateChanged();
    }

    private void OnGameStateChanged()
    {
        if (GameController.instance == null) return;

        float target = GameController.instance.CurrentGameState == GameState.Gameplay
            ? _gameplayAlpha
            : _otherAlpha;

        if (_fadeRoutine != null) StopCoroutine(_fadeRoutine);
        _fadeRoutine = StartCoroutine(FadeTo(target));
    }

    private IEnumerator FadeTo(float target)
    {
        float start = _currentAlpha;
        float t = 0f;

        if (_duration <= 0f)
        {
            _currentAlpha = target;
            _group.SetAlpha(target);
            _fadeRoutine = null;
            yield break;
        }

        while (t < 1f)
        {
            t += Time.deltaTime / _duration;
            _currentAlpha = Mathf.Lerp(start, target, Mathf.Clamp01(t));
            _group.SetAlpha(_currentAlpha);
            yield return null;
        }

        _currentAlpha = target;
        _group.SetAlpha(target);
        _fadeRoutine = null;
    }
}