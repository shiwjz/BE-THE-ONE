using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class VRDialogueUI : MonoBehaviour
{
        [SerializeField] private Canvas prefabCanvas;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text npcText;
    [SerializeField] private TMP_Text playerText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text prefabChoiceText;
    [SerializeField] private TMP_Text prefabGuideText;

    private Canvas canvas;
    [Header("NPC Dialogue Position")]
    public Transform viewer;
    public float sideOffset = 1.1f;
    public float heightOffset = 1.3f;

    private Transform currentNpc;
    private bool showInFrontOfViewer;
    private bool voiceInputAvailable;

    public void SetVoiceInputAvailable(bool available)
    {
        voiceInputAvailable = available;
    }

    private string GuideFor(string[] choices)
    {
        if (choices != null && choices.Length > 0)
            return "B: 선택지 이동 / A: 확정";
        return voiceInputAvailable
            ? "왼손 검지 트리거를 누른 채 말하고 놓으세요. / A: 대화 닫기"
            : "A: 확인";
    }


    public void ShowNpcLine(string name, string text)
    {
        Show(name, text, null, 0);
    }

    public void ShowPlayerLine(string text)
    {
        if (playerText != null)
            playerText.text = string.IsNullOrEmpty(text)
                ? "" : "나: " + text;
    }

    public void ShowStatus(string text)
    {
        if (statusText != null)
            statusText.text = text;
    }
    private Text titleText;
    private Text bodyText;
    private Text choiceText;
    private Text guideText;

    private Font font;

    private void Build()
    {
        font = Resources.Load<Font>("DialogueFonts/NotoSansCJKkr-Regular");

        if (font == null)
            font = Font.CreateDynamicFontFromOSFont(
            new string[] { "Malgun Gothic", "Noto Sans CJK KR", "Arial" },
            32
        );

        GameObject root = new GameObject(
            "VR_DialogueCanvas",
            typeof(RectTransform),
            typeof(Canvas)
        );

        canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;

        RectTransform rect = root.GetComponent<RectTransform>();

        rect.sizeDelta = new Vector2(760, 400);
        rect.localScale = Vector3.one * 0.002f;

        Image background = root.AddComponent<Image>();
        background.color = new Color(0.07f, 0.12f, 0.19f, 0.96f);

        titleText = CreateText(
            "Speaker", 30, 20, -10, 720, 60
        );

        titleText.color = new Color(0.55f, 0.85f, 1f);

        bodyText = CreateText(
            "Dialogue", 29, 20, -75, 720, 125
        );

        choiceText = CreateText(
            "Choices", 25, 20, -205, 720, 145
        );

        guideText = CreateText(
            "Guide", 19, 20, -355, 720, 40
        );

        guideText.color = Color.yellow;

        root.SetActive(false);
    }

    private Text CreateText(
        string name,
        int size,
        float x,
        float y,
        float width,
        float height)
    {
        GameObject obj = new GameObject(
            name,
            typeof(RectTransform),
            typeof(Text)
        );

        obj.transform.SetParent(canvas.transform, false);

        RectTransform rect = obj.GetComponent<RectTransform>();

        rect.anchorMin = new Vector2(0, 1);
        rect.anchorMax = new Vector2(0, 1);
        rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, y);
        rect.sizeDelta = new Vector2(width, height);

        Text text = obj.GetComponent<Text>();

        text.font = font;
        text.fontSize = size;
        text.color = Color.white;
        text.alignment = TextAnchor.UpperLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;

        return text;
    }

    public void Show(
        string speaker,
        string message,
        string[] choices,
        int selected)
    {
        if (prefabCanvas != null)
        {
            prefabCanvas.gameObject.SetActive(true);
            nameText.text = speaker;
            npcText.text = message;
            prefabChoiceText.text = "";
            prefabChoiceText.enabled = choices != null && choices.Length > 0;

            if (choices != null)
            {
                for (int i = 0; i < choices.Length; i++)
                {
                    prefabChoiceText.text +=
                        (i == selected ? "> " : "  ")
                        + choices[i] + "\n";
                }
            }

            if (prefabGuideText != null)
            {
                prefabGuideText.enabled = true;
                prefabGuideText.text = GuideFor(choices);
            }

            return;
        }

        if (canvas == null)
            Build();

        canvas.gameObject.SetActive(true);

        titleText.text = speaker;
        bodyText.text = message;
        choiceText.text = "";
        choiceText.enabled = choices != null && choices.Length > 0;

        if (choices != null)
        {
            for (int i = 0; i < choices.Length; i++)
            {
                choiceText.text +=
                    (i == selected ? "> " : "  ")
                    + choices[i] + "\n";
            }
        }

        guideText.text = GuideFor(choices);

        UpdatePosition();
    }

    void LateUpdate()
{
    if (prefabCanvas != null &&
        prefabCanvas.gameObject.activeInHierarchy)
    {
        UpdateNpcCanvasPosition();
    }
    else if (canvas != null &&
             canvas.gameObject.activeSelf)
    {
        UpdatePosition();
    }
}

    private void UpdatePosition()
    {
        Camera cam = Camera.main;

        if (cam == null || canvas == null)
            return;

        canvas.transform.position =
            cam.transform.position
            + cam.transform.forward * 2f;

        canvas.transform.rotation =
            cam.transform.rotation;
    }

    public void Hide()
    {
        if (prefabCanvas != null)
            prefabCanvas.gameObject.SetActive(false);

        ShowPlayerLine("");
        ShowStatus("");
        if (canvas != null)
            canvas.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (canvas != null)
            Destroy(canvas.gameObject);
    }

    public void SetTarget(Transform npc, bool inFrontOfViewer = false)
{
    currentNpc = npc;
    showInFrontOfViewer = inFrontOfViewer;
    UpdateNpcCanvasPosition();
}

private void UpdateNpcCanvasPosition()
{
    if (prefabCanvas == null || currentNpc == null)
        return;

    Transform uiTransform = prefabCanvas.transform;

    Transform cameraTransform = viewer != null ? viewer : Camera.main?.transform;

    if (showInFrontOfViewer && cameraTransform != null)
    {
        uiTransform.SetPositionAndRotation(
            cameraTransform.position + cameraTransform.forward * 1.5f,
            cameraTransform.rotation);
        return;
    }

    Vector3 right = currentNpc.right;
    right.y = 0f;
    right.Normalize();

    // NPC 옆에 대화창 배치
    uiTransform.position =
        currentNpc.position
        + right * sideOffset
        + Vector3.up * heightOffset;

    if (cameraTransform == null)
        return;

    // 대화창이 플레이어를 바라보게 회전
    Vector3 direction =
        uiTransform.position - cameraTransform.position;

    direction.y = 0f;

    if (direction.sqrMagnitude > 0.001f)
        uiTransform.rotation =
            Quaternion.LookRotation(direction);
}
}


