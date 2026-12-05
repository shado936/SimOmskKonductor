using DG.Tweening;
using UnityEngine;

public class BoolViewScale : BaseBoolView
{
    [Header("True")]
    [SerializeField] float TrueTimeScale = 1f;
    [SerializeField] Vector3 TrueScale = Vector3.one;
    [SerializeField] Ease TrueEase = Ease.InOutBack;
    [Header("False")]
    [SerializeField] float FalseTimeScale = 0.3f;
    [SerializeField] Vector3 FalseScale = Vector3.zero;
    [SerializeField] Ease FalseEase = Ease.InCubic;

    protected override void FalseState()
    {
        transform.DOKill();
        transform.DOScale(FalseScale, FalseTimeScale).SetEase(FalseEase);
    }

    protected override void TrueState()
    {
        transform.DOKill();
        transform.DOScale(TrueScale, TrueTimeScale).SetEase(TrueEase);
    }
}