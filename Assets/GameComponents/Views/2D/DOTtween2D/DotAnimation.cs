using DG.Tweening;
using NaughtyAttributes;
using UnityEngine;
using UnityEngine.Events;

/// <summary>Настраиваемая анимация одного свойства объекта.</summary>
public class DotAnimation : MonoBehaviour
{
    // Порядок enum, имена полей и публичные методы сохранены для сцен и UnityEvent.
    public enum AnimationType { None, ScaleUp, PunchScale, FadeIn, FadeOut, Rotate, Bounce, Shake }
    public enum AnimationMode { OneShot, Toggle, Loop }
    public enum ScaleMode { Multiply, Absolute }
    public enum ScaleValueType { Float, Vector3 }
    public enum RotateValueType { Float, Vector3 }
    public enum RotateLoopMode { Incremental, Pendulum, Restart }

    [Header("Анимация")]
    public AnimationType selectedAnimation = AnimationType.ScaleUp;
    [Tooltip("OneShot: эффект с возвратом (FadeIn оставляет объект видимым). Toggle: вперёд/назад при каждом вызове. PunchScale, Bounce и Shake в Toggle проигрывают один полный эффект. Loop: повторение полного цикла.")]
    public AnimationMode mode = AnimationMode.OneShot;
    [Min(0.01f), Tooltip("Длительность полного цикла. В Toggle — длительность перехода в одну сторону.")]
    public float duration = 0.3f;
    public Ease easeType = Ease.OutQuad;
    public bool playOnEnable = true;
    [Tooltip("Продолжать анимацию при Time.timeScale = 0 (например, в меню паузы).")]
    public bool ignoreTimeScale;
    [ShowIf(nameof(IsLoopMode)), Min(-1), Tooltip("Количество полных циклов. -1 — бесконечно; 0 — не запускать.")]
    public int loopCount = -1;

    [Header("Масштаб")]
    [ShowIf(nameof(IsScaleAnimation))]
    public ScaleMode scaleMode = ScaleMode.Multiply;
    [ShowIf(nameof(IsScaleAnimation))]
    public ScaleValueType scaleValueType = ScaleValueType.Float;
    [ShowIf(nameof(ShowFloatScaleValue)), Tooltip("Значение для X и Y. Масштаб Z сохраняется.")]
    public float scaleValue = 1.2f;
    [ShowIf(nameof(ShowVector3ScaleValue))]
    public Vector3 scaleVector = new Vector3(1.5f, 1.5f, 1f);

    [Header("Вращение")]
    [ShowIf(nameof(IsRotateAnimation)), Tooltip("Float — угол по Z. Vector3 — отдельные углы по X, Y и Z.")]
    public RotateValueType rotateValueType = RotateValueType.Float;
    [ShowIf(nameof(ShowFloatRotateValue)), Tooltip("Угол относительно исходного локального поворота. Допускается больше 360°.")]
    public float rotateAngle = 45f;
    [ShowIf(nameof(ShowVector3RotateValue)), Tooltip("Углы по X, Y и Z относительно исходного локального поворота. Допускаются отрицательные значения и углы больше 360°.")]
    public Vector3 rotateVector = new Vector3(0f, 0f, 45f);
    [ShowIf(nameof(IsRotateLoop)), Tooltip("Incremental: накапливать заданный угол. Pendulum: качаться в обе стороны. Restart: повернуться и вернуться.")]
    public RotateLoopMode rotateLoopMode = RotateLoopMode.Pendulum;

    [Header("Прозрачность")]
    [ShowIf(nameof(IsFadeAnimation)), Range(0f, 1f)]
    [Tooltip("FadeOut: прозрачность исчезновения. FadeIn: начальная прозрачность, из которой объект появляется до своей исходной alpha. Для UI CanvasGroup добавляется автоматически.")]
    public float fadeTargetValue;

    [Header("Прыжок и тряска")]
    [ShowIf(nameof(IsBounceAnimation)), Min(0f), Tooltip("Высота в локальных единицах; для UI — в единицах RectTransform.")]
    public float bounceHeight = 1f;
    [ShowIf(nameof(IsShakeAnimation)), Tooltip("Сила тряски по X и Y. Ось Z не меняется.")]
    public Vector2 shakeStrength = new Vector2(0.5f, 0.5f);
    [ShowIf(nameof(IsVibrationAnimation)), Min(1)]
    public int vibrato = 10;
    [ShowIf(nameof(IsPunchAnimation)), Range(0f, 1f)]
    public float punchElasticity;

    [Header("События")]
    [Tooltip("Вызывается при старте анимации.")]
    public UnityEvent onAnimationStart;
    [Tooltip("Вызывается при завершении анимации. В режиме Loop не вызывается, если loopCount == -1.")]
    public UnityEvent onAnimationComplete;

    public bool IsPlaying => tween != null && tween.IsActive() && tween.IsPlaying();
    public bool IsToggled => toggled;

    private Tween tween;
    private AnimationType activeAnimation;
    private AnimationMode activeMode;
    private bool hasOriginalState;
    private bool toggled;
    private Vector3 originalScale;
    private Vector3 originalPosition;
    private Quaternion originalRotation;
    private float originalAlpha;
    private Vector3 rotationOffset;
    private RectTransform rectTransform;
    private CanvasGroup canvasGroup;
    private SpriteRenderer spriteRenderer;

    private bool IsScaleAnimation() => selectedAnimation == AnimationType.ScaleUp || IsPunchAnimation();
    private bool IsPunchAnimation() => selectedAnimation == AnimationType.PunchScale;
    private bool ShowFloatScaleValue() => IsScaleAnimation() && scaleValueType == ScaleValueType.Float;
    private bool ShowVector3ScaleValue() => IsScaleAnimation() && scaleValueType == ScaleValueType.Vector3;
    private bool IsRotateAnimation() => selectedAnimation == AnimationType.Rotate;
    private bool ShowFloatRotateValue() => IsRotateAnimation() && rotateValueType == RotateValueType.Float;
    private bool ShowVector3RotateValue() => IsRotateAnimation() && rotateValueType == RotateValueType.Vector3;
    private bool IsRotateLoop() => IsRotateAnimation() && IsLoopMode();
    private bool IsFadeAnimation() => selectedAnimation == AnimationType.FadeIn || selectedAnimation == AnimationType.FadeOut;
    private bool IsLoopMode() => mode == AnimationMode.Loop;
    private bool IsBounceAnimation() => selectedAnimation == AnimationType.Bounce;
    private bool IsShakeAnimation() => selectedAnimation == AnimationType.Shake;
    private bool IsVibrationAnimation() => IsPunchAnimation() || IsShakeAnimation();
    private bool SupportsToggle() => selectedAnimation == AnimationType.ScaleUp || IsRotateAnimation() || IsFadeAnimation();
    private bool IsToggleMode() => mode == AnimationMode.Toggle && SupportsToggle();

    private void OnEnable()
    {
        if (playOnEnable)
            PlayAnimation();
    }

    private void OnDisable()
    {
        // В Toggle-режиме не убиваем твин и не сбрасываем состояние — иначе при реактивации
        // анимация начинается с нуля или визуально «откатывается».
        if (!IsToggleMode())
            StopAnimation();
        else
            tween?.Pause();
    }

    private void OnDestroy() => KillTween();

    /// <summary>Запускает эффект заново или плавно меняет направление Toggle.</summary>
    [Button("Запустить / переключить")]
    [ContextMenu("Play Animation")]
    public void PlayAnimation()
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
            return;

        // В Toggle-режиме повторный PlayAnimation переключает направление,
        // только если твин уже был запущен ранее для этого же типа анимации.
        if (IsToggleMode() &&
            activeAnimation == selectedAnimation && activeMode == mode &&
            tween != null && tween.IsActive() && hasOriginalState)
        {
            SetToggle(!toggled);
            return;
        }

        StopAnimation();
        if (selectedAnimation == AnimationType.None || (IsLoopMode() && loopCount == 0))
            return;

        rectTransform = transform as RectTransform;
        canvasGroup = GetComponent<CanvasGroup>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        if (IsFadeAnimation() && canvasGroup == null && spriteRenderer == null)
        {
            if (rectTransform != null)
                canvasGroup = gameObject.AddComponent<CanvasGroup>();
            else
            {
                Debug.LogWarning("DotAnimation: для прозрачности нужен SpriteRenderer или CanvasGroup.", this);
                return;
            }
        }

        if (rectTransform != null && (IsBounceAnimation() || IsShakeAnimation()))
            Canvas.ForceUpdateCanvases();

        activeAnimation = selectedAnimation;
        activeMode = mode;
        originalScale = transform.localScale;
        originalPosition = GetPosition();
        originalRotation = transform.localRotation;
        originalAlpha = GetAlpha();
        rotationOffset = Vector3.zero;
        hasOriginalState = true;

        bool toggle = IsToggleMode();
        float seconds = float.IsNaN(duration) || float.IsInfinity(duration) ? 0.3f : Mathf.Max(0.01f, duration);
        tween = CreateAnimation(seconds, toggle);
        if (tween == null)
        {
            StopAnimation();
            return;
        }

        // Не зависим от глобальных DOTween.defaultAutoPlay/AutoKill/Recyclable.
        tween.SetAutoKill(!toggle).SetRecyclable(false).SetUpdate(ignoreTimeScale);
        if (IsLoopMode())
        {
            bool incremental = IsRotateAnimation() && rotateLoopMode == RotateLoopMode.Incremental;
            tween.SetLoops(Mathf.Max(-1, loopCount), incremental ? LoopType.Incremental : LoopType.Restart);
        }

        tween.OnComplete(() =>
        {
            // В Toggle-режиме объект должен остаться в конечном (или начальном) состоянии,
            // поэтому исходное состояние не восстанавливаем.
            if (!IsToggleMode())
                RestoreOriginalState();
            onAnimationComplete?.Invoke();
        });
        tween.OnKill(() => tween = null);
        tween.Play();

        onAnimationStart?.Invoke();
    }

    /// <summary>
    /// В режиме Toggle плавно переводит эффект к конечному (true) или начальному (false) состоянию.
    /// Повторное значение не перезапускает переход. Поддерживает ScaleUp, Rotate, FadeIn и FadeOut.
    /// </summary>
    public void SetToggle(bool value)
    {
        if (!Application.isPlaying || !isActiveAndEnabled || !IsToggleMode())
            return;

        if (activeAnimation == selectedAnimation && activeMode == AnimationMode.Toggle &&
            tween != null && tween.IsActive())
        {
            if (toggled == value)
                return;

            toggled = value;
            if (value) tween.PlayForward();
            else tween.PlayBackwards();
            return;
        }

        if (value) PlayAnimation();
        else StopAnimation();
    }

    /// <summary>Перезапускает с начала с текущими настройками, включая Loop и Toggle.</summary>
    [Button("Перезапустить")]
    public void RestartAnimation()
    {
        if (!Application.isPlaying || !isActiveAndEnabled)
            return;

        StopAnimation();
        PlayAnimation();
    }

    /// <summary>Останавливает только собственную анимацию и восстанавливает изменённое ею свойство.</summary>
    [Button("Остановить и сбросить")]
    [ContextMenu("Stop Animation")]
    public void StopAnimation()
    {
        KillTween();
        RestoreOriginalState();
        toggled = false;
    }

    public void ResetToOriginalState() => StopAnimation();

    private void KillTween()
    {
        if (tween != null)
            tween.Kill();
        tween = null;
    }

    private Tween CreateAnimation(float seconds, bool toggle)
    {
        switch (activeAnimation)
        {
            case AnimationType.ScaleUp:
                return TransitionOrCycle(GetTargetScale(), originalScale, seconds, toggle,
                    (value, time) => transform.DOScale(value, time).SetEase(easeType));
            case AnimationType.PunchScale:
                return transform.DOPunchScale(GetTargetScale() - originalScale, seconds,
                    Mathf.Max(1, vibrato), Mathf.Clamp01(punchElasticity));
            case AnimationType.FadeIn:
                SetAlpha(Mathf.Clamp01(fadeTargetValue));
                if (mode != AnimationMode.Loop)
                    return FadeTo(originalAlpha, seconds);
                return TransitionOrCycle(originalAlpha, Mathf.Clamp01(fadeTargetValue), seconds, false, FadeTo);
            case AnimationType.FadeOut:
                return TransitionOrCycle(Mathf.Clamp01(fadeTargetValue), originalAlpha, seconds, toggle, FadeTo);
            case AnimationType.Rotate:
                Vector3 angles = rotateValueType == RotateValueType.Float
                    ? new Vector3(0f, 0f, rotateAngle)
                    : rotateVector;
                if (IsLoopMode() && rotateLoopMode == RotateLoopMode.Incremental)
                    return RotateTo(angles, seconds);
                if (IsLoopMode() && rotateLoopMode == RotateLoopMode.Pendulum)
                {
                    float quarter = seconds * 0.25f;
                    return NewSequence().Append(RotateTo(angles, quarter)).Append(RotateTo(Vector3.zero, quarter))
                        .Append(RotateTo(-angles, quarter)).Append(RotateTo(Vector3.zero, quarter));
                }
                return TransitionOrCycle(angles, Vector3.zero, seconds, toggle, RotateTo);
            case AnimationType.Bounce:
                float part = seconds * 0.25f;
                Vector3 jump = Vector3.up * Mathf.Max(0f, bounceHeight);
                return NewSequence()
                    .Append(MoveTo(originalPosition + jump, part, Ease.OutQuad))
                    .Append(MoveTo(originalPosition, part, Ease.InQuad))
                    .Append(MoveTo(originalPosition + jump * 0.3f, part, Ease.OutQuad))
                    .Append(MoveTo(originalPosition, part, Ease.InQuad));
            case AnimationType.Shake:
                return DOTween.Shake(GetPosition, SetPosition, seconds,
                    new Vector3(Mathf.Abs(shakeStrength.x), Mathf.Abs(shakeStrength.y), 0f),
                    Mathf.Max(1, vibrato), 90f, true);
            default:
                return null;
        }
    }

    private static Sequence NewSequence() => DOTween.Sequence().SetEase(Ease.Linear);

    private static Tween TransitionOrCycle<T>(T target, T original, float seconds, bool toggle,
        System.Func<T, float, Tween> transition)
    {
        if (toggle)
            return transition(target, seconds);
        return NewSequence().Append(transition(target, seconds * 0.5f))
            .Append(transition(original, seconds * 0.5f));
    }

    private Vector3 GetTargetScale()
    {
        Vector3 value = scaleValueType == ScaleValueType.Float
            ? new Vector3(scaleValue, scaleValue, scaleMode == ScaleMode.Multiply ? 1f : originalScale.z)
            : scaleVector;
        return scaleMode == ScaleMode.Multiply ? Vector3.Scale(originalScale, value) : value;
    }

    private Tween RotateTo(Vector3 angles, float seconds) =>
        DOTween.To(() => rotationOffset, value =>
        {
            rotationOffset = value;
            transform.localRotation = originalRotation * Quaternion.Euler(value);
        }, angles, seconds).SetEase(easeType);

    private Tween FadeTo(float alpha, float seconds) =>
        DOTween.To(GetAlpha, SetAlpha, alpha, seconds).SetEase(easeType);

    private Tween MoveTo(Vector3 position, float seconds, Ease ease) =>
        DOTween.To(GetPosition, SetPosition, position, seconds).SetEase(ease);

    private Vector3 GetPosition() => rectTransform != null ? rectTransform.anchoredPosition3D : transform.localPosition;

    private void SetPosition(Vector3 value)
    {
        if (rectTransform != null) rectTransform.anchoredPosition3D = value;
        else transform.localPosition = value;
    }

    private float GetAlpha() => canvasGroup != null ? canvasGroup.alpha : spriteRenderer != null ? spriteRenderer.color.a : 1f;

    private void SetAlpha(float value)
    {
        if (canvasGroup != null)
            canvasGroup.alpha = value;
        else if (spriteRenderer != null)
        {
            Color color = spriteRenderer.color;
            color.a = value;
            spriteRenderer.color = color;
        }
    }

    private void RestoreOriginalState()
    {
        if (!hasOriginalState)
            return;
        switch (activeAnimation)
        {
            case AnimationType.ScaleUp:
            case AnimationType.PunchScale:
                transform.localScale = originalScale;
                break;
            case AnimationType.Rotate:
                transform.localRotation = originalRotation;
                break;
            case AnimationType.Bounce:
            case AnimationType.Shake:
                SetPosition(originalPosition);
                break;
            case AnimationType.FadeIn:
            case AnimationType.FadeOut:
                SetAlpha(originalAlpha);
                break;
        }
        hasOriginalState = false;
    }
}