using System.Collections;
using UnityEngine;
using UniVRM10;

public class VictimBottleReaction : MonoBehaviour
{
    public Vrm10Instance vrm;

    public float smileDuration = 2.5f;

    [Range(0f, 1f)]
    public float smileWeight = 0.7f;

    private bool hasReacted = false;
    private bool isSmiling = false;
    private float previousWeight;

    void Update()
    {
        if (hasReacted || vrm == null)
            return;

        if (ActionRecordManager.Instance == null)
            return;

        if (ActionRecordManager.Instance.HasDone(
            PlayerActionType.BottleGiven))
        {
            hasReacted = true;
            StartCoroutine(Smile());
        }
    }

    IEnumerator Smile()
    {
        var expression = vrm.Runtime.Expression;

        previousWeight =
            expression.GetWeight(ExpressionKey.Happy);

        isSmiling = true;

        expression.SetWeight(
            ExpressionKey.Happy, smileWeight);

        Debug.Log("[Victim] 물병 전달 미소 시작");

        yield return new WaitForSeconds(smileDuration);

        expression.SetWeight(
            ExpressionKey.Happy, previousWeight);

        isSmiling = false;

        Debug.Log("[Victim] 미소 종료");
    }

    void OnDisable()
    {
        StopAllCoroutines();

        if (isSmiling && vrm != null)
        {
            vrm.Runtime.Expression.SetWeight(
                ExpressionKey.Happy, previousWeight);
        }

        isSmiling = false;
    }
}