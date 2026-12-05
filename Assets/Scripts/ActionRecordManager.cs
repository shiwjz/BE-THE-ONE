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
    Called117           // 5. 가상 휴대폰으로 117 상담 열기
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

    private readonly HashSet<PlayerActionType> _completedActions = new HashSet<PlayerActionType>();
    private readonly List<ActionHistoryItem> _history = new List<ActionHistoryItem>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    // NPC 대화 완료 시 또는 117 휴대폰 UI 오픈 시 호출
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

    // 기획 초안 기준 엔딩 A, B, C 판정
    public string EvaluateEndingCode()
    {
        bool toldAdult = HasDone(PlayerActionType.ReportedToTeacher) || HasDone(PlayerActionType.Called117);
        bool caredVictim = HasDone(PlayerActionType.TalkedToVictim);

        if (toldAdult && caredVictim) return "A"; // 상황 개선
        if (toldAdult && !caredVictim) return "B"; // 보호·조사 진행 중
        return "C"; // 학교폭력 지속
    }
}