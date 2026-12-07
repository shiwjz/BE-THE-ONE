using UnityEngine;

public class VictimTrustAnimation : MonoBehaviour
{
    public VictimTrustManager trustManager;
    public Animator animator;

    void OnEnable()
    {
        if (trustManager != null)
            trustManager.OnStageChanged += ChangeAnimation;
    }

    void OnDisable()
    {
        if (trustManager != null)
            trustManager.OnStageChanged -= ChangeAnimation;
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

        Debug.Log("피해 학생 신뢰도 단계: " + stage);
    }
}