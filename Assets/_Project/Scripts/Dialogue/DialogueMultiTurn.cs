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
        if (waiting || string.IsNullOrWhiteSpace(text))
            return;

        StartCoroutine(Turn(role, text, null));
    }

    public void SendPlayerAudio(NpcRole role, byte[] wav)
    {
        if (waiting || wav == null || wav.Length == 0)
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

    private string NameOf(NpcRole role)
    {
        switch (role)
        {
            case NpcRole.Victim: return "피해 학생";
            case NpcRole.Bully: return "가해 학생";
            case NpcRole.Friend: return "친구";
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
            Debug.LogWarning("[Gemini] Fallback");

            StartFallbackChoices(role);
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

        OnTurnResult?.Invoke(role, result);

        if (role == NpcRole.Teacher)
            CheckTeacherReport(result);
    }
}


