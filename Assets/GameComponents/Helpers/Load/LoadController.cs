using NaughtyAttributes;
using System;
using System.Linq;
using UnityEngine;

public class LoadController : MonoBehaviour
{
#if UNITY_EDITOR
    [field: SerializeField] public bool FindToStart { get; protected set; } = true;
#endif
    [SerializeField] private MonoBehaviour[] allLoadComponents;
    [SerializeField] private GameObject TargitToFind;

    private void Awake()
    {
#if UNITY_EDITOR
        if (FindToStart)
        {
            int count = allLoadComponents.Length;
            FindAllLoadedComponents();
            if (count != allLoadComponents.Length)
            {
                Debug.LogError("Загружены не все LoadComponents");
            }
        }
#endif
        LoadAllComponents();
    }

    private void Start()
    {
        LastLoadAllComponents();
    }

    private void LoadAllComponents()
    {
        if (allLoadComponents == null) return;

        var AllSaveComponents = allLoadComponents
            .OfType<ILoaded>();

        foreach (var component in AllSaveComponents)
        {
            component?.Load();
        }
    }

    private void LastLoadAllComponents()
    {
        if (allLoadComponents == null) return;

        var AllSaveComponents = allLoadComponents
            .OfType<ILoaded>();

        foreach (var component in AllSaveComponents)
        {
            component?.LastLoad();
        }
    }

    [Button]
    public void FindAllLoadedComponents()
    {
        // Находим и сортируем
        var found = TargitToFind.GetComponentsInChildren<MonoBehaviour>(true)
            .Where(component => component is ILoaded)
            .OrderBy(component => (component as ILoaded).PriorityLoad)
            .ToArray();

        // Сохраняем в сериализуемый массив
        allLoadComponents = found;

        Debug.Log($"Найдено: {allLoadComponents.Length} компонентов с ILoaded");

        // Выводим порядок загрузки
        for (int i = 0; i < allLoadComponents.Length; i++)
        {
            var loaded = allLoadComponents[i] as ILoaded;
            Debug.Log($"{i + 1}. {allLoadComponents[i].name} - Priority: {loaded?.PriorityLoad}");
        }
    }

    [Button]
    public void SortByPriority()
    {
        if (allLoadComponents == null || allLoadComponents.Length == 0)
        {
            Debug.LogWarning("Нет компонентов для сортировки");
            return;
        }

        // Сортируем существующий массив
        allLoadComponents = allLoadComponents
            .OrderBy(component => (component as ILoaded)?.PriorityLoad ?? int.MaxValue)
            .ToArray();

        Debug.Log("Массив отсортирован по приоритету");

        // Выводим новый порядок
        for (int i = 0; i < allLoadComponents.Length; i++)
        {
            var loaded = allLoadComponents[i] as ILoaded;
            Debug.Log($"{i + 1}. {allLoadComponents[i].name} - Priority: {loaded?.PriorityLoad}");
        }
    }
}