using UnityEngine;

public class SoundPrefabSpawner : MonoBehaviour,ILoaded
{
    public static SoundPrefabSpawner Instance { get; private set; }

    [field: SerializeField] public int PriorityLoad { get; protected set; } = 999;


    public GameObject prefab; // Префаб, который будет спавниться

    // Метод для запуска спавна префаба
    public void Play(AudioClip sound, Vector3 positionSpawn)
    {
        // Спавн префаба
        GameObject spawnedObject = Instantiate(prefab, positionSpawn, Quaternion.identity);

        // Находим компонент SoundPrefab и проигрываем звук
        SoundPrefab soundPrefab = spawnedObject.GetComponent<SoundPrefab>();
        if (soundPrefab != null)
        {
            soundPrefab.PlaySound(sound);
        }
    }

    public void Load()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    public void LastLoad()
    {
    }
}