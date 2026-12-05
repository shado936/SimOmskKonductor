using System;
using UnityEngine;

public class InvokeFuncInDelayController : MonoBehaviour, ILoaded
{
    [field: SerializeField] public int PriorityLoad { get; protected set; } = 999;
    public static InvokeFuncInDelayController Instance { get; private set; }
    public GameObject InvokeFuncInDelayPreffab;

    public void Load()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void LastLoad()
    {

    }

    public void InvokeFuncDelay(float delay, Action funcInvoke)
    {
        GameObject newInvokeFuncInDelay =  Instantiate(InvokeFuncInDelayPreffab);
        newInvokeFuncInDelay.GetComponent<InvokeFuncInDelay>().SetValues(delay, funcInvoke);
    }
}
