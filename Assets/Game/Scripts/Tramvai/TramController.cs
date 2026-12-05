using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class TramController : MonoBehaviour
{
    public static TramController instance;

    [Header("Targets")]
    [Tooltip("Список точек, которые нужно посетить")]
    public StopStationController[] Targets;

    [Header("Final Target")]
    [Tooltip("Конечная точка (просто Transform, без остановки). Трамвай доедет сюда и завершит маршрут (или зациклится)")]
    public Transform FinalTarget;

    [Header("Movement")]
    public float maxSpeed = 5f;
    public float acceleration = 10f;
    public float deceleration = 15f;
    public float slowDownDistance = 2f;

    [Header("Waiting")]
    public float waitTimeAtTarget = 1f;

    [Header("Behavior")]
    public bool loop = false;
    public bool rotateToDirection = false;

    [Header("Events — Movement")]
    public UnityEvent Event_OnPathStart;
    public UnityEvent Event_StartMovingToFinal;
    public UnityEvent Event_OnPathEnd;
    public UnityEvent Event_OnTargetChanged;
    public UnityEvent Event_OnTargetReached;
    public UnityEvent Event_OnFinalTargetReached;

    [Header("Events — Speed")]
    public UnityEvent Event_OnAccelerationStart;
    public UnityEvent Event_OnBrakingStart;
    public UnityEvent Event_OnStopped;
    public UnityEvent Event_OnSpeedChanged;

    [Header("Events — Waiting")]
    public UnityEvent Event_OnWaitStart;
    public UnityEvent Event_OnWaitEnd;

    [Header("Events — Progress")]
    public UnityEvent Event_OnProgressChanged;
    public float progressEventThreshold = 0.001f;

    [HideInInspector] public int CurrentTargetIndex = 0;
    [HideInInspector] public bool IsWaiting = false;
    [HideInInspector] public bool IsFinished = false;
    [HideInInspector] public float WaitTimer = 0f;
    [HideInInspector] public float Progress = 0f;

    [HideInInspector] public bool IsMovingToFinalTarget = false;

    public Rigidbody2D rb;

    private bool _pathStarted = false;
    private bool _isAccelerating = false;
    private bool _isBraking = false;
    private float _lastProgress = -1f;
    private float _lastSpeed = 0f;
    private Vector3 _initialPosition;
    private float _minX, _maxX;

    private void Awake()
    {
        instance = this;
        rb = GetComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        _initialPosition = transform.position;
    }

    private void Start()
    {
        _minX = transform.position.x;
        _maxX = _minX;

        if (Targets != null)
        {
            foreach (var t in Targets)
            {
                if (t == null) continue;
                if (t.transform.position.x < _minX) _minX = t.transform.position.x;
                if (t.transform.position.x > _maxX) _maxX = t.transform.position.x;
            }

            // >>> ВЫЗОВ МЕТОДА У ПОСЛЕДНЕЙ ОСТАНОВКИ <<<
            if (Targets.Length > 0)
            {
                StopStationController lastStation = Targets[Targets.Length - 1];
                if (lastStation != null)
                    lastStation.ThisIsLastStation();
            }
        }

        if (FinalTarget != null)
        {
            if (FinalTarget.position.x < _minX) _minX = FinalTarget.position.x;
            if (FinalTarget.position.x > _maxX) _maxX = FinalTarget.position.x;
        }
    }

    private void FixedUpdate()
    {
        if(GameController.instance.CurrentGameState == GameState.Start)
        {
            rb.linearVelocity = Vector3.zero;
            return;
        }


        if (IsFinished || (Targets == null || Targets.Length == 0) && FinalTarget == null) return;

        // ===== ОЖИДАНИЕ =====
        if (IsWaiting)
        {
            rb.linearVelocity = Vector2.zero;

            if (_isBraking || _isAccelerating)
            {
                _isBraking = false;
                _isAccelerating = false;
            }
            if (_lastSpeed != 0f)
            {
                _lastSpeed = 0f;
                Event_OnSpeedChanged?.Invoke();
            }

            WaitTimer += Time.fixedDeltaTime;
            if (WaitTimer >= waitTimeAtTarget)
            {
                IsWaiting = false;
                WaitTimer = 0f;
                Event_OnWaitEnd?.Invoke();
                GoToNextTarget();
            }
            return;
        }

        // ===== ОПРЕДЕЛЯЕМ ТЕКУЩУЮ ЦЕЛЬ =====
        Transform currentTarget = null;

        if (IsMovingToFinalTarget)
        {
            currentTarget = FinalTarget;
            Event_StartMovingToFinal?.Invoke();
        }
        else
        {
            if (Targets != null && CurrentTargetIndex < Targets.Length && Targets[CurrentTargetIndex] != null)
                currentTarget = Targets[CurrentTargetIndex].transform;
        }

        if (currentTarget == null) return;

        // ===== ПЕРВЫЙ КАДР ДВИЖЕНИЯ =====
        if (!_pathStarted)
        {
            _pathStarted = true;
            Event_OnPathStart?.Invoke();
        }

        Vector2 position = rb.position;
        Vector2 targetPos = currentTarget.position;
        Vector2 toTarget = targetPos - position;
        float distance = toTarget.magnitude;

        // ===== ПРИБЫТИЕ =====
        if (distance <= 0.05f)
        {
            rb.linearVelocity = Vector2.zero;
            rb.position = targetPos;

            _lastSpeed = 0f;
            Event_OnSpeedChanged?.Invoke();
            Event_OnStopped?.Invoke();

            // Если это финальная точка
            if (IsMovingToFinalTarget)
            {
                IsMovingToFinalTarget = false;
                Event_OnFinalTargetReached?.Invoke();

                if (loop)
                {
                    CurrentTargetIndex = 0;
                    IsFinished = false;
                    _pathStarted = false;
                    if (Targets != null && Targets.Length > 0 && Targets[0] != null)
                        Event_OnTargetChanged?.Invoke();
                }
                else
                {
                    IsFinished = true;
                    Event_OnPathEnd?.Invoke();
                    Debug.Log("Конечная точка достигнута, маршрут завершён.");
                }
                return;
            }

            // Обычная остановка
            IsWaiting = true;
            WaitTimer = 0f;
            Event_OnTargetReached?.Invoke();

            StopStationController station = Targets[CurrentTargetIndex];
            if (station != null)
                station.TramvaiIsPriehal();

            // >>> ВЫСАДКА ПАССАЖИРОВ НА ПОСЛЕДНЕЙ ОСТАНОВКЕ <<<
            if (CurrentTargetIndex == Targets.Length - 1)
            {
                if (CharacterposingController.instance != null)
                    CharacterposingController.instance.AllPassengersExit();
            }

            Event_OnWaitStart?.Invoke();
            return;
        }

        Vector2 direction = toTarget.normalized;
        float currentSpeed = rb.linearVelocity.magnitude;

        // Расчёт целевой скорости (торможение по расстоянию + сглаживание)
        float stoppingDistanceSpeed = Mathf.Sqrt(2f * deceleration * distance);
        float targetSpeed = Mathf.Min(maxSpeed, stoppingDistanceSpeed);

        if (distance < slowDownDistance)
        {
            float t = distance / slowDownDistance;
            targetSpeed = Mathf.Min(targetSpeed, maxSpeed * t);
        }

        float rate = targetSpeed > currentSpeed ? acceleration : deceleration;
        float newSpeed = Mathf.MoveTowards(currentSpeed, targetSpeed, rate * Time.fixedDeltaTime);

        // ===== СОБЫТИЯ РАЗГОНА/ТОРМОЖЕНИЯ =====
        bool acceleratingNow = newSpeed > currentSpeed + 0.0001f;
        bool brakingNow = newSpeed < currentSpeed - 0.0001f;

        if (acceleratingNow && !_isAccelerating)
        {
            _isAccelerating = true;
            _isBraking = false;
            Event_OnAccelerationStart?.Invoke();
        }
        else if (brakingNow && !_isBraking)
        {
            _isBraking = true;
            _isAccelerating = false;
            Event_OnBrakingStart?.Invoke();
        }

        // ===== СОБЫТИЕ СКОРОСТИ =====
        if (Mathf.Abs(newSpeed - _lastSpeed) > 0.001f)
        {
            _lastSpeed = newSpeed;
            Event_OnSpeedChanged?.Invoke();
        }

        rb.linearVelocity = direction * newSpeed;

        // Поворот
        if (rotateToDirection && newSpeed > 0.01f)
        {
            float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
            rb.rotation = angle;
        }

        // ===== ПРОГРЕСС =====
        UpdateProgress();
    }

    private void UpdateProgress()
    {
        float range = _maxX - _minX;
        if (range <= 0.0001f) return;

        float p = Mathf.Clamp01((transform.position.x - _minX) / range);
        if (Mathf.Abs(p - _lastProgress) >= progressEventThreshold)
        {
            _lastProgress = p;
            Progress = p;
            Event_OnProgressChanged?.Invoke();
        }
    }

    private void GoToNextTarget()
    {
        CurrentTargetIndex++;

        if (CurrentTargetIndex >= Targets.Length)
        {
            // Все остановки посещены — едем к финальной точке, если она есть
            if (FinalTarget != null)
            {
                IsMovingToFinalTarget = true;
                Event_OnTargetChanged?.Invoke();
                Debug.Log("Все остановки посещены, едем к конечной точке.");
            }
            else if (loop)
            {
                CurrentTargetIndex = 0;
                if (Targets[0] != null)
                    Event_OnTargetChanged?.Invoke();
            }
            else
            {
                IsFinished = true;
                rb.linearVelocity = Vector2.zero;
                _lastSpeed = 0f;
                Event_OnSpeedChanged?.Invoke();
                Event_OnStopped?.Invoke();
                Event_OnPathEnd?.Invoke();
                Debug.Log("Все цели посещены!");
            }
        }
        else
        {
            if (Targets[CurrentTargetIndex] != null)
                Event_OnTargetChanged?.Invoke();
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (Targets != null)
        {
            Gizmos.color = Color.green;
            for (int i = 0; i < Targets.Length; i++)
            {
                if (Targets[i] == null) continue;
                Gizmos.DrawWireSphere(Targets[i].transform.position, 0.2f);

                if (i < Targets.Length - 1 && Targets[i + 1] != null)
                {
                    Gizmos.color = Color.yellow;
                    Gizmos.DrawLine(Targets[i].transform.position, Targets[i + 1].transform.position);
                }
                Gizmos.color = Color.green;
            }
        }

        // Рисуем финальную точку
        if (FinalTarget != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(FinalTarget.position, 0.25f);

            if (Targets != null && Targets.Length > 0 && Targets[Targets.Length - 1] != null)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(Targets[Targets.Length - 1].transform.position, FinalTarget.position);
            }
        }

        if (Application.isPlaying && !IsFinished && Targets != null && Targets.Length > 0
            && CurrentTargetIndex < Targets.Length && Targets[CurrentTargetIndex] != null)
        {
            Gizmos.color = Color.red;
            Gizmos.DrawLine(transform.position, Targets[CurrentTargetIndex].transform.position);
        }

        if (Application.isPlaying && IsMovingToFinalTarget && FinalTarget != null)
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, FinalTarget.position);
        }
    }
}