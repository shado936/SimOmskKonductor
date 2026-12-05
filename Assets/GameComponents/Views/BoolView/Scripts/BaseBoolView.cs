using UnityEngine;

public abstract class BaseBoolView : MonoBehaviour
{

    public void ChangeState(bool newState)
    {
        if (newState)
        {
            TrueState();
        }
        else
        {
            FalseState();
        }
    }

    protected abstract void FalseState();
    protected abstract void TrueState();
}
