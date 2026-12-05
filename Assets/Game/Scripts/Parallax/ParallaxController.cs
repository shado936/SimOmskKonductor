using System.Collections.Generic;
using UnityEngine;

public class ParallaxController : MonoBehaviour
{
    [Header("Настройки")]
    [Tooltip("Ссылка на Main Camera (если не задана — берётся Camera.main)")]
    public Transform mainCamera;

    [Tooltip("Автоматически находить MainCamera, если не задана")]
    public bool autoFindCamera = true;

    [Header("Слои параллакса")]
    public List<LayerParallax> layers = new List<LayerParallax>();

    private Vector3 cameraStartPosition;
    private Vector3 lastCameraPosition;

    private void Start()
    {
        if (mainCamera == null && autoFindCamera)
            mainCamera = Camera.main != null ? Camera.main.transform : null;

        if (mainCamera == null)
        {
            Debug.LogError("[ParallaxManager] Main Camera не найдена!");
            enabled = false;
            return;
        }

        cameraStartPosition = mainCamera.position;
        lastCameraPosition = cameraStartPosition;

        // Запоминаем стартовые позиции всех слоёв
        foreach (var layer in layers)
        {
            if (layer.target != null)
                layer.startPosition = layer.target.position;
        }
    }

    private void LateUpdate()
    {
        if (mainCamera == null) return;

        // Смещение камеры относительно стартовой позиции
        Vector3 cameraDelta = mainCamera.position - cameraStartPosition;

        foreach (var layer in layers)
        {
            if (layer.target == null) continue;

            // Целевая позиция слоя: стартовая + смещение * коэффициент
            Vector3 targetPos = new Vector3(
                layer.startPosition.x + cameraDelta.x * layer.parallaxFactorX,
                layer.startPosition.y + cameraDelta.y * layer.parallaxFactorY,
                layer.startPosition.z
            );

            if (layer.smoothness > 0f)
            {
                layer.target.position = Vector3.SmoothDamp(
                    layer.target.position,
                    targetPos,
                    ref layer.currentVelocity,
                    layer.smoothness
                );
            }
            else
            {
                layer.target.position = targetPos;
            }
        }
    }

    /// <summary>
    /// Добавить слой в рантайме
    /// </summary>
    public void AddLayer(Transform target, float factorX, float factorY, float smooth = 0f)
    {
        layers.Add(new LayerParallax
        {
            target = target,
            parallaxFactorX = factorX,
            parallaxFactorY = factorY,
            smoothness = smooth,
            startPosition = target.position
        });
    }

    /// <summary>
    /// Сбросить точку отсчёта (например, после телепорта камеры)
    /// </summary>
    public void ResetOrigin()
    {
        if (mainCamera == null) return;

        cameraStartPosition = mainCamera.position;

        foreach (var layer in layers)
        {
            if (layer.target != null)
                layer.startPosition = layer.target.position;
        }
    }

    // Визуализация в редакторе
    private void OnDrawGizmosSelected()
    {
        if (mainCamera == null) return;

        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(cameraStartPosition, 0.3f);

        foreach (var layer in layers)
        {
            if (layer.target == null) continue;
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(cameraStartPosition, layer.startPosition);
        }
    }
}

[System.Serializable]
public class LayerParallax
{
    [Tooltip("Объект, который будет двигаться (Transform)")]
    public Transform target;

    [Tooltip("Сила сдвига по X (0 = не двигается, 1 = движется с камерой)")]
    public float parallaxFactorX = 0.5f;

    [Tooltip("Сила сдвига по Y (0 = не двигается, 1 = движется с камерой)")]
    public float parallaxFactorY = 0.5f;

    [Tooltip("Сглаживание движения (0 = мгновенно, чем больше — тем плавнее)")]
    public float smoothness = 0f;

    // Внутренние данные
    [HideInInspector] public Vector3 startPosition;
    [HideInInspector] public Vector3 currentVelocity;
}