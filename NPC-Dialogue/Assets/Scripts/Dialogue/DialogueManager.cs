using UnityEngine;
using UnityEngine.InputSystem;

public class DialogueManager : MonoBehaviour
{
    private NPCDialogue currentNPC;
    private string currentText;
    private bool isAnswered;
    private bool isWaiting;
    private GeminiAPI geminiAPI;

    void Awake()
    {
        geminiAPI = GetComponent<GeminiAPI>();

        if (geminiAPI == null)
            geminiAPI = gameObject.AddComponent<GeminiAPI>();
    }

    private void RequestAI(int index)
    {
        string choice = currentNPC.choices[index];

        string fallback =
            index < currentNPC.responses.Length
            ? currentNPC.responses[index]
            : "함께 해결 방법을 찾아보자.";

        isWaiting = true;
        currentText = "선생님이 생각하고 있어요...";

        currentNPC.GetComponent<NPCSpeech>()?.StopSpeech();

        string situation =
            index == 0
            ? "친구와 갈등이 생겨 상황을 설명하려는 학생"
            : "친구 문제로 상담을 요청하는 학생";

        StartCoroutine(geminiAPI.GenerateResponse(
            situation + ". 선택한 대사: " + choice,
            answer =>
            {
                currentText =
                    string.IsNullOrWhiteSpace(answer)
                    ? fallback
                    : answer;

                if (string.IsNullOrWhiteSpace(answer))
                    Debug.LogWarning("Fallback dialogue used.");

                isWaiting = false;
                isAnswered = true;

                currentNPC.GetComponent<NPCSpeech>()?
                    .Speak(currentText);
            }
        ));
    }

    private GUIStyle textStyle;
    private GUIStyle buttonStyle;
    private GUIStyle titleStyle;

    void Update()
    {
        if (Mouse.current == null) return;

        if (currentNPC != null) return;

        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            if (Camera.main == null) return;

            Ray ray = Camera.main.ScreenPointToRay(
                Mouse.current.position.ReadValue());

            if (Physics.Raycast(ray, out RaycastHit hit))
            {
                NPCDialogue npc =
                    hit.collider.GetComponentInParent<NPCDialogue>();

                if (npc != null)
                {
                    StartDialogue(npc);
                }
            }
        }
    }

    public void StartDialogue(NPCDialogue npc)
    {
        currentNPC = npc;
        currentText = npc.greeting;
        npc.GetComponent<NPCSpeech>()?.Speak(currentText);
        isAnswered = false;
    }

    public void EndDialogue()
    {
        if (currentNPC != null)
            currentNPC.GetComponent<NPCSpeech>()?.StopSpeech();

        currentNPC = null;
        currentText = "";
        isAnswered = false;
    }

    void OnGUI()
    {
        if (currentNPC == null) return;

        textStyle = new GUIStyle(GUI.skin.label);
        textStyle.fontSize = 20;
        textStyle.wordWrap = true;
        textStyle.normal.textColor = Color.white;

        titleStyle = new GUIStyle(textStyle);
        titleStyle.fontSize = 23;
        titleStyle.fontStyle = FontStyle.Bold;

        buttonStyle = new GUIStyle(GUI.skin.button);
        buttonStyle.fontSize = 18;

        float width = Mathf.Min(600f, Screen.width - 30f);
        float height = 240f;

        Rect panel = new Rect(
            (Screen.width - width) / 2,
            Screen.height - height - 20,
            width,
            height
        );

        GUI.Box(panel, "");

        GUILayout.BeginArea(new Rect(
            panel.x + 20,
            panel.y + 15,
            panel.width - 40,
            panel.height - 25
        ));

        GUILayout.Label(currentNPC.npcName, titleStyle);
        GUILayout.Space(10);
        GUILayout.Label(currentText, textStyle);
        GUILayout.Space(15);

        if (isWaiting)
        {
            GUILayout.Label("AI 응답 생성 중...", textStyle);
        }
        else if (!isAnswered)
        {
            for (int i = 0;
                 i < currentNPC.choices.Length; i++)
            {
                if (GUILayout.Button(
                    currentNPC.choices[i],
                    buttonStyle,
                    GUILayout.Height(35)))
                {
                    if (currentNPC.gameObject.name == "NPC_Teacher")
                    {
                        RequestAI(i);
                        break;
                    }

                    if (i < currentNPC.responses.Length)
                    {
                        currentText =
                            currentNPC.responses[i];
                    }

                    currentNPC.GetComponent<NPCSpeech>()?.Speak(currentText);
                    isAnswered = true;
                    break;
                }
            }
        }
        else
        {
            if (GUILayout.Button(
                "대화 종료",
                buttonStyle,
                GUILayout.Height(35)))
            {
                EndDialogue();
            }
        }

        GUILayout.EndArea();
    }
}


