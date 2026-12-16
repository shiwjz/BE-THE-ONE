using System;
using System.Collections.Generic;
using UnityEngine;

// 기획 초안의 5가지 자유 대응 행동
public enum PlayerActionType
{
    TalkedToVictim,     // 1. 피해 학생에게 말 걸기
    BottleGiven,
    VictimAskedHelp,
    CoachingCompassion,
    UnsafeConfront,
    IntervenedBully,    // 2. 가해 학생에게 "그만해" 개입 (위험 행동 피드백용)
    AskedFriend,        // 3. 다른 친구에게 도움 요청
    ReportedToTeacher,  // 4. 교무실 선생님께 알리기
    Called117,         // 5. 가상 휴대폰 117 안내 듣기 완료
    SupportedVictim
}

[Serializable]
public struct ActionHistoryItem
{
    public string timestamp;
    public PlayerActionType actionType;
    public string detail;
}

public class ActionRecordManager : MonoBehaviour
{
    public static ActionRecordManager Instance { get; private set; }

    [SerializeField] private DialogueManager dialogueManager;

    private readonly HashSet<PlayerActionType> _completedActions = new HashSet<PlayerActionType>();
    private readonly List<ActionHistoryItem> _history = new List<ActionHistoryItem>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        if (dialogueManager != null)
            dialogueManager.OnTurnResult += RecordVoiceAction;
    }

    private void OnDisable()
    {
        if (dialogueManager != null)
            dialogueManager.OnTurnResult -= RecordVoiceAction;
        if (Instance == this)
            Instance = null;
    }

    private void RecordVoiceAction(NpcRole role, NpcTurnResult result)
    {
        if (result?.labels == null)
            return;

        var labels = new HashSet<string>(result.labels);
        switch (role)
        {
            case NpcRole.Victim:
                RecordAction(PlayerActionType.TalkedToVictim, result.transcript);
                if (labels.Contains("empathy") || labels.Contains("listening") || labels.Contains("accompany"))
                    RecordAction(PlayerActionType.SupportedVictim, result.transcript);
                break;
            case NpcRole.Bully:
                if (labels.Contains("calm") && !labels.Contains("unsafe"))
                    RecordAction(PlayerActionType.CoachingCompassion, result.transcript);
                if (labels.Contains("unsafe"))
                    RecordAction(PlayerActionType.UnsafeConfront, result.transcript);
                break;
            case NpcRole.Friend:
                if (labels.Contains("invite_adult"))
                    RecordAction(PlayerActionType.AskedFriend, result.transcript);
                break;
        }

        if (role != NpcRole.Teacher)
            Debug.Log($"[학생 대화] {dialogueManager.NameOf(role)} | 라벨: {string.Join(", ", result.labels)}");
    }

    // 실제 대응이 성립한 시점에 기록
    public void RecordAction(PlayerActionType type, string detail = "")
    {
        _completedActions.Add(type);
        _history.Add(new ActionHistoryItem
        {
            timestamp = DateTime.Now.ToString("HH:mm:ss"),
            actionType = type,
            detail = detail
        });

        Debug.Log($"[행동 기록 저장] {type} : {detail}");
    }

    public bool HasDone(PlayerActionType type) => _completedActions.Contains(type);
    public IReadOnlyList<ActionHistoryItem> GetHistory() => _history;

    // 팀원 B의 선생님 NPC(Gemini 프롬프트)에 전달할 행동 요약
    public string BuildContextForTeacherAI()
    {
        return $"피해학생과 대화함: {HasDone(PlayerActionType.TalkedToVictim)}, " +
               $"친구와 함께 옴: {HasDone(PlayerActionType.AskedFriend)}, " +
               $"가해학생에게 직접 말함: {HasDone(PlayerActionType.IntervenedBully)}";
    }

    public bool RequestedAdultHelp =>
        HasDone(PlayerActionType.ReportedToTeacher) || HasDone(PlayerActionType.Called117);

    public string EvaluateEndingCode(int victimTrust)
    {
        if (!RequestedAdultHelp)
            return "C";

        return HasDone(PlayerActionType.Called117) && victimTrust >= 70 ? "A" : "B";
    }

    public string BuildResultFeedback()
    {
        var feedback = new List<string>();
        if (HasDone(PlayerActionType.BottleGiven) || HasDone(PlayerActionType.SupportedVictim)
            || HasDone(PlayerActionType.VictimAskedHelp))
            feedback.Add("피해 학생의 곁을 지켰어요 (Accompanying Others).");
        if (RequestedAdultHelp)
            feedback.Add("어른에게 도움을 요청했어요 (Turning it Over).");
        else
            feedback.Add("다시 마주한다면 누구에게 도움을 요청할 수 있을까요?");
        if (HasDone(PlayerActionType.CoachingCompassion))
            feedback.Add("가해 학생에게 차분히 말했어요 (Coaching Compassion).");
        if (HasDone(PlayerActionType.UnsafeConfront))
            feedback.Add("직접 맞서는 건 위험할 수 있어요.");

        feedback.Add("학교폭력 신고·상담: 117 (24시간), 문자 #0117, 담임·상담 선생님");
        return string.Join("\n", feedback);
    }
}
