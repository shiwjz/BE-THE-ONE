using System;
using UnityEngine;

public partial class DialogueManager
{
    private bool fallbackMode;
    private const int TeacherLeaveChoice = 2;

    private DialogueLineData FallbackLine(
        string name, string text,
        string[] choices, string[] labels)
    {
        return new DialogueLineData
        {
            speakerName = NameOf(currentRole),
            text = text,
            choices = choices,
            choiceLabels = labels
        };
    }

    private void StartFallbackChoices(
        NpcRole role, bool needsDetails = false,
        string status = "음성 대화를 진행할 수 없어요.")
    {
        fallbackMode = true;

        switch (role)
        {
            case NpcRole.Victim:

                if (debugStage >= 3)
                {
                    victimAskedForHelp = true;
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
                            "최민식이 교실에서 김민서를 놀리고 책상을 발로 찼어요.",
                            "친구가 힘들어하고 있어요.",
                            "나중에 다시 말씀드릴게요."
                        },
                        new[]
                        {
                            "",
                            "",
                            ""
                        })
                };
                break;
        }

        lineIndex = 0;
        choiceIndex = 0;

        ShowLine();

        dialogueUI.ShowStatus(status);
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

        if (currentRole == NpcRole.Teacher && choiceIndex == TeacherLeaveChoice)
        {
            EndDialogue();
            return true;
        }

        string[] labels =
            line.choiceLabels[choiceIndex].Split(
                new[] { ',' },
                StringSplitOptions.RemoveEmptyEntries);

        var result = new NpcTurnResult
        {
            transcript = line.choices[choiceIndex],
            labels = labels,
            reply = GetFallbackReply(line, labels),
            emotion = currentRole == NpcRole.Bully
                ? "angry" : "calm",
            reportWho = currentRole == NpcRole.Teacher
                && choiceIndex == 0,
            reportWhat = currentRole == NpcRole.Teacher
                && choiceIndex == 0,
            reportWhere = currentRole == NpcRole.Teacher
                && choiceIndex == 0
        };

        var trust = TrustForLog(currentRole);
        int? beforeTrust = trust != null ? (int?)trust.TrustScore : null;

        dialogueUI.ShowPlayerLine(result.transcript);

        if (voiceOnlyDialogue && currentRole == NpcRole.Victim && debugStage >= 3
            && victimAskedForHelp && Array.IndexOf(labels, "promise_help") >= 0
            && ActionRecordManager.Instance is { } actions
            && !actions.HasDone(PlayerActionType.VictimAskedHelp))
        {
            actions.RecordAction(PlayerActionType.VictimAskedHelp, result.transcript);
        }

        OnTurnResult?.Invoke(currentRole, result);

        if (currentRole == NpcRole.Victim)
        {
            if (debugStage >= 3 && !victimAskedForHelp)
            {
                victimAskedForHelp = true;
                result.reply = "혹시 나 좀 도와줄 수 있어?";
            }
            else if (debugStage < 3)
            {
                victimAskedForHelp = false;
                result.reply = GetFallbackReply(line, labels);
            }
        }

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
                result.reply = "누가 어떤 행동을 했는지 알려줄래?";
                StartFallbackChoices(currentRole, true);
            }
        }
        else
        {
            fallbackMode = false;
            lines = new[]
            {
                new DialogueLineData
                {
                    speakerName = line.speakerName,
                    text = result.reply
                }
            };
            lineIndex = 0;
            ShowLine();
            dialogueUI.ShowStatus("A: 대화 닫기");
        }

        LogTurn("Fallback", currentRole, result, trust, beforeTrust);
        return true;
    }

    private string GetFallbackReply(DialogueLineData line, string[] labels)
    {
        bool asksAdult = Array.IndexOf(labels, "invite_adult") >= 0;
        return currentRole switch
        {
            NpcRole.Victim when asksAdult => "응… 네가 먼저 말해주면 좋겠어.",
            NpcRole.Victim when Array.IndexOf(labels, "promise_help") >= 0 => "고마워. 선생님께 말씀드려 줄 수 있어?",
            NpcRole.Victim when debugStage >= 2 => "네가 옆에 있어 주니까 조금 안심돼.",
            NpcRole.Victim => "고마워… 지금은 조금만 혼자 있고 싶어.",
            NpcRole.Bully when asksAdult => "선생님한테까지 말한다고? 그냥 장난이었어.",
            NpcRole.Bully => "됐어. 그냥 장난이었다니까.",
            NpcRole.Friend when asksAdult => "직접 나서긴 무섭지만, 내가 봤다고는 말해줄 수 있어.",
            NpcRole.Friend => "응, 나도 다음엔 내가 표적이 될까 봐 무서워.",
            _ => line.text
        };
    }
}
