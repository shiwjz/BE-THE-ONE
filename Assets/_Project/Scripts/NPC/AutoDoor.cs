
using UnityEngine;

public class AutoDoor : MonoBehaviour
{
    [Header("Detection Targets")]
    public Transform player;
    public Transform teacher;

    [Header("Door Settings")]
    public float openDistance = 2f;
    public float openAngle = 90f;
    public float openSpeed = 120f;
    public float closeDelay = 3f;

    private Quaternion closedRotation;
    private Quaternion openedRotation;

    private float lastDetectedTime;
    private bool isOpen = false;

    void Start()
    {
        closedRotation = transform.localRotation;

        openedRotation = closedRotation *
            Quaternion.Euler(0f, openAngle, 0f);
    }

    void Update()
    {
        bool playerNear = IsNear(player);
        bool teacherNear = IsNear(teacher);

        // 플레이어나 선생님이 가까이 오면 열기
        if (playerNear || teacherNear)
        {
            isOpen = true;
            lastDetectedTime = Time.time;
        }
        // 모두 지나간 후 일정 시간이 지나면 닫기
        else if (Time.time - lastDetectedTime >= closeDelay)
        {
            isOpen = false;
        }

        Quaternion targetRotation =
            isOpen ? openedRotation : closedRotation;

        transform.localRotation =
            Quaternion.RotateTowards(
                transform.localRotation,
                targetRotation,
                openSpeed * Time.deltaTime
            );
    }

    bool IsNear(Transform target)
    {
        if (target == null)
            return false;

        Vector3 difference =
            target.position - transform.position;

        // 높이 차이를 제외한 거리 계산
        difference.y = 0f;

        return difference.magnitude <= openDistance;
    }
}
