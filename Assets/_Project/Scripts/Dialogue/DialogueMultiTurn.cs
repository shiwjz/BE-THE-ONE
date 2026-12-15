using System;
using System.Collections;
using UnityEngine;

public partial class DialogueManager
{
    public event Action<NpcRole, NpcTurnResult> OnTurnResult;

    [Header("Victim Stage")]
    [Range(1, 3)]
    public int debugStage = 1;

    [Header("PC Test - T")]
    public NpcRole testRole = NpcRole.Victim;

    [TextArea]
    public string testText = "아까 많이 놀랐지?";

    public void SendPlayerText(NpcRole role, string text)
    {
        if (scenarioEnded || waiting || string.IsNullOrWhiteSpace(text))
            return;

        StartCoroutine(Turn(role, text, null));
    }

    public void SendPlayerAudio(NpcRole role, byte[] wav)
    {
        if (scenarioEnded || waiting || wav == null || wav.Length == 0)
            return;

        StartCoroutine(Turn(role, null, wav));
    }

    private void CheckTeacherReport(NpcTurnResult result)
    {
        if (teacherReportPending || TeacherState.Phase !=
            TeacherPhase.Counseling)
            return;

        if (!result.reportWho || !result.reportWhat)
        {
            Debug.Log("[Teacher] More information needed");
            return;
        }

        string reply =
            "알려줘서 정말 고마워. 혼자 해결하려고 하지 않아도 돼. 선생님이 바로 확인할게.";
        result.reply = reply;
        teacherReportPending = true;
        fallbackMode = false;
        dialogueUI.ShowStatus("");

        lines = new DialogueLineData[]
        {
            new DialogueLineData
            {
                speakerName = "선생님",
                text = reply
            }
        };

        lineIndex = 0;
        ShowLine();
        dialogueUI.ShowPlayerLine(result.transcript);

        Debug.Log("[Teacher] REPORT READY - 마지막 대사 확인 대기");
    }

    private string BuildSystemPrompt(NpcRole role)
    {
        var common = Resources.Load<TextAsset>(
            "Prompts/common");

        var persona = Resources.Load<TextAsset>(
            "Prompts/" + role.ToString().ToLowerInvariant());

        if (common == null || persona == null)
        {
            Debug.LogWarning("Prompt file missing.");
            return null;
        }

        string prompt = common.text + "\n\n" + persona.text;
        // 선생님에게 사건이나 행동 기록을 미리 전달하지 않는다.
        return role == NpcRole.Victim
            ? prompt + "\n현재 피해 학생 마음 단계: " + debugStage
            : prompt;
    }

    public string NameOf(NpcRole role)
    {
        switch (role)
        {
            case NpcRole.Victim: return "김민서";
            case NpcRole.Bully: return "최민식";
            case NpcRole.Friend: return "이하람";
            default: return "선생님";
        }
    }

    private VictimTrustManager TrustForLog(NpcRole role)
    {
        if (role != NpcRole.Victim) return null;
        foreach (var trust in FindObjectsByType<VictimTrustManager>(FindObjectsSortMode.None))
            if (trust.dialogueManager == this) return trust;
        return null;
    }

    private void LogTurn(string source, NpcRole role, NpcTurnResult result,
        VictimTrustManager trust, int? before)
    {
        string message = $"[{source}] {NameOf(role)} ({role}) | 나: {result.transcript} | " +
            $"대답: {result.reply} | 라벨: {string.Join(",", result.labels ?? Array.Empty<string>())} | 감정: {result.emotion}";
        if (role == NpcRole.Victim)
            message += trust != null && before.HasValue
                ? $" | 신뢰도: {before.Value} → {trust.TrustScore} (변화 {trust.TrustScore - before.Value:+0;-0;0}) | 단계: {trust.CurrentStage}"
                : " | 신뢰도 연결 미확인";
        if (role == NpcRole.Teacher)
            message += $" | 신고: who={result.reportWho}, what={result.reportWhat}, where={result.reportWhere}";
        Debug.Log(message);
    }

    private IEnumerator Turn(
        NpcRole role, string text, byte[] wav)
    {
        if (scenarioEnded || teacherReportPending || validationRunning)
            yield break;
        if (role == NpcRole.Teacher &&
            TeacherState.Phase != TeacherPhase.Counseling)
            yield break;

        if (active && currentRole != role)
            yield break;

        if (!active)
        {
            StartNpcDialogue(role, new DialogueLineData[]
            {
                new DialogueLineData
                {
                    speakerName = NameOf(role),
                    text = "..."
                }
            });
        }

        if (!active || currentRole != role) yield break;
        int session = dialogueSession;
        waiting = true;

        dialogueUI.ShowStatus("생각하는 중...");

        // Clear the previous transcript while waiting for new audio.
        dialogueUI.ShowPlayerLine(text ?? "");

        NpcTurnResult result = null;
        string prompt = BuildSystemPrompt(role);

        if (prompt != null)
        {
            yield return geminiAPI.SendTurn(
                role, prompt, text, wav,
                r => result = r);
        }

        if (!active || scenarioEnded || currentRole != role || session != dialogueSession)
            yield break;

        waiting = false;
        dialogueUI.ShowStatus("");

        if (result == null)
        {
            Debug.LogWarning("[Gemini] 대화 응답 없음");
            StartFallbackChoices(role);
            yield break;
        }

        if (string.IsNullOrWhiteSpace(result.transcript))
        {
            if (wav != null)
            {
                StartFallbackChoices(role, status: "음성을 알아듣지 못했어요.");
                yield break;
            }

            lines = new[] { new DialogueLineData
            {
                speakerName = NameOf(role),
                text = "잘 못 들었어. 다시 말해줄래?"
            } };
            lineIndex = 0;
            ShowLine();
            dialogueUI.ShowPlayerLine("");
            yield break;
        }

        fallbackMode = false;

        var trust = TrustForLog(role);
        int? beforeTrust = trust != null ? (int?)trust.TrustScore : null;
        var actions = ActionRecordManager.Instance;
        if (voiceOnlyDialogue && role == NpcRole.Victim && debugStage >= 3 && victimAskedForHelp
            && Array.IndexOf(result.labels ?? Array.Empty<string>(), "promise_help") >= 0
            && actions != null && !actions.HasDone(PlayerActionType.VictimAskedHelp))
        {
            actions.RecordAction(PlayerActionType.VictimAskedHelp, result.transcript);
        }

        if (voiceOnlyDialogue)
            OnTurnResult?.Invoke(role, result);

        if (voiceOnlyDialogue && role == NpcRole.Victim && debugStage >= 3 && !victimAskedForHelp)
        {
            victimAskedForHelp = true;
            result.reply = "혹시 나 좀 도와줄 수 있어?";
        }
        else if (role == NpcRole.Victim && debugStage < 3)
        {
            victimAskedForHelp = false;
        }

        if (role == NpcRole.Teacher && result.reportWho && result.reportWhat)
        {
            CheckTeacherReport(result);
        }
        else
        {
            lines = new[] { new DialogueLineData
            {
                speakerName = NameOf(role),
                text = result.reply
            } };
            lineIndex = 0;
            ShowLine();
            dialogueUI.ShowPlayerLine(result.transcript);
            if (role == NpcRole.Teacher)
                CheckTeacherReport(result);
        }

        if (!voiceOnlyDialogue)
            OnTurnResult?.Invoke(role, result);

        LogTurn("Turn", role, result, trust, beforeTrust);
    }
}


