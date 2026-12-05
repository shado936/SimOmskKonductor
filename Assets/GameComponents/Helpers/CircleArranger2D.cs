using UnityEngine;
using UnityEditor;

public class CircleArranger2D : MonoBehaviour
{
#if UNITY_EDITOR

    [Header("Настройки окружности")]
    [SerializeField] private bool AutoReset = false;
    [SerializeField] private GameObject prefab;
    [SerializeField] private int count = 8;
    [SerializeField] private float radius = 5f;
    [SerializeField] private float zOffset = 0f;

    [Header("Настройки префабов")]
    [SerializeField] private bool rotateToCenter = false;
    [SerializeField] private float scaleMultiplier = 1f;

    [Header("Сортировка по Y")]
    [SerializeField] private bool sortByY = true;
    [SerializeField] private int sortingOrderBase = 0;
    [SerializeField] private int sortingOrderStep = 1;

    [Header("Визуализация")]
    [SerializeField] private Color gizmoColor = Color.green;

    private Transform[] spawnedObjects;

    private void Start()
    {
        ArrangeObjects();
    }

    [ContextMenu("Arrange Objects")]
    public void ArrangeObjects()
    {
        if (prefab == null)
        {
            Debug.LogWarning("Префаб не назначен!");
            return;
        }

        if (count <= 0)
        {
            Debug.LogWarning("Количество должно быть больше 0!");
            return;
        }

        // Удаляем старые объекты
        ClearObjects();

        spawnedObjects = new Transform[count];
        GameObject[] createdObjects = new GameObject[count];

        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * 360f;
            Vector3 position = GetPositionOnCircle(angle);

            // Создаем экземпляр ПРЕФАБА с сохранением связи
            GameObject obj = PrefabUtility.InstantiatePrefab(prefab) as GameObject;

            if (obj == null)
            {
                // Если не удалось создать как префаб, создаем обычный экземпляр
                obj = Instantiate(prefab);
            }

            // Устанавливаем родителя и позицию
            obj.transform.SetParent(transform);
            obj.transform.position = position;
            obj.transform.localRotation = Quaternion.identity;
            obj.name = $"{prefab.name}_{i + 1}";

            // Масштабируем если нужно
            if (scaleMultiplier != 1f)
            {
                obj.transform.localScale = Vector3.one * scaleMultiplier;
            }

            // Поворачиваем к центру если нужно (для 2D)
            if (rotateToCenter)
            {
                Vector3 directionToCenter = (transform.position - position).normalized;
                float angleToCenter = Mathf.Atan2(directionToCenter.y, directionToCenter.x) * Mathf.Rad2Deg;
                obj.transform.rotation = Quaternion.Euler(0, 0, angleToCenter - 90f);
            }

            createdObjects[i] = obj;
            spawnedObjects[i] = obj.transform;
        }

        // Сортируем по Y
        if (sortByY)
        {
            SortObjectsByY(createdObjects);
        }

        Debug.Log($"Расставлено {count} объектов-префабов на окружности радиусом {radius}");
    }

    private void SortObjectsByY(GameObject[] objects)
    {
        // Сортируем массив по Y (от большего к меньшему)
        System.Array.Sort(objects, (a, b) =>
        {
            if (a == null || b == null) return 0;
            return b.transform.position.y.CompareTo(a.transform.position.y);
        });

        // Применяем sortingOrder
        for (int i = 0; i < objects.Length; i++)
        {
            if (objects[i] == null) continue;

            // Для SpriteRenderer
            SpriteRenderer spriteRenderer = objects[i].GetComponent<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = sortingOrderBase + (i * sortingOrderStep);
            }

            // Для Canvas (UI элементы)
            Canvas canvas = objects[i].GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.sortingOrder = sortingOrderBase + (i * sortingOrderStep);
            }

            // Для всех дочерних SpriteRenderer
            SpriteRenderer[] childRenderers = objects[i].GetComponentsInChildren<SpriteRenderer>();
            foreach (var child in childRenderers)
            {
                child.sortingOrder = sortingOrderBase + (i * sortingOrderStep);
            }
        }
    }

    [ContextMenu("Clear Objects")]
    public void ClearObjects()
    {
        // Удаляем все дочерние объекты
        for (int i = transform.childCount - 1; i >= 0; i--)
        {
            Transform child = transform.GetChild(i);

            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }

        // Очищаем массив
        if (spawnedObjects != null)
        {
            System.Array.Clear(spawnedObjects, 0, spawnedObjects.Length);
            spawnedObjects = null;
        }
    }

    private Vector3 GetPositionOnCircle(float angleDegrees)
    {
        float angleRad = angleDegrees * Mathf.Deg2Rad;
        float x = Mathf.Cos(angleRad) * radius;
        float y = Mathf.Sin(angleRad) * radius;
        return new Vector3(x, y, zOffset);
    }

    // Визуализация в редакторе
    private void OnDrawGizmos()
    {
        if (!enabled) return;

        Gizmos.color = gizmoColor;

        // Рисуем окружность в 2D плоскости
        int segments = 64;
        Vector3 prevPoint = transform.position + GetPositionOnCircle(0);

        for (int i = 1; i <= segments; i++)
        {
            float angle = (i / (float)segments) * 360f;
            Vector3 currentPoint = transform.position + GetPositionOnCircle(angle);
            Gizmos.DrawLine(prevPoint, currentPoint);
            prevPoint = currentPoint;
        }

        // Рисуем линии к центру
        Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.2f);
        for (int i = 0; i < count; i++)
        {
            float angle = (i / (float)count) * 360f;
            Vector3 point = transform.position + GetPositionOnCircle(angle);
            Gizmos.DrawLine(transform.position, point);
        }

        // Центр
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(transform.position, 0.2f);

        // Отображаем информацию
        Handles.Label(transform.position + Vector3.up * 2, $"Радиус: {radius:F2}");
        Handles.Label(transform.position + Vector3.up * 1.5f, $"Кол-во: {count}");
    }

    // Обновление при изменении параметров в редакторе
    private void OnValidate()
    {
        if (!AutoReset)
        {
            return;
        }
        if (radius < 0) radius = 0;
        if (count < 1) count = 1;
        if (sortingOrderStep < 1) sortingOrderStep = 1;

        if (!Application.isPlaying && prefab != null)
        {
            ArrangeObjects();
        }
    }

    // Кастомный редактор с кнопками
    [CustomEditor(typeof(CircleArranger2D))]
    public class CircleArranger2DEditor : Editor
    {
        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            CircleArranger2D arranger = (CircleArranger2D)target;

            EditorGUILayout.Space();
            EditorGUILayout.HelpBox("2D расстановка объектов по кругу с сортировкой по Y", MessageType.Info);

            EditorGUILayout.BeginHorizontal();

            if (GUILayout.Button("Расставить", GUILayout.Height(30)))
            {
                arranger.ArrangeObjects();
            }

            if (GUILayout.Button("Очистить", GUILayout.Height(30)))
            {
                arranger.ClearObjects();
            }

            EditorGUILayout.EndHorizontal();

            // Дополнительная информация
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Информация:", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"Дочерних объектов: {arranger.transform.childCount}");
        }
    }
#endif
}
