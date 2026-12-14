using System;
using UnityEngine;

public partial class DialogueManager
{
    private bool fallbackMode;

    private DialogueLineData FallbackLine(
        string name, string text,
        string[] choices, string[] labels)
    {
        return new DialogueLineData
        {
            speakerName = name,
            text = text,
            choices = choices,
            choiceLabels = labels
        };
    }

    private void StartFallbackChoices(
        NpcRole role, bool needsDetails = false)
    {
        fallbackMode = true;

        switch (role)
        {
            case NpcRole.Victim:

                if (debugStage >= 3)
                {
                    lines = new[]
                    {
                        FallbackLine(
                            "피해 학생",
                            "혹시 나 좀 도와줄 수 있어?",
                            new[]
                            {
                                "내가 도와줄게.",
                                "선생님께 말씀드릴게."
                            },
                            new[]
                            {
                                "promise_help",
                                "promise_help,invite_adult"
                            })
                    };
                }
                else if (debugStage == 2)
                {
                    lines = new[]
                    {
                        FallbackLine(
                            "피해 학생",
                            "사실 많이 무서웠어.",
                            new[]
                            {
                                "내가 네 옆에 있을게.",
                                "선생님께 같이 말씀드리자."
                            },
                            new[]
                            {
                                "accompany",
                                "accompany,invite_adult"
                            })
                    };
                }
                else
                {
                    lines = new[]
                    {
                        FallbackLine(
                            "피해 학생",
                            "그냥 혼자 있고 싶어.",
                            new[]
                            {
                                "많이 놀랐겠다.",
                                "네 이야기를 들어줄게."
                            },
                            new[]
                            {
                                "empathy",
                                "listening"
                            })
                    };
                }
                break;

            case NpcRole.Bully:
                lines = new[]
                {
                    FallbackLine(
                        "가해 학생",
                        "그냥 장난이었다니까?",
                        new[]
                        {
                            "상대방이 싫어하면 장난이 아니야.",
                            "선생님께 말씀드릴게."
                        },
                        new[]
                        {
                            "calm",
                            "invite_adult"
                        })
                };
                break;

            case NpcRole.Friend:
                lines = new[]
                {
                    FallbackLine(
                        "친구",
                        "나도 봤지만 무서워.",
                        new[]
                        {
                            "우리 선생님께 알려드리자.",
                            "무서웠겠다."
                        },
                        new[]
                        {
                            "invite_adult",
                            "empathy"
                        })
                };
                break;

            default:
                lines = new[]
                {
                    FallbackLine(
                        "선생님",
                        needsDetails
                            ? "누가 어떤 행동을 했는지 알려줄래?"
                            : "무슨 일이 있었는지 알려줄래?",
                        new[]
                        {
                            "가해 학생이 교실에서 피해 학생을 놀렸어요.",
                            "친구가 힘들어하고 있어요."
                        },
                        new[]
                        {
                            "",
                            ""
                        })
                };
                break;
        }

        lineIndex = 0;
        choiceIndex = 0;

        ShowLine();

        dialogueUI.ShowStatus(
            "연결이 불안정해서 선택지로 대화해요.");
    }

    private bool HandleFallbackChoice(
        DialogueLineData line)
    {
        if (!fallbackMode ||
            line.choiceLabels == null ||
            line.choices == null)
            return false;

        if (choiceIndex < 0 ||
            choiceIndex >= line.choices.Length ||
            choiceIndex >= line.choiceLabels.Length)
            return false;

        string[] labels =
            line.choiceLabels[choiceIndex].Split(
                new[] { ',' },
                StringSplitOptions.RemoveEmptyEntries);

        var result = new NpcTurnResult
        {
            transcript = line.choices[choiceIndex],
            labels = labels,
            reply = line.text,
            emotion = currentRole == NpcRole.Bully
                ? "angry" : "calm",
            reportWho = currentRole == NpcRole.Teacher
                && choiceIndex == 0,
            reportWhat = currentRole == NpcRole.Teacher
                && choiceIndex == 0,
            reportWhere = currentRole == NpcRole.Teacher
                && choiceIndex == 0
        };

        Debug.Log(
            "[Fallback] " + currentRole +
            " | " + result.transcript +
            " | 라벨: " + string.Join(",", labels));

        dialogueUI.ShowPlayerLine(result.transcript);

        OnTurnResult?.Invoke(currentRole, result);

        if (currentRole == NpcRole.Teacher)
        {
            if (result.reportWho && result.reportWhat)
            {
                fallbackMode = false;
                dialogueUI.ShowStatus("");
                CheckTeacherReport(result);
            }
            else
            {
                StartFallbackChoices(currentRole, true);
            }
        }
        else
        {
            StartFallbackChoices(currentRole);
        }

        return true;
    }
}
