
using System.Collections;
using UnityEngine;

public class TeacherWalk : MonoBehaviour
{
    public Animator animator;
    public Transform[] route;
    public float speed = 1.2f;

    [Header("Counseling Rotation")]
    public Vector3 counselingRotation =
        new Vector3(0f, 0.766f, 0f);

    public float rotationSpeed = 360f;

    [Header("Animation Settings")]
    public float transitionTime = 0.2f;

    private bool moving = false;
    private bool arrived = false;
    void OnEnable()
{
    TeacherState.OnOfficeTalkDone += GoToCounseling;
}

void OnDisable()
{
    TeacherState.OnOfficeTalkDone -= GoToCounseling;
}


    [ContextMenu("Test Move")]
    public void GoToCounseling()
    {
        if (!Application.isPlaying || moving || arrived)
            return;

        if (animator == null ||
            route == null ||
            route.Length == 0 ||
            speed <= 0f)
        {
            Debug.LogWarning("Animator와 이동 경로를 확인하세요!");
            return;
        }

        StartCoroutine(Move());
    }

    IEnumerator Move()
{
    moving = true;
    TeacherState.Phase = TeacherPhase.Walking;
        // 1. 대화 종료
        animator.SetBool("IsTalking", false);
        animator.SetBool("IsWalking", true);

        // 2. 일어나기 생략하고 바로 걷기
        animator.CrossFadeInFixedTime(
            "Base Layer.Walking",
            transitionTime,
            0,
            0f
        );

        Debug.Log("선생님 이동 시작");

        yield return new WaitForSeconds(transitionTime);

        // 3. 상담실까지 이동
        foreach (Transform point in route)
        {
            if (point == null)
                continue;

            Vector3 target = new Vector3(
                point.position.x,
                transform.position.y,
                point.position.z
            );

            while (Vector3.Distance(
                transform.position, target) > 0.05f)
            {
                Vector3 direction =
                    target - transform.position;

                transform.rotation =
                    Quaternion.RotateTowards(
                        transform.rotation,
                        Quaternion.LookRotation(direction),
                        rotationSpeed * Time.deltaTime
                    );

                transform.position =
                    Vector3.MoveTowards(
                        transform.position,
                        target,
                        speed * Time.deltaTime
                    );

                yield return null;
            }

            transform.position = target;
        }

        // 4. 상담실 도착 후 방향 맞추기
        Quaternion targetRotation =
            Quaternion.Euler(counselingRotation);

        while (Quaternion.Angle(
            transform.localRotation,
            targetRotation) > 0.5f)
        {
            transform.localRotation =
                Quaternion.RotateTowards(
                    transform.localRotation,
                    targetRotation,
                    Mathf.Max(1f, rotationSpeed) * Time.deltaTime
                );

            yield return null;
        }

        transform.localRotation = targetRotation;

        // 5. 걷기 종료
        animator.SetBool("IsWalking", false);
        animator.SetBool("IsTalking", false);

        // 6. 의자에 앉기
        animator.CrossFadeInFixedTime(
            "Base Layer.SitDown",
            transitionTime,
            0,
            0f
        );

        // SitDown -> SitIdle 전환은 Animator가 처리
        float elapsed = 0f;

        while (!animator.GetCurrentAnimatorStateInfo(0)
                   .IsName("Base Layer.SitIdle") ||
               animator.IsInTransition(0))
        {
            elapsed += Time.deltaTime;

            if (elapsed > 10f)
            {
                animator.CrossFadeInFixedTime(
                    "Base Layer.SitIdle",
                    transitionTime
                );

                break;
            }

            yield return null;
        }

        arrived = true;
moving = false;

TeacherState.Phase = TeacherPhase.Counseling;

Debug.Log("선생님 상담실 이동 완료");

    }
}
