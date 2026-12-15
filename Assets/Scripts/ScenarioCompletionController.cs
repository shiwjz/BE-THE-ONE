using TMPro;
using UnityEngine;

public class ScenarioCompletionController : MonoBehaviour
{
    [SerializeField] private StartMenuController startMenu;
    [SerializeField] private DialogueManager dialogueManager;
    [SerializeField] private VictimTrustManager victimTrust;
    [SerializeField] private EndingCutsceneController endingCutscene;
    [SerializeField] private AudioClip timeoutBell;

    [SerializeField] private Canvas resultCanvas;
    [SerializeField] private TMP_Text resultTitle;
    [SerializeField] private TMP_Text resultPlayTime;
    [SerializeField] private TMP_Text resultText;
    [SerializeField] private Transform viewer;
    [SerializeField] private Canvas endConfirmationCanvas;

    private float startTime;
    private int previousTrust;
    private bool started;
    private bool ended;
    private bool showingResult;
    public bool IsEndConfirmationOpen =>
        endConfirmationCanvas != null && endConfirmationCanvas.gameObject.activeSelf;

    public void BeginScenario()
    {
        if (started)
            return;

        startMenu.StartGame();
        if (startMenu.startCanvas != null && startMenu.startCanvas.activeSelf)
            return;

        startTime = Time.realtimeSinceStartup;
        previousTrust = victimTrust.TrustScore;
        started = true;
    }

    private void Update()
{
    if (!started || ended || ActionRecordManager.Instance == null)
        return;

    if (ActionRecordManager.Instance.RequestedAdultHelp)
    {
        EndScenario();
    }
    else
    {
        HandleEndConfirmation();
    }
}

    private void HandleEndConfirmation()
    {
        if (endConfirmationCanvas == null)
            return;

        if (dialogueManager.IsDialogueActive)
        {
            if (IsEndConfirmationOpen)
                endConfirmationCanvas.gameObject.SetActive(false);
            return;
        }

        if (OVRInput.GetDown(OVRInput.RawButton.X))
        {
            if (IsEndConfirmationOpen)
            {
                endConfirmationCanvas.gameObject.SetActive(false);
                return;
            }

            var phone = FindFirstObjectByType<VirtualPhoneController>();
            if (phone != null && phone.IsCalling)
                return;

            phone?.ClosePhone();
            PositionCanvas(endConfirmationCanvas);
            endConfirmationCanvas.gameObject.SetActive(true);
        }
        else if (IsEndConfirmationOpen && OVRInput.GetDown(OVRInput.RawButton.A))
        {
            EndScenario();
        }
    }

    public void EndScenario()
    {
        var actions = ActionRecordManager.Instance;
        if (!started || ended || actions == null)
            return;

        ended = true;
        if (IsEndConfirmationOpen)
            endConfirmationCanvas.gameObject.SetActive(false);

        startMenu.StopPlayTime();
        string code = actions.EvaluateEndingCode(victimTrust.TrustScore);
        string title = code switch
        {
            "A" => "엔딩 A · 공감과 신뢰",
            "B" => "엔딩 B · 안전한 도움 요청",
            _ => "엔딩 C · 도움 요청 없이 종료"
        };
        string feedback = actions.BuildResultFeedback();

        dialogueManager.CloseForScenarioEnd();
        FindFirstObjectByType<VirtualPhoneController>()?.ClosePhone();
        FindFirstObjectByType<MicWavRecorder>()?.CancelRecording();
        foreach (var control in startMenu.gameplayControls)
        {
            if (control != null)
                control.enabled = false;
        }

        if (endingCutscene != null)
            endingCutscene.PlayEnding(code, () => ShowResult(title, feedback));
        else
            ShowResult(title, feedback);
    }

    private void ShowResult(string title, string feedback)
    {
        resultTitle.text = title;
        resultPlayTime.text = "플레이 시간 " + startMenu.GetPlayTime();
        resultText.text = feedback;
        showingResult = true;
        PositionCanvas(resultCanvas);
        resultCanvas.gameObject.SetActive(true);
    }

    private void LateUpdate()
    {
        if (started && previousTrust != victimTrust.TrustScore)
        {
            int change = victimTrust.TrustScore - previousTrust;
            Debug.Log($"[신뢰도] 김민서: {previousTrust} → {victimTrust.TrustScore} (변화 {change:+0;-0;0}, 단계 {victimTrust.CurrentStage})");
            previousTrust = victimTrust.TrustScore;
        }

        if (showingResult)
            PositionCanvas(resultCanvas);
        else if (IsEndConfirmationOpen)
            PositionCanvas(endConfirmationCanvas);
    }

    private void PositionCanvas(Canvas canvas)
{
    if (viewer != null)
    {
        float distance = canvas == resultCanvas
            ? 0.3f
            : 1.5f;

        canvas.transform.SetPositionAndRotation(
            viewer.position + viewer.forward * distance,
            viewer.rotation
        );
    }
}

    [ContextMenu("Test Result A")]
private void TestResultA()
{
    if (!Application.isPlaying) return;

    endingCutscene.PlayEnding("A", () =>
        ShowResult(
            "엔딩 A · 공감과 신뢰",
            "테스트용 결과 피드백입니다."
        ));
}

[ContextMenu("Test Result B")]
private void TestResultB()
{
    if (!Application.isPlaying) return;

    endingCutscene.PlayEnding("B", () =>
        ShowResult(
            "엔딩 B · 안전한 도움 요청",
            "테스트용 결과 피드백입니다."
        ));
}

[ContextMenu("Test Result C")]
private void TestResultC()
{
    if (!Application.isPlaying) return;

    ShowResult(
        "엔딩 C · 도움 요청 없이 종료",
        "테스트용 결과 피드백입니다."
    );
}
}
