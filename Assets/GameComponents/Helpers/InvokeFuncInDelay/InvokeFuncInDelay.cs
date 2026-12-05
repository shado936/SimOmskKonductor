using System;
using UnityEngine;

public class InvokeFuncInDelay : MonoBehaviour
{
    private float Delay;
    private event Action FuncInvoke;

    private float currentTime;
    private bool IsStarted = false;

    public void SetValues(float delay, Action funcInvoke)
    {
        Delay = delay;
        FuncInvoke = funcInvoke;
        IsStarted = true;
    }

    private void Update()
    {
        if (!IsStarted)
        {
            return;
        }
        currentTime += Time.deltaTime;
        if (currentTime > Delay)
        {
            FuncInvoke?.Invoke();
            Destroy(gameObject);
        }
    }
}
