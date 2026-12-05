using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class BaseProgresView : MonoBehaviour
{
    [SerializeField] bool ShowIfProgressIsZiro = true;
    [SerializeField] bool ShowIfProgressIsMax = true;

    public virtual void SetProgress(float progress)
    {
        if (!ShowIfProgressIsZiro)
        {
            gameObject.SetActive(progress != 0);
        }
        if (!ShowIfProgressIsMax)
        {
            gameObject.SetActive(progress != 1);
        }
    } 
}