using System.Collections.Generic;
using UnityEngine;

public class CharacterposingController : MonoBehaviour
{
    public static CharacterposingController instance;

    public Transform ParentPeoples;

    [Header("Sit Positions (задать Transform в инспекторе)")]
    [SerializeField] private Transform[] sitTransforms;

    [HideInInspector] public PositionSit[] AllSitPos;

    [Header("View")]
    [SerializeField] float Range;

    private void Awake()
    {
        instance = this;

        // Преобразуем Transform[] -> PositionSit[]
        if (sitTransforms != null)
        {
            AllSitPos = new PositionSit[sitTransforms.Length];
            for (int i = 0; i < sitTransforms.Length; i++)
            {
                AllSitPos[i] = new PositionSit
                {
                    pos = sitTransforms[i],
                    IsBusy = false
                };
            }
        }
        else
        {
            AllSitPos = new PositionSit[0];
        }
    }

    public PositionSit GetRandomSitPos()
    {
        if (AllSitPos != null && !CheckIsAllBusy())
        {
            List<PositionSit> AllNotBusy = new List<PositionSit>();
            foreach (PositionSit pos in AllSitPos)
            {
                if (!pos.IsBusy)
                {
                    AllNotBusy.Add(pos);
                }
            }
            return AllNotBusy.ToArray()[Random.Range(0, AllNotBusy.Count)];
        }
        return null;
    }

    public bool CheckIsAllBusy()
    {
        int countBusy = 0;

        foreach (var sit in AllSitPos)
        {
            if (sit.IsBusy == true)
            {
                countBusy++;
            }
        }

        return countBusy == AllSitPos.Length;
    }

    // >>> НОВЫЙ МЕТОД: ВЫСАДИТЬ ВСЕХ ПАССАЖИРОВ <<<
    public void AllPassengersExit()
    {
        if (AllSitPos == null) return;

        foreach (var sit in AllSitPos)
        {
            if (sit != null && sit.IsBusy)
            {
                sit.StandUp();
            }
        }

        Debug.Log("Все пассажиры вышли из транспорта.");
    }

    private void OnDrawGizmosSelected()
    {
        if (sitTransforms == null) return;

        foreach (var t in sitTransforms)
        {
            if (t != null)
                Gizmos.DrawWireSphere(t.position, Range);
        }
    }
}

[System.Serializable]
public class PositionSit
{
    public People PeopleIsSit;
    public Transform pos;
    [HideInInspector] public bool IsBusy = false;

    public void Sit(People peopleIsSit)
    {
        PeopleIsSit = peopleIsSit;
        IsBusy = true;
    }

    public void StandUp()
    {
        if (PeopleIsSit != null)
        {
            PeopleIsSit.ExitInTramv();
            PeopleIsSit = null;
        }
        IsBusy = false;
    }
}