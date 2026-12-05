using UnityEngine;

public class ScaleProgressView : BaseProgresView
{
    [SerializeField] Transform TargetScale;
    [SerializeField] Vector3 MaxScale = Vector3.one;
    [SerializeField] Vector3 MinScale = Vector3.zero;

    public override void SetProgress(float progress)
    {
        TargetScale.transform.localScale = Vector3.Lerp(MinScale,MaxScale,progress);
        base.SetProgress(progress);
    }
}