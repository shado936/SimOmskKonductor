using UnityEngine;
using DG.Tweening;

public class EmotesController : MonoBehaviour
{
    [Header("Sprite Renderers")]
    public SpriteRenderer Emotes_Steal;
    public SpriteRenderer Emotes_GiveMoney;
    public SpriteRenderer Emotes_Oplat;

    [Header("Settings")]
    [Tooltip("Время появления из прозрачности в полную видимость")]
    public float fadeInDuration = 0.3f;

    [Tooltip("Время, которое эмоция полностью видна")]
    public float visibleDuration = 1.5f;

    [Tooltip("Время исчезновения в прозрачность")]
    public float fadeOutDuration = 0.3f;

    private SpriteRenderer _currentEmote;
    private Tween _currentTween;

    private void Awake()
    {
        InitEmote(Emotes_Steal);
        InitEmote(Emotes_GiveMoney);
        InitEmote(Emotes_Oplat);
    }

    private void InitEmote(SpriteRenderer sr)
    {
        if (sr == null) return;
        var c = sr.color;
        c.a = 0f;
        sr.color = c;
        sr.enabled = false;
    }

    public void ShowSteal() => ShowEmote(Emotes_Steal);
    public void ShowGiveMoney() => ShowEmote(Emotes_GiveMoney);
    public void ShowOplat() => ShowEmote(Emotes_Oplat);

    private void ShowEmote(SpriteRenderer target)
    {
        if (target == null) return;

        // Если уже показывается эта же эмоция — просто перезапускаем таймер
        if (_currentEmote == target && target.enabled)
        {
            PlaySequence(target);
            return;
        }

        // Если показывается другая — быстро скрываем её
        if (_currentEmote != null && _currentEmote.enabled)
        {
            HideEmoteFast(_currentEmote);
        }

        _currentEmote = target;
        PlaySequence(target);
    }

    private void PlaySequence(SpriteRenderer target)
    {
        // Убиваем предыдущий твин
        _currentTween?.Kill();

        target.enabled = true;

        // Сброс к 0 прозрачности и плавное появление, затем задержка, затем исчезновение
        var c = target.color;
        c.a = 0f;
        target.color = c;

        _currentTween = DOTween.Sequence()
            .Append(target.DOFade(1f, fadeInDuration))
            .AppendInterval(visibleDuration)
            .Append(target.DOFade(0f, fadeOutDuration))
            .OnComplete(() =>
            {
                target.enabled = false;
                if (_currentEmote == target) _currentEmote = null;
            });
    }

    private void HideEmoteFast(SpriteRenderer sr)
    {
        // Быстро скрываем (за 0.1 секунды), не трогая _currentTween нового
        sr.DOKill();
        sr.DOFade(0f, 0.1f).OnComplete(() => sr.enabled = false);
    }
}