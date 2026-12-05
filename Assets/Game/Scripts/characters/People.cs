using System.Collections;
using UnityEngine;
using UnityEngine.Events;

public class People : MonoBehaviour
{
    public int ChansToLiv = 50;

    public int OrderInBase = -8;
    public int OrderInTramv = -1;
    public SpriteRenderer sr;

    public Animator Animator;

    public PositionSit MyPosSit;

    [Header("Movement")]
    public float moveSpeed = 2f;

    private Coroutine moveRoutine;

    public UnityEvent Event_StartMovingInTramv;
    public UnityEvent Event_EndMovingInTramv;

    public UnityEvent Event_StartMovingInStation;
    public UnityEvent Event_EndMovingInStatio;

    public void SetSprite(Sprite sprite)
    {
        sr.sprite = sprite;
    }

    public void SetSitPos(PositionSit sitPos)
    {
        MyPosSit = sitPos;
        if (MyPosSit != null)
        {
            MyPosSit.Sit(this);
            MovToDoor();
        }
    }

    public void MovToDoor()
    {

        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        moveRoutine = StartCoroutine(MoveRoutineInTramp());
    }

    private IEnumerator MoveRoutineInTramp()
    {
        Event_StartMovingInTramv?.Invoke();
        // 1. Идём к двери
        Transform targetDoor = DoorController.Instance.GetRandomDoor();
        yield return MoveTo(targetDoor.transform);
        sr.sortingOrder = OrderInTramv;
        transform.parent = CharacterposingController.instance.ParentPeoples;
        // 2. Идём к месту, где должен сидеть
        if (MyPosSit != null)
        {
            yield return MoveToitTank(MyPosSit.pos);
        }
        TramController.instance.Event_OnWaitStart.AddListener(TryToExit);
        moveRoutine = null;
        Event_EndMovingInTramv?.Invoke();
    }

    private IEnumerator MoveRoutineExitTrapm()
    {
        Event_StartMovingInStation?.Invoke();
        // 1. Идём к двери
        Transform targetDoor = DoorController.Instance.GetRandomDoor();
        yield return MoveTo(targetDoor.transform);
        sr.sortingOrder = OrderInBase;
        transform.parent = null;
        // 2. Идём к месту, где должны стоять на остановке

        yield return MoveToitTank(TramController.instance.Targets[TramController.instance.CurrentTargetIndex].GetRandomPos());
        
        moveRoutine = null;
        Event_EndMovingInStatio?.Invoke();
    }

    public void TryToExit()
    {
        if(ChansToLiv <= Random.Range(0, 100))
        {
            TramController.instance.Event_OnWaitStart.RemoveListener(TryToExit);
            MyPosSit.StandUp();
        }
    }

    public void ExitInTramv()
    {
        if (moveRoutine != null)
            StopCoroutine(moveRoutine);

        moveRoutine = StartCoroutine(MoveRoutineExitTrapm());
    }

    private IEnumerator MoveTo(Transform target)
    {
        Animator.SetBool("IsMoving", true);
        while (Vector3.Distance(transform.position, target.position) > 0.01f)
        {
            transform.position = Vector3.MoveTowards(
                transform.position,
                target.position,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }
        Animator.SetBool("IsMoving", false);
        transform.position = target.position;
    }
    private IEnumerator MoveToitTank(Transform target)
    {
        Animator.SetBool("IsMoving", true);

        // Этап 1: выравнивание по Y
        while (Mathf.Abs(transform.position.y - target.position.y) > 0.01f)
        {
            Vector3 newPos = transform.position;
            newPos.y = Mathf.MoveTowards(
                transform.position.y,
                target.position.y,
                moveSpeed * Time.deltaTime
            );
            transform.position = newPos;
            yield return null;
        }

        // Фиксируем точное значение по Y
        Vector3 snapped = transform.position;
        snapped.y = target.position.y;
        transform.position = snapped;

        // Этап 2: движение по X и Z
        while (Vector3.Distance(
            new Vector3(transform.position.x, 0f, transform.position.z),
            new Vector3(target.position.x, 0f, target.position.z)) > 0.01f)
        {
            Vector3 current = transform.position;
            Vector3 targetXZ = new Vector3(target.position.x, current.y, target.position.z);

            transform.position = Vector3.MoveTowards(
                current,
                targetXZ,
                moveSpeed * Time.deltaTime
            );
            yield return null;
        }

        Animator.SetBool("IsMoving", false);
        transform.position = target.position;
    }
}