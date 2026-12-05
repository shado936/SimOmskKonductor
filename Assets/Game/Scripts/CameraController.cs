using UnityEngine;

[RequireComponent(typeof(Camera))]
public class CameraController : MonoBehaviour
{
    [Header("Camera")]
    [Tooltip("Камера для управления. Если не задана — берётся с этого объекта.")]
    public Camera cam;

    [Header("Zoom Settings")]
    [Tooltip("Размер камеры в состоянии Gameplay (приближение).")]
    public float gameplaySize = 3f;

    [Tooltip("Размер камеры в остальных состояниях (Start, Final).")]
    public float defaultSize = 6f;

    [Tooltip("Скорость плавного изменения размера.")]
    public float zoomSpeed = 3f;

    [Tooltip("Порог, при котором считаем, что размер уже достигнут.")]
    public float sizeThreshold = 0.001f;

    private float _targetSize;

    private void Awake()
    {
        if (cam == null)
            cam = GetComponent<Camera>();

        if (cam == null)
        {
            Debug.LogError("CameraController: не найдена камера!");
            enabled = false;
            return;
        }

        cam.orthographic = true;

        // Устанавливаем стартовый размер в зависимости от текущего состояния
        _targetSize = GetTargetSizeForState(GameController.instance != null
            ? GameController.instance.CurrentGameState
            : GameState.Start);
        cam.orthographicSize = _targetSize;
    }

    private void Start()
    {
        if (GameController.instance != null)
            GameController.instance.Event_ChangeGameState.AddListener(OnGameStateChanged);
    }

    private void OnGameStateChanged()
    {
        if (GameController.instance == null) return;

        _targetSize = GetTargetSizeForState(GameController.instance.CurrentGameState);
    }

    private float GetTargetSizeForState(GameState state)
    {
        return state == GameState.Gameplay ? gameplaySize : defaultSize;
    }

    private void Update()
    {
        if (cam == null) return;

        if (Mathf.Abs(cam.orthographicSize - _targetSize) > sizeThreshold)
        {
            cam.orthographicSize = Mathf.Lerp(
                cam.orthographicSize,
                _targetSize,
                zoomSpeed * Time.deltaTime);
        }
        else
        {
            cam.orthographicSize = _targetSize;
        }
    }
}