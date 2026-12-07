
using System;
using System.Collections.Generic;
using UnityEngine;

public class VictimTrustManager : MonoBehaviour
{
    [Header("Dialogue Connection")]
    public DialogueManager dialogueManager;

    [Header("Victim Trust")]
    [SerializeField] private int trustScore = 10;
    [SerializeField] private int currentStage = 1;

    public int TrustScore => trustScore;
    public int CurrentStage => currentStage;

    public event Action<int> OnStageChanged;

    private bool bottleApplied = false;

    private Dictionary<string, int> positiveCounts =
        new Dictionary<string, int>();

    void Awake()
    {
        trustScore = 10;
        currentStage = 1;
    }

    void OnEnable()
    {
        if (dialogueManager == null)
            dialogueManager =
                FindFirstObjectByType<DialogueManager>();

        if (dialogueManager != null)
        {
            dialogueManager.OnTurnResult += HandleTurn;
            dialogueManager.debugStage = currentStage;
        }
    }

    void OnDisable()
    {
        if (dialogueManager != null)
            dialogueManager.OnTurnResult -= HandleTurn;
    }

    void Update()
    {
        CheckBottle();
    }

    // 물병 전달 확인
    private void CheckBottle()
    {
        if (bottleApplied ||
            ActionRecordManager.Instance == null)
            return;

        if (ActionRecordManager.Instance.HasDone(
            PlayerActionType.BottleGiven))
        {
            bottleApplied = true;
            ChangeTrust(10);

            Debug.Log("[Trust] 물병 전달 +10");
        }
    }

    // Gemini 및 대체 선택지 응답 처리
    private void HandleTurn(
        NpcRole role, NpcTurnResult result)
    {
        if (role != NpcRole.Victim ||
            result == null ||
            result.labels == null)
            return;

        CheckBottle();

        int positive = 0;
        int negative = 0;

        HashSet<string> uniqueLabels =
            new HashSet<string>(result.labels);

        foreach (string label in uniqueLabels)
        {
            switch (label)
            {
                case "empathy":
                    positive += PositivePoint(label, 15);
                    break;

                case "listening":
                    positive += PositivePoint(label, 10);
                    break;

                case "accompany":
                    positive += PositivePoint(
                        label, trustScore < 40 ? 5 : 15);
                    break;

                case "pressure":
                    negative -= 10;
                    break;

                case "minimize":
                    negative -= 15;
                    break;

                case "blame":
                    negative -= 20;
                    break;

                case "unsafe":
                    negative -= 10;

                    ActionRecordManager.Instance?.RecordAction(
                        PlayerActionType.UnsafeConfront,
                        result.transcript);
                    break;
            }
        }

        // 한 발화당 최대 증가량 제한
        positive = Mathf.Min(positive, 25);

        ChangeTrust(positive + negative);
    }

    // 동일한 긍정 라벨은 최대 2회 반영
    private int PositivePoint(string label, int point)
    {
        if (!positiveCounts.ContainsKey(label))
            positiveCounts[label] = 0;

        if (positiveCounts[label] >= 2)
            return 0;

        positiveCounts[label]++;

        return point;
    }

    // 신뢰도 및 단계 갱신
    private void ChangeTrust(int amount)
    {
        trustScore = Mathf.Clamp(
            trustScore + amount, 0, 100);

        int nextStage;

        if (trustScore >= 70)
            nextStage = 3;
        else if (trustScore >= 40)
            nextStage = 2;
        else
            nextStage = 1;

        Debug.Log(
            $"[Trust] 변화: {amount}, 현재 점수: {trustScore}");

        if (nextStage != currentStage)
        {
            currentStage = nextStage;

            if (dialogueManager != null)
                dialogueManager.debugStage = currentStage;

            OnStageChanged?.Invoke(currentStage);

            Debug.Log(
                $"[Trust] 피해 학생 단계 변경: {currentStage}");
        }
    }
}
