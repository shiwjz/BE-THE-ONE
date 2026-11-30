
using System.Collections;
using UnityEngine;

public class TeacherWalk : MonoBehaviour
{
    public Animator animator;
    public Transform[] route;
    public float speed = 1.2f;

    private bool moving = false;

    [ContextMenu("Test Move")]
    public void GoToCounseling()
    {
        if (moving || route.Length == 0) return;
        StartCoroutine(Move());
    }

    IEnumerator Move()
    {
        moving = true;
        animator.SetBool("IsTalking", false);
        animator.SetBool("IsWalking", true);

        foreach (Transform point in route)
        {
            if (point == null) continue;

            Vector3 target = new Vector3(
                point.position.x,
                transform.position.y,
                point.position.z
            );

            while (Vector3.Distance(transform.position, target) > 0.05f)
            {
                Vector3 direction = target - transform.position;

                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(direction),
                    360f * Time.deltaTime
                );

                transform.position = Vector3.MoveTowards(
                    transform.position,
                    target,
                    speed * Time.deltaTime
                );

                yield return null;
            }
        }

        animator.SetBool("IsWalking", false);
        moving = false;
    }
}
