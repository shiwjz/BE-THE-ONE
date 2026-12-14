using UnityEngine;
using UniVRM10;

public class VictimTrustAnimation : MonoBehaviour
{
    public VictimTrustManager trustManager;
    public Animator animator;

    public Vrm10Instance vrm;
    public Transform playerTarget;

    void OnEnable()
    {
        if (trustManager != null)
            trustManager.OnStageChanged += ChangeAnimation;
    }

    void OnDisable()
    {
        if (trustManager != null)
            trustManager.OnStageChanged -= ChangeAnimation;

        if (vrm != null)
            vrm.LookAtTarget = null;
    }

    void ChangeAnimation(int stage)
    {
        if (animator == null)
            return;

        if (stage == 1)
        {
            animator.CrossFadeInFixedTime(
                "Base Layer.SitSad", 0.2f);
        }
        else
        {
            animator.CrossFadeInFixedTime(
                "Base Layer.SitIdle", 0.2f);
        }

        if (vrm != null)
        {
            if (stage >= 3)
            {
                vrm.LookAtTarget = playerTarget;
            }
            else
            {
                vrm.LookAtTarget = null;
            }
        }

        Debug.Log("피해 학생 신뢰도 단계: " + stage);
    }
}