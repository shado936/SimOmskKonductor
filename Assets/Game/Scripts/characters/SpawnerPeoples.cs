using UnityEngine;

public class SpawnerPeoples : MonoBehaviour
{
    public static SpawnerPeoples Instance;

    public Sprite[] AllSpriteVariables;

    public GameObject PreffabPeople;

    private void Awake()
    {
        Instance = this;
    }
    public void SpawnPeople(Vector3 spawnPos, Transform Parent)
    {
        SpawnPeople(spawnPos, Parent, out _);
    }

    public void SpawnPeople(Vector3 spawnPos,Transform Parent, out People spawnedPeople)
    {
        spawnedPeople = Instantiate(PreffabPeople, spawnPos,Quaternion.identity, Parent).GetComponent<People>();
        spawnedPeople.SetSprite(GetRandomSprite());
    }

    public Sprite GetRandomSprite()
    {
        return AllSpriteVariables[Random.Range(0,AllSpriteVariables.Length)];
    }
}
