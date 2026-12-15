using System;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class DialogueManager : MonoBehaviour, IDialogueService, IVoiceDialogue
{
    private GeminiAPI geminiAPI;
    private VRDialogueUI dialogueUI;
    private NPCSpeech dialogueSpeech;

    [Header("NPC Spatial Audio")]
    [SerializeField] private NPCSpeech victimSpeech;
    [SerializeField] private NPCSpeech bullySpeech;
    [SerializeField] private NPCSpeech friendSpeech;
    [SerializeField] private NPCSpeech teacherSpeech;

    private NPCSpeech SpeechOf(NpcRole role)
    {
        switch (role)
        {
            case NpcRole.Victim: return victimSpeech;
            case NpcRole.Bully: return bullySpeech;
            case NpcRole.Friend: return friendSpeech;
            case NpcRole.Teacher: return teacherSpeech;
            default: return null;
        }
    }

    private void StopAllSpeech()
    {
        dialogueSpeech?.StopSpeech();
        victimSpeech?.StopSpeech();
        bullySpeech?.StopSpeech();
        friendSpeech?.StopSpeech();
        teacherSpeech?.StopSpeech();
    }

    private DialogueLineData[] lines;
    private int lineIndex;
    private int choiceIndex;
    private bool waiting;
    private bool active;
    [SerializeField] private bool voiceOnlyDialogue;
    private bool scenarioEnded;
    private bool bottleThanksPending;
    private bool bottleThanksShown;
    private bool teacherReportPending;
    private int dialogueSession;
    private bool victimAskedForHelp;
    public bool ScenarioEnded => scenarioEnded;
    private int lastInputFrame = -1;

    private Action<int> choiceCallback;
    private Action finishCallback;

    private NpcRole currentRole;

    public bool IsDialogueActive => active;
    // 현재 음성 대화가 가능한 NPC 확인
public bool TryGetVoiceRole(out NpcRole role)
{
    role = currentRole;

    if (!active || waiting || teacherReportPending || scenarioEnded)
        return false;

    if (currentRole == NpcRole.Teacher &&
        TeacherState.Phase != TeacherPhase.Counseling)
        return false;

    return true;
}

// 녹음된 음성을 현재 대화 중인 NPC에게 전달
public void SendRecordedAudio(NpcRole role, byte[] wav)
{
    if (!TryGetVoiceRole(out NpcRole activeRole))
        return;

    if (role != activeRole)
        return;

    if (wav == null || wav.Length == 0)
    {
        StartFallbackChoices(role, status: "음성 입력을 받지 못했어요.");
        return;
    }

    SendPlayerAudio(role, wav);
}


    public void UseChoicesAfterRecordingFailure(NpcRole role, string reason)
    {
        if (TryGetVoiceRole(out var activeRole) && role == activeRole)
            StartFallbackChoices(role, status: reason);
    }

    void Awake()
    {
        dialogueSpeech = GetComponent<NPCSpeech>();

        if (dialogueSpeech == null)
            dialogueSpeech = gameObject.AddComponent<NPCSpeech>();

        geminiAPI = GetComponent<GeminiAPI>();

        if (geminiAPI == null)
            geminiAPI = gameObject.AddComponent<GeminiAPI>();

        dialogueUI = GetComponent<VRDialogueUI>();

        if (dialogueUI == null)
            dialogueUI = gameObject.AddComponent<VRDialogueUI>();
    }

    public void StartNpcDialogue(
        NpcRole role,
        DialogueLineData[] lines,
        Action<int> onChoiceSelected = null,
        Action onDialogueFinished = null)
    {
        if (active || scenarioEnded || validationRunning) return;

        dialogueSession++;
        teacherReportPending = false;
        fallbackMode = false;
        currentRole = role;

        NPCSpeech npcSpeech = SpeechOf(role);

dialogueUI.SetTarget(
    npcSpeech != null ? npcSpeech.transform : null,
    voiceOnlyDialogue && role == NpcRole.Bully
);


        this.lines = lines != null && lines.Length > 0
            ? lines
            : GetDefaultLines(role);

        if (voiceOnlyDialogue && role != NpcRole.Teacher)
        {
            this.lines = new[] { new DialogueLineData
            {
                speakerName = NameOf(role),
                text = this.lines[0].text
            } };
        }

        choiceCallback = onChoiceSelected;
        finishCallback = onDialogueFinished;

        active = true;
        waiting = false;
        lineIndex = 0;
        choiceIndex = 0;
        lastInputFrame = Time.frameCount;

        dialogueUI.ShowPlayerLine("");
        dialogueUI.ShowStatus("");
        ShowLine();
    }

    public void StartTeacherAIDialogue(
        string actionContextSummary,
        Action onDialogueFinished = null)
    {
        if (active || scenarioEnded) return;

        switch (TeacherState.Phase)
        {
            case TeacherPhase.Office:
                geminiAPI.ClearHistory(NpcRole.Teacher);

                StartNpcDialogue(
                    NpcRole.Teacher,
                    new DialogueLineData[]
                    {
                        new DialogueLineData
                        {
                            speakerName = "선생님",
                            text = "그래, 여기는 다른 선생님들도 계시니까 상담실에서 이야기하자."
                        }
                    },
                    null,
                    () =>
                    {
                        TeacherState.Phase =
                            TeacherPhase.Walking;

                        TeacherState.RaiseOfficeTalkDone();
                    });
                break;

            case TeacherPhase.Walking:
                return;

            case TeacherPhase.Counseling:
                StartNpcDialogue(
                    NpcRole.Teacher,
                    new DialogueLineData[]
                    {
                        new DialogueLineData
                        {
                            speakerName = "선생님",
                            text = "무슨 일인지 천천히 말해줄래?"
                        }
                    },
                    null,
                    () =>
                    {
                        if (TeacherState.Phase ==
                            TeacherPhase.Done)
                            onDialogueFinished?.Invoke();
                    });
                break;

            case TeacherPhase.Done:
                StartNpcDialogue(
                    NpcRole.Teacher,
                    new DialogueLineData[]
                    {
                        new DialogueLineData
                        {
                            speakerName = "선생님",
                            text = "선생님이 지금 확인하러 갈게."
                        }
                    });
                break;
        }
    }

    private void ShowLine()
    {
        if (lines == null || lineIndex < 0 || lineIndex >= lines.Length)
        {
            EndDialogue();
            return;
        }

        choiceIndex = 0;

        DialogueLineData line = lines[lineIndex];

        StopAllSpeech();
        (SpeechOf(currentRole) ?? dialogueSpeech)?.Speak(line.text);

        dialogueUI.SetVoiceInputAvailable(TryGetVoiceRole(out _));
        dialogueUI.Show(
            NameOf(currentRole),
            line.text,
            voiceOnlyDialogue && !fallbackMode ? null : line.choices,
            choiceIndex
        );
    }

    public void NextLine()
    {
        if (!active || waiting) return;

        if (lastInputFrame == Time.frameCount)
            return;

        lastInputFrame = Time.frameCount;

        if (teacherReportPending && currentRole == NpcRole.Teacher)
        {
            teacherReportPending = false;
            TeacherState.Phase = TeacherPhase.Done;
            Debug.Log("[Teacher] REPORT SUCCESS");
            EndDialogue();
            TeacherState.RaiseReportDone();
            return;
        }

        if (lines == null || lineIndex < 0 || lineIndex >= lines.Length)
            return;

        DialogueLineData line = lines[lineIndex];

        if (line.choices != null && line.choices.Length > 0)
        {
            if (HandleFallbackChoice(line))
                return;

            choiceCallback?.Invoke(choiceIndex);
            Debug.Log("Choice selected: " + choiceIndex);
        }

        lineIndex++;

        if (lineIndex >= lines.Length)
            EndDialogue();
        else
            ShowLine();
    }

    public void ChangeChoice()
    {
        if (!active || waiting || lines == null || lineIndex < 0 || lineIndex >= lines.Length
            || (voiceOnlyDialogue && !fallbackMode))
            return;

        DialogueLineData line = lines[lineIndex];

        if (line.choices == null || line.choices.Length == 0)
            return;

        choiceIndex = (choiceIndex + 1) % line.choices.Length;

        dialogueUI.Show(
            NameOf(currentRole),
            line.text,
            line.choices,
            choiceIndex
        );
    }

    public void EndDialogue()
    {
        if (!active) return;

        dialogueSession++;
        StopAllCoroutines();
        fallbackMode = false;
        teacherReportPending = false;

        active = false;
        waiting = false;

        StopAllSpeech();
        dialogueUI.Hide();

        Action completed = finishCallback;
        finishCallback = null;
        choiceCallback = null;

        Debug.Log("Dialogue finished: " + currentRole);

        completed?.Invoke();
    }

    void Update()
    {
        if (scenarioEnded) return;
        if ((!voiceOnlyDialogue || fallbackMode) && active && OVRInput.GetDown(OVRInput.Button.Two))
            ChangeChoice();

        if (bottleThanksPending && !waiting && (!active || currentRole == NpcRole.Victim))
            ShowBottleThanks();

        // PC 테스트 전용 입력
       // PC 테스트 전용 입력
if (gameObject.scene.name != "Test_Jeongheon" &&
    gameObject.scene.name != "SchoolBuilding_A" &&
    gameObject.scene.name != "SchoolBuilding_A_16week")
    return;

        Keyboard kb = Keyboard.current;

        if (kb == null) return;

        if (validationRunning)
            return;

        if (kb.f9Key.wasPressedThisFrame)
        {
            RunValidation();
            return;
        }

        if (kb.f8Key.wasPressedThisFrame)
        {
            geminiAPI.forceFailure =
                !geminiAPI.forceFailure;

            Debug.Log("[TEST] Force Failure: "
                + geminiAPI.forceFailure);

            return;
        }

        if (kb.f6Key.wasPressedThisFrame && !active)
        {
            TeacherState.Phase = TeacherPhase.Counseling;
            Debug.Log("[Teacher] Counseling test mode");
            StartTeacherAIDialogue("PC test");
            return;
        }

        if (kb.yKey.wasPressedThisFrame)
        {
            string path = System.IO.Path.Combine(
                Application.streamingAssetsPath,
                "test.wav");

            if (System.IO.File.Exists(path))
            {
                SendPlayerAudio(
                    active ? currentRole : testRole,
                    System.IO.File.ReadAllBytes(path));
            }
            else
            {
                Debug.LogWarning("test.wav not found.");
            }

            return;
        }

        if (kb.tKey.wasPressedThisFrame)
        {
            SendPlayerText(
                active ? currentRole : testRole,
                testText);
            return;
        }

        if (!active)
        {
            if (kb.digit1Key.wasPressedThisFrame)
                StartNpcDialogue(NpcRole.Victim, null);

            else if (kb.digit2Key.wasPressedThisFrame)
                StartNpcDialogue(NpcRole.Bully, null);

            else if (kb.digit3Key.wasPressedThisFrame)
                StartNpcDialogue(NpcRole.Friend, null);

            else if (kb.digit4Key.wasPressedThisFrame)
                StartTeacherAIDialogue(
                    "학교에서 친구가 괴롭힘을 당하는 상황을 목격했습니다."
                );
        }
        else
        {
            if (kb.tabKey.wasPressedThisFrame)
                ChangeChoice();

            if (kb.spaceKey.wasPressedThisFrame)
                NextLine();

            if (kb.escapeKey.wasPressedThisFrame)
                EndDialogue();
        }
    }

    public void ShowBottleThanks()
    {
        if (scenarioEnded || bottleThanksShown)
            return;
        if (waiting || (active && currentRole != NpcRole.Victim))
        {
            bottleThanksPending = true;
            return;
        }

        bottleThanksPending = false;
        bottleThanksShown = true;
        fallbackMode = false;
        dialogueUI.ShowStatus("");

        var thanks = new DialogueLineData
        {
            speakerName = NameOf(NpcRole.Victim),
            text = "나 주는 거야? 고마워, 잘 마실게."
        };

        if (!active)
        {
            StartNpcDialogue(NpcRole.Victim, new[] { thanks });
            return;
        }

        lines = new[] { thanks };
        lineIndex = 0;
        dialogueUI.ShowPlayerLine("");
        ShowLine();
    }

    public void CloseForScenarioEnd()
    {
        scenarioEnded = true;
        EndDialogue();
    }

    private DialogueLineData[] GetDefaultLines(NpcRole role)
    {
        if (voiceOnlyDialogue)
            return GetVoiceOpening(role);

        switch (role)
        {
            case NpcRole.Victim:
                return new DialogueLineData[]
                {
                    new DialogueLineData
                    {
                        speakerName = "피해 학생",
                        text = "요즘 친구들이 나를 계속 놀려서 힘들어.",
                        choices = new string[]
                        {
                            "괜찮아? 내가 도와줄게.",
                            "선생님께 함께 말씀드리자."
                        }
                    },
                    new DialogueLineData
                    {
                        speakerName = "피해 학생",
                        text = "내 이야기를 들어줘서 고마워."
                    }
                };

            case NpcRole.Bully:
                return new DialogueLineData[]
                {
                    new DialogueLineData
                    {
                        speakerName = "가해 학생",
                        text = "그냥 장난친 건데 왜 그래?",
                        choices = new string[]
                        {
                            "상대방이 싫어하면 장난이 아니야.",
                            "친구에게 사과하는 게 어떨까?"
                        }
                    },
                    new DialogueLineData
                    {
                        speakerName = "가해 학생",
                        text = "그냥 장난이었다니까?"
                    }
                };

            default:
                return new DialogueLineData[]
                {
                    new DialogueLineData
                    {
                        speakerName = "친구",
                        text = "나도 그 상황을 봤어. 어떻게 해야 할까?",
                        choices = new string[]
                        {
                            "피해 학생을 도와주자.",
                            "선생님께 상황을 알려드리자."
                        }
                    },
                    new DialogueLineData
                    {
                        speakerName = "친구",
                        text = "무서워... 봤다고는 말해줄 수 있어."
                    }
                };
        }
    }

    private DialogueLineData[] GetVoiceOpening(NpcRole role)
    {
        string opening = role switch
        {
            NpcRole.Victim => debugStage >= 3 ? "혹시 나 좀 도와줄 수 있어?"
                : debugStage == 2 ? "아까 일 때문에 아직 좀 무서워." : "나 혼자 있고 싶어.",
            NpcRole.Bully => "그냥 장난친 건데 왜 그래?",
            _ => "나도 봤어. 근데 나까지 괴롭히면 어떡해?"
        };

        if (role == NpcRole.Victim && debugStage >= 3)
            victimAskedForHelp = true;

        return new[] { new DialogueLineData { speakerName = NameOf(role), text = opening } };
    }
}
