using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

public class NPCDialogueSetup
{
    [MenuItem("BE-THE-ONE/Setup NPC Dialogue")]
    public static void Setup()
    {
        SetupNPC(
            "NPC_01", "학생 1",
            "안녕! 무슨 일이야?",
            "인사하기", "상황 물어보기",
            "반가워!", "나도 자세히는 모르겠어."
        );

        SetupNPC(
            "NPC_02", "학생 2",
            "혹시 나한테 할 말 있어?",
            "대화하기", "도움 요청하기",
            "그래, 이야기해 보자.",
            "내가 도와줄게."
        );

        SetupNPC(
            "NPC_03", "학생 3",
            "무슨 일이 있었는지 알고 있어?",
            "상황 설명하기", "의견 묻기",
            "그런 일이 있었구나.",
            "선생님께 말씀드리는 게 좋겠어."
        );

        SetupNPC(
            "NPC_Teacher", "선생님",
            "무슨 일이 있었는지 말해 줄래?",
            "상황 설명하기", "상담 요청하기",
            "차근차근 이야기해 보렴.",
            "함께 해결 방법을 찾아보자."
        );

        EditorSceneManager.MarkSceneDirty(
            EditorSceneManager.GetActiveScene());

        Debug.Log("NPC Dialogue Setup Complete!");
    }

    private static void SetupNPC(
        string objectName,
        string npcName,
        string greeting,
        string choice1,
        string choice2,
        string response1,
        string response2)
    {
        GameObject npc = GameObject.Find(objectName);

        if (npc == null)
        {
            Debug.LogWarning(objectName + " not found.");
            return;
        }

        NPCDialogue dialogue =
            npc.GetComponent<NPCDialogue>();

        if (dialogue == null)
            dialogue = npc.AddComponent<NPCDialogue>();

        dialogue.npcName = npcName;
        dialogue.greeting = greeting;
        dialogue.choices = new string[] {
            choice1, choice2
        };
        dialogue.responses = new string[] {
            response1, response2
        };

        EditorUtility.SetDirty(dialogue);
    }
}
