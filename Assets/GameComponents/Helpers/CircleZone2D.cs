using NaughtyAttributes;
using System.Linq;
using UnityEngine;

public class CircleZone2D : MonoBehaviour
{
    [field: SerializeField] public float Radius { get; private set; } = 10;
    [field: SerializeField] public Color GizmoColor { get; private set; } = Color.green;
    [field: SerializeField] public LayerMask LayerMask { get; private set; }

    [Header("Death Zone")]
    [field: SerializeField, MinValue(0)] public float DeathZoneRadius { get; private set; } = 0;
    [field: SerializeField] public Color DeathZoneGizmoColor { get; private set; } = Color.red;

    public void SetNewRadius(float newRadius)
    {
        Radius = newRadius;
    }

    public void SetNewDeathZoneRadius(float newDeathZoneRadius)
    {
        DeathZoneRadius = Mathf.Max(0, newDeathZoneRadius);
    }

    public Vector2 GetRandomPosInRadius()
    {
        if (DeathZoneRadius <= 0)
        {
            float rotate = UnityEngine.Random.Range(0f, 2f * Mathf.PI);
            return new Vector2(Radius * Mathf.Cos(rotate), Radius * Mathf.Sin(rotate));
        }
        else
        {
            // Генерируем позицию пока не найдем вне death zone
            Vector2 pos;
            int attempts = 0;
            int maxAttempts = 100;

            do
            {
                float rotate = UnityEngine.Random.Range(0f, 2f * Mathf.PI);
                pos = new Vector2(Radius * Mathf.Cos(rotate), Radius * Mathf.Sin(rotate));
                attempts++;
            }
            while (pos.magnitude <= DeathZoneRadius && attempts < maxAttempts);

            return pos;
        }
    }

    public Vector2 GetRandomPosInCircl()
    {
        if (DeathZoneRadius <= 0)
        {
            return Random.insideUnitCircle * Radius;
        }
        else
        {
            // Генерируем позицию пока не найдем вне death zone
            Vector2 pos;
            int attempts = 0;
            int maxAttempts = 100;

            do
            {
                pos = Random.insideUnitCircle * Radius;
                attempts++;
            }
            while (pos.magnitude <= DeathZoneRadius && attempts < maxAttempts);

            return pos;
        }
    }

    public T[] GetAllObjects<T>()
    {
        Collider2D[] colliders = Physics2D.OverlapCircleAll(transform.position, Radius, LayerMask);

        if (DeathZoneRadius <= 0)
        {
            return colliders
                .Select(a => a.GetComponent<T>())
                .Where(component => component != null)
                .ToArray();
        }
        else
        {
            return colliders
                .Where(a => Vector2.Distance(transform.position, a.transform.position) > DeathZoneRadius)
                .Select(a => a.GetComponent<T>())
                .Where(component => component != null)
                .ToArray();
        }
    }

    public bool IsPositionInDeathZone(Vector2 position)
    {
        if (DeathZoneRadius <= 0) return false;
        return Vector2.Distance(transform.position, position) <= DeathZoneRadius;
    }

    public bool IsPositionInCircle(Vector2 position)
    {
        return Vector2.Distance(transform.position, position) <= Radius;
    }

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        // Основной круг
        Gizmos.color = GizmoColor;
        Gizmos.DrawWireSphere(transform.position, Radius);

        // Death Zone
        if (DeathZoneRadius > 0)
        {
            Gizmos.color = DeathZoneGizmoColor;
            Gizmos.DrawWireSphere(transform.position, DeathZoneRadius);

            // Закрашиваем death zone с прозрачностью для наглядности
            Gizmos.color = new Color(DeathZoneGizmoColor.r, DeathZoneGizmoColor.g, DeathZoneGizmoColor.b, 0.2f);
            Gizmos.DrawSphere(transform.position, DeathZoneRadius);
        }
    }
#endif
}