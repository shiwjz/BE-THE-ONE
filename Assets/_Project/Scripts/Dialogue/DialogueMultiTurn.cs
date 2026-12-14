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

    private string teacherContext = "";

    private void CheckTeacherReport(NpcTurnResult result)
    {
        if (TeacherState.Phase !=
            TeacherPhase.Counseling)
            return;

        if (!result.reportWho || !result.reportWhat)
        {
            Debug.Log("[Teacher] More information needed");
            return;
        }

        string reply =
            "알려줘서 정말 고마워. 혼자 해결하려고 하지 않아도 돼. 선생님이 바로 확인할게.";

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

        TeacherState.Phase = TeacherPhase.Done;
        TeacherState.RaiseReportDone();

        Debug.Log("[Teacher] REPORT SUCCESS");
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

        return common.text + "\n\n" +
            persona.text +
            "\n현재 피해 학생 마음 단계: " + debugStage + "\n행동 기록: " + teacherContext;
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

    private IEnumerator Turn(
        NpcRole role, string text, byte[] wav)
    {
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

        waiting = false;
        dialogueUI.ShowStatus("");

        if (result == null)
        {
            if (voiceOnlyDialogue)
            {
                Debug.LogWarning("[Gemini] 음성 대화 요청 실패");
                dialogueUI.ShowStatus("연결이 불안정해요. 다시 말해 주세요.");
            }
            else
            {
                Debug.LogWarning("[Gemini] Fallback");
                StartFallbackChoices(role);
            }
            yield break;
        }

        // A valid API response leaves choice-based fallback mode.
        fallbackMode = false;

        if (string.IsNullOrWhiteSpace(result.transcript))
        {
            // Keep the displayed dialogue and the underlying line in sync.
            lines = new DialogueLineData[]
            {
                new DialogueLineData
                {
                    speakerName = NameOf(role),
                    text = "잘 못 들었어. 다시 말해줄래?"
                }
            };

            lineIndex = 0;
            ShowLine();
            dialogueUI.ShowPlayerLine("");
            yield break;
        }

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

        lines = new DialogueLineData[]
        {
            new DialogueLineData
            {
                speakerName = NameOf(role),
                text = result.reply
            }
        };

        lineIndex = 0;
        ShowLine();

        dialogueUI.ShowPlayerLine(result.transcript);

        Debug.Log(
            $"[Turn] {role} | " +
            $"나: {result.transcript} | " +
            $"대답: {result.reply} | " +
            $"라벨: {string.Join(",", result.labels)} | " +
            $"감정: {result.emotion}");

        if (!voiceOnlyDialogue)
            OnTurnResult?.Invoke(role, result);

        if (role == NpcRole.Teacher)
            CheckTeacherReport(result);
    }
}


