using UnityEngine;

public class TopDownMovingController : MonoBehaviour
{
    public Animator Animator;
    public float MovingSpeed = 3f;

    [Header("Точки-ограничители (Transform)")]
    public Transform LeftPoint;   // левая точка
    public Transform RightPoint;  // правая точка

    private float moveInput = 0f; // -1 = влево, 0 = стоим, 1 = вправо

    private void Update()
    {
        InputHandler();
        UpdateMovement();
        UpdateAnimation();
    }

    private void OnDisable()
    {
        moveInput = 0f;
        UpdateAnimation();
    }

    private void InputHandler()
    {
        moveInput = 0f;
        if (GameController.instance.CurrentGameState != GameState.Gameplay) return;
        if (Input.GetKey(KeyCode.D)) moveInput += 1f;
        if (Input.GetKey(KeyCode.A)) moveInput -= 1f;
    }

    private void UpdateMovement()
    {
        if (LeftPoint == null || RightPoint == null)
        {
            Debug.LogWarning("TopDownMovingController: не заданы LeftPoint / RightPoint");
            return;
        }

        float leftX = LeftPoint.position.x;
        float rightX = RightPoint.position.x;
        if (leftX > rightX)
        {
            float tmp = leftX; leftX = rightX; rightX = tmp;
        }

        Vector3 pos = transform.position;
        pos.x += moveInput * MovingSpeed * Time.deltaTime;
        pos.x = Mathf.Clamp(pos.x, leftX, rightX);
        transform.position = pos;
    }

    public void UpdateAnimation()
    {
        Animator.SetBool("IsMoving", moveInput != 0f);
    }

    private void OnDrawGizmosSelected()
    {
        if (LeftPoint == null || RightPoint == null) return;
        Gizmos.color = Color.green;
        Gizmos.DrawSphere(LeftPoint.position, 0.15f);
        Gizmos.DrawSphere(RightPoint.position, 0.15f);
        Gizmos.DrawLine(LeftPoint.position, RightPoint.position);
    }
}