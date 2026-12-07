using UnityEngine;

public enum NpcRole
{
    Victim,   // 피해 학생
    Bully,    // 가해 학생
    Friend,   // 친구 NPC
    Teacher   // 선생님 NPC (Gemini AI)
}

[System.Serializable]
public class DialogueLineData
{
    public string speakerName;
    [TextArea] public string text;
    public string[] choiceLabels;
    public string[] choices; // 선택지가 필요한 경우 사용
}

// 팀원 B가 구현할 대사 시스템 규약
public interface IDialogueService
{
    bool IsDialogueActive { get; }

    // 일반 NPC(피해·가해·친구) 대화 호출
    void StartNpcDialogue(
        NpcRole role,
        DialogueLineData[] lines,
        System.Action<int> onChoiceSelected = null,
        System.Action onDialogueFinished = null
    );

    // 선생님 NPC 전용: 행동 기록 요약을 넘겨 Gemini 대화 시작
    void StartTeacherAIDialogue(
        string actionContextSummary,
        System.Action onDialogueFinished = null
    );

    // 대화 중 버튼 재입력 시 다음 대사로 넘기기
    void NextLine();
}
[System.Serializable]
public class NpcTurnResult
{
    public string transcript;
    public string reply;
    public string emotion;
    public string[] labels;
    public bool reportWho, reportWhat, reportWhere;
}

public interface IVoiceDialogue
{
    void SendPlayerAudio(NpcRole role, byte[] wav);
    void SendPlayerText(NpcRole role, string text);
    event System.Action<NpcRole, NpcTurnResult> OnTurnResult;
}

public enum TeacherPhase
{
    Office, Walking, Counseling, Done
}

public static class TeacherState
{
    public static TeacherPhase Phase = TeacherPhase.Office;

    public static event System.Action OnOfficeTalkDone;
    public static event System.Action OnReportDone;

    public static void RaiseOfficeTalkDone()
        => OnOfficeTalkDone?.Invoke();

    public static void RaiseReportDone()
        => OnReportDone?.Invoke();
}

