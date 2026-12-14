using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VirtualPhoneController : MonoBehaviour
{
    [Header("루트 패널")]
    [SerializeField] private GameObject phoneRootCanvas;
    [SerializeField] private GameObject homePanel;
    [SerializeField] private GameObject keypadPanel;
    [SerializeField] private GameObject callingPanel;

    [Header("키패드 UI")]
    [SerializeField] private TMP_Text dialedNumberText;
    [SerializeField] private Button callButton; // 117일 때만 활성화

    [Header("통화 연출 (연결음 3초 -> 안내 음성 + 자막)")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip ringtoneClip;
    [SerializeField] private AudioClip guideVoiceClip;
    [SerializeField] private TMP_Text callStatusOrSubtitleText;
    [TextArea][SerializeField] private string guideSubtitle = "학교폭력 신고센터 117입니다. 도움이 필요하면 언제든 말씀해 주세요.";

    private DialogueManager _dialogueService;
    private ScenarioCompletionController _scenario;
    private string _currentInput = "";
    private bool _isPhoneOpen = false;
    private bool _isCalling = false;
    private bool _hasRecorded117 = false;

    public bool IsCalling => _isCalling;

    private enum ScreenState
    {
        Home,
        Keypad,
        Calling
    }

    private void Start()
    {
        _dialogueService = FindFirstObjectByType<DialogueManager>();
        _scenario = FindFirstObjectByType<ScenarioCompletionController>();

        phoneRootCanvas.SetActive(false);
        ResetToHome();
    }

    private void Update()
    {
        if ((_dialogueService != null && _dialogueService.ScenarioEnded)
            || (_scenario != null && _scenario.IsEndConfirmationOpen))
            return;

        // 대화 중일 때는 휴대폰 토글 차단
        if (_dialogueService != null && _dialogueService.IsDialogueActive)
        {
            if (_isPhoneOpen) ClosePhone();
            return;
        }

        // 오른손 B 버튼 (OVRInput.RawButton.B)으로 왼손 휴대폰 토글
        if (OVRInput.GetDown(OVRInput.RawButton.B))
        {
            if (_isPhoneOpen) ClosePhone();
            else OpenPhone();
        }
    }

    public void OpenPhone()
    {
        _isPhoneOpen = true;
        phoneRootCanvas.SetActive(true);
        ResetToHome();
    }

    public void ClosePhone()
    {
        if (_isCalling)
        {
            StopAllCoroutines();
            if (audioSource != null) audioSource.Stop();
            _isCalling = false;
        }

        _isPhoneOpen = false;
        phoneRootCanvas.SetActive(false);
    }

    public void ResetToHome()
    {
        _currentInput = "";
        UpdateKeypadDisplay();

        SetScreen(ScreenState.Home);
    }

    // 홈 화면 -> 활성화된 [전화] 앱 버튼 OnClick에 연결
    public void OnClickOpenPhoneApp()
    {
        
        SetScreen(ScreenState.Keypad);

        _currentInput = "";
        UpdateKeypadDisplay();
        SetScreen(ScreenState.Keypad);
    }

    // 키패드 숫자 버튼(0~9) OnClick에 연결 (인스펙터에서 string 인자 전달)
    public void OnClickDigit(string digit)
    {
        if (_currentInput.Length >= 8) return;
        _currentInput += digit;
        UpdateKeypadDisplay();
    }

    // 키패드 지우기 버튼 OnClick에 연결
    public void OnClickBackspace()
    {
        if (_currentInput.Length > 0)
        {
            _currentInput = _currentInput.Substring(0, _currentInput.Length - 1);
            UpdateKeypadDisplay();
        }
    }

    private void UpdateKeypadDisplay()
    {
        dialedNumberText.text = _currentInput;
        // 정확히 "117"일 때만 통화 버튼 활성화, 그 외에는 클릭 불가
        callButton.interactable = (_currentInput == "117");
    }

    // 키패드 [통화] 버튼 OnClick에 연결
    public void OnClickCall()
    {
        if (_currentInput != "117" || _isCalling) return;
        StartCoroutine(Call117Sequence());
    }
    private void SetScreen(ScreenState state)
    {
        homePanel.SetActive(state == ScreenState.Home);
        keypadPanel.SetActive(state == ScreenState.Keypad);
        callingPanel.SetActive(state == ScreenState.Calling);
    }

    private IEnumerator Call117Sequence()
    {
        _isCalling = true;
        SetScreen(ScreenState.Calling);

        // 1. 연결음 3초 재생
        callStatusOrSubtitleText.text = "117 연결 중...";
        if (audioSource != null && ringtoneClip != null)
        {
            audioSource.clip = ringtoneClip;
            audioSource.loop = true;
            audioSource.Play();
        }

        yield return new WaitForSeconds(3.0f);

        if (audioSource != null)
        {
            audioSource.Stop();
            audioSource.loop = false;
        }

        // 2. 안내 음성 + 자막 출력 및 행동 기록
        callStatusOrSubtitleText.text = guideSubtitle;
        if (audioSource != null && guideVoiceClip != null)
        {
            audioSource.PlayOneShot(guideVoiceClip);
        }

        float waitDuration = (guideVoiceClip != null) ? guideVoiceClip.length : 4.0f;
        yield return new WaitForSeconds(waitDuration);

        if (!_hasRecorded117)
        {
            _hasRecorded117 = true;
            ActionRecordManager.Instance?.RecordAction(PlayerActionType.Called117, "117 전화 상담 연결 완료");
            Debug.Log("[행동 기록] Called117 완료");
        }

        _isCalling = false;
        ClosePhone();
    }
}