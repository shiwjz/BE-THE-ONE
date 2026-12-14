using UnityEngine;
using UniVRM10;

public class BullyEmotionReaction : MonoBehaviour
{
    public DialogueManager dialogueManager;
    public Vrm10Instance vrm;

    [Range(0f, 1f)]
    public float emotionWeight = 0.8f;

    void OnEnable()
    {
        if (dialogueManager != null)
            dialogueManager.OnTurnResult += ChangeEmotion;
    }

    void OnDisable()
    {
        if (dialogueManager != null)
            dialogueManager.OnTurnResult -= ChangeEmotion;
    }

    void ChangeEmotion(NpcRole role, NpcTurnResult result)
    {
        if (role != NpcRole.Bully)
            return;

        if (vrm == null || result == null)
            return;

        var expression = vrm.Runtime.Expression;

        string emotion =
            (result.emotion ?? "").Trim().ToLowerInvariant();

        expression.SetWeight(ExpressionKey.Happy, 0f);
        expression.SetWeight(ExpressionKey.Angry, 0f);
        expression.SetWeight(ExpressionKey.Sad, 0f);
        expression.SetWeight(ExpressionKey.Surprised, 0f);
        expression.SetWeight(ExpressionKey.Relaxed, 0f);

        switch (emotion)
        {
            case "angry":
                expression.SetWeight(
                    ExpressionKey.Angry, emotionWeight);
                break;

            case "scared":
                expression.SetWeight(
                    ExpressionKey.Surprised, emotionWeight);
                break;

            case "relieved":
                expression.SetWeight(
                    ExpressionKey.Relaxed, emotionWeight);
                break;

            case "calm":
                break;
        }

        Debug.Log("[Bully] 감정 변화: " + emotion);
    }
}