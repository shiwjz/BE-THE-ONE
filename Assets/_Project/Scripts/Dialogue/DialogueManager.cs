using System;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class DialogueManager : MonoBehaviour, IDialogueService, IVoiceDialogue
{
    private GeminiAPI geminiAPI;
    private VRDialogueUI dialogueUI;
    private NPCSpeech dialogueSpeech;

    private DialogueLineData[] lines;
    private int lineIndex;
    private int choiceIndex;
    private bool waiting;
    private bool active;
    private int lastInputFrame = -1;

    private Action<int> choiceCallback;
    private Action finishCallback;

    private NpcRole currentRole;

    public bool IsDialogueActive => active;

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
        if (active) return;

        currentRole = role;

        this.lines = lines != null && lines.Length > 0
            ? lines
            : GetDefaultLines(role);

        choiceCallback = onChoiceSelected;
        finishCallback = onDialogueFinished;

        active = true;
        waiting = false;
        lineIndex = 0;
        choiceIndex = 0;
        lastInputFrame = Time.frameCount;

        ShowLine();
    }

    public void StartTeacherAIDialogue(
        string actionContextSummary,
        Action onDialogueFinished = null)
    {
        if (active) return;

        currentRole = NpcRole.Teacher;
        active = true;
        waiting = true;
        finishCallback = onDialogueFinished;
        lastInputFrame = Time.frameCount;

        dialogueUI.Show(
            "선생님",
            "선생님이 상황을 확인하고 있어요...",
            null,
            0
        );

        StartCoroutine(geminiAPI.GenerateResponse(
            actionContextSummary,
            answer =>
            {
                if (!active) return;

                waiting = false;

                if (string.IsNullOrWhiteSpace(answer))
                {
                    answer = "알려줘서 고마워. 혼자 해결하려 하지 말고 선생님과 함께 해결해 보자.";
                    Debug.LogWarning("Fallback dialogue used.");
                }

                lines = new DialogueLineData[]
                {
                    new DialogueLineData
                    {
                        speakerName = "선생님",
                        text = answer
                    }
                };

                lineIndex = 0;
                choiceIndex = 0;

                ShowLine();
            }
        ));
    }

    private void ShowLine()
    {
        if (lines == null || lineIndex >= lines.Length)
        {
            EndDialogue();
            return;
        }

        choiceIndex = 0;

        DialogueLineData line = lines[lineIndex];

        dialogueSpeech?.Speak(line.text);

        dialogueUI.Show(
            line.speakerName,
            line.text,
            line.choices,
            choiceIndex
        );
    }

    public void NextLine()
    {
        if (!active || waiting) return;

        if (lastInputFrame == Time.frameCount)
            return;

        lastInputFrame = Time.frameCount;

        DialogueLineData line = lines[lineIndex];

        if (line.choices != null && line.choices.Length > 0)
        {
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
        if (!active || waiting || lines == null)
            return;

        DialogueLineData line = lines[lineIndex];

        if (line.choices == null || line.choices.Length == 0)
            return;

        choiceIndex = (choiceIndex + 1) % line.choices.Length;

        dialogueUI.Show(
            line.speakerName,
            line.text,
            line.choices,
            choiceIndex
        );
    }

    public void EndDialogue()
    {
        if (!active) return;

        StopAllCoroutines();

        active = false;
        waiting = false;

        dialogueSpeech?.StopSpeech();
        dialogueUI.Hide();

        Action completed = finishCallback;
        finishCallback = null;
        choiceCallback = null;

        Debug.Log("Dialogue finished: " + currentRole);

        completed?.Invoke();
    }

    void Update()
    {
        if (active && OVRInput.GetDown(OVRInput.Button.Two))
            ChangeChoice();

        // PC 테스트 전용 입력
        if (gameObject.scene.name != "Test_Jeongheon")
            return;

        Keyboard kb = Keyboard.current;

        if (kb == null) return;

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

    private DialogueLineData[] GetDefaultLines(NpcRole role)
    {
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
}



