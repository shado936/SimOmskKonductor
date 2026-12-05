using NUnit.Framework;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

public class StopStationController : MonoBehaviour
{
    public Transform[] SpawnPeoplePos;
    public int MinSpawnCount = 1;
    public int MaxSpawnCount = 4;

    public int ChanceToMoveInTramp;

    [HideInInspector] public List<People> AllPeoplesInStation = new List<People>();

    public void Start()
    {
        SpawnPeoples();
    }

    public void SpawnPeoples()
    {
        List<Transform> AllNotBusyPos = new List<Transform>();
        AllNotBusyPos.AddRange(SpawnPeoplePos);
        for(int i = 0; i < Random.Range(MinSpawnCount,MaxSpawnCount); i++ )
        {
            Transform spawnPos = AllNotBusyPos[Random.Range(0,AllNotBusyPos.Count)];

            AllNotBusyPos.Remove(spawnPos);
            SpawnerPeoples.Instance.SpawnPeople(spawnPos.position,transform,out People spawnPeople);
            AllPeoplesInStation.Add(spawnPeople);
        }
    }

    public Transform GetRandomPos()
    {
        return SpawnPeoplePos[Random.Range(0, SpawnPeoplePos.Length)];
    }

    public void TramvaiIsPriehal()
    {
        if (!CharacterposingController.instance.CheckIsAllBusy())
        {
            foreach (var people in AllPeoplesInStation)
            {
                if (ChanceToMoveInTramp <= Random.Range(0, 100))
                {
                    people.SetSitPos(CharacterposingController.instance.GetRandomSitPos());
                }
            }
        }
    }

    public void ThisIsLastStation()
    {
        foreach(var people in AllPeoplesInStation)
        {
            Destroy(people.gameObject);
        }
        AllPeoplesInStation.Clear();
    }

    private void OnDrawGizmosSelected()
    {
        foreach (var sit in SpawnPeoplePos)
        {
            Gizmos.DrawWireSphere(sit.position, 1);
        }
    }
}