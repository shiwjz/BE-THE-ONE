
using UnityEngine;
using System.IO;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class MicWavRecorder : MonoBehaviour
{
    [Header("Mic Wav Recorder Settings")]
    [SerializeField] private int sampleRate = 16000;
    [SerializeField] private int maxRecordingSeconds = 10;
    [SerializeField] private string FileName = "recorded_audio.wav";

    [Header("Dialogue Connection")]
    [SerializeField] private GameObject micIconObject;
    [SerializeField] private Canvas dialogueCanvas;
    public DialogueManager dialogueManager;

    private AudioClip _recordingClip;
    private string _selectedMicDevice;
    private bool _isRecording = false;
    private float _recordingStartTime;

    private NpcRole _recordingRole;

    void Start()
    {
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(
            Permission.Microphone))
        {
            Permission.RequestUserPermission(
                Permission.Microphone);
        }
#endif

        if (dialogueManager == null)
        {
            dialogueManager =
                FindFirstObjectByType<DialogueManager>();
        }

        if (micIconObject != null)
        {
            micIconObject.SetActive(false);
            AttachMicIndicator();
        }
        LogAvailableMic();
    }

    private void AttachMicIndicator()
    {
        if (dialogueCanvas == null || !micIconObject.TryGetComponent<RectTransform>(out var rect))
            return;

        rect.SetParent(dialogueCanvas.transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(1f, 1f);
        rect.anchoredPosition3D = new Vector3(-18f, -12f, 0f);
        rect.sizeDelta = new Vector2(54f, 54f);
        rect.localScale = Vector3.one;

        if (micIconObject.TryGetComponent<UnityEngine.UI.Image>(out var image))
        {
            image.raycastTarget = false;
            image.preserveAspect = true;
        }
    }

    private void LogAvailableMic()
    {
        string[] devices = Microphone.devices;

        if (devices.Length == 0)
        {
            Debug.LogWarning(
                "No microphone devices found.");
            return;
        }

        foreach (var device in devices)
        {
            Debug.Log(
                "Found microphone device: " + device);
        }

        _selectedMicDevice = devices[0];
    }

    void Update()
    {
        // 왼손 검지 트리거 누르기
        if (OVRInput.GetDown(
            OVRInput.RawButton.LIndexTrigger))
        {
            StartRecording();
        }

        // 왼손 검지 트리거 놓기
        if (OVRInput.GetUp(
            OVRInput.RawButton.LIndexTrigger))
        {
            StopRecording();
        }

        if (_isRecording && (dialogueManager == null || !dialogueManager.TryGetVoiceRole(out var role)
            || role != _recordingRole))
        {
            CancelRecording();
            return;
        }

        // 최대 녹음 시간 제한
        if (_isRecording &&
            Time.realtimeSinceStartup -
            _recordingStartTime >= maxRecordingSeconds)
        {
            StopRecording();
        }
    }

    public void StartRecording()
    {
        if (_isRecording)
            return;

        // 대화 중인 NPC 확인
        if (dialogueManager == null ||
            !dialogueManager.TryGetVoiceRole(
                out _recordingRole))
        {
            Debug.Log(
                "음성 대화가 가능한 NPC가 없습니다.");
            return;
        }

#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(
            Permission.Microphone))
        {
            Permission.RequestUserPermission(
                Permission.Microphone);
            dialogueManager.UseChoicesAfterRecordingFailure(_recordingRole, "마이크 권한이 필요해요.");
            return;
        }
#endif

        if (Microphone.devices.Length == 0)
        {
            dialogueManager.UseChoicesAfterRecordingFailure(_recordingRole, "마이크가 연결되지 않았어요.");
            return;
        }

        if (string.IsNullOrEmpty(_selectedMicDevice))
        {
            _selectedMicDevice =
                Microphone.devices[0];
        }

        // 녹음 종료 시 샘플을 안전하게 가져오기 위해
        // 버퍼는 제한 시간보다 1초 길게 설정
        _recordingClip = Microphone.Start(
            _selectedMicDevice,
            false,
            maxRecordingSeconds + 1,
            sampleRate
        );

        if (_recordingClip == null)
        {
            dialogueManager.UseChoicesAfterRecordingFailure(_recordingRole, "녹음을 시작하지 못했어요.");
            return;
        }

        _recordingStartTime =
            Time.realtimeSinceStartup;

        _isRecording = true;

        if (micIconObject != null) micIconObject.SetActive(true);

        Debug.Log(
            "[MIC] 녹음 시작: " + _recordingRole);
    }

    public void StopRecording()
    {
        if (!_isRecording)
            return;

        _isRecording = false;

        if (micIconObject != null) micIconObject.SetActive(false);

        int recordedSamples =
            Microphone.GetPosition(
                _selectedMicDevice);

        Microphone.End(_selectedMicDevice);

        if (_recordingClip == null ||
            recordedSamples <= 0)
        {
            dialogueManager?.UseChoicesAfterRecordingFailure(_recordingRole, "녹음된 음성이 없어요.");
            return;
        }

        int frequency = _recordingClip.frequency;
        int channels = _recordingClip.channels;

        recordedSamples = Mathf.Min(
            recordedSamples,
            _recordingClip.samples,
            frequency * maxRecordingSeconds
        );

        float[] samples =
            new float[recordedSamples * channels];

        if (!_recordingClip.GetData(samples, 0))
        {
            dialogueManager?.UseChoicesAfterRecordingFailure(_recordingRole, "녹음한 음성을 읽지 못했어요.");
            return;
        }

        // 모노 음성으로 변환
        float[] monoSamples =
            new float[recordedSamples];

        for (int i = 0; i < recordedSamples; i++)
        {
            float sum = 0f;

            for (int ch = 0; ch < channels; ch++)
            {
                sum += samples[i * channels + ch];
            }

            monoSamples[i] = sum / channels;
        }

        // WAV 파일 변환
        byte[] wavBytes = ConvertSamplesToWav(
            monoSamples,
            1,
            frequency
        );

        // 기존 파일 저장 기능 유지
        string savePath = Path.Combine(
            Application.persistentDataPath,
            FileName
        );

        try
        {
            File.WriteAllBytes(savePath, wavBytes);

            Debug.Log(
                "[MIC] 녹음 저장 완료: " + savePath);
        }
        catch (System.Exception e)
        {
            Debug.LogWarning(
                "WAV 저장 실패: " + e.Message);
        }

        Debug.Log(
            "[MIC] Gemini 전송: " + _recordingRole);

        // 정헌이의 AI 대화 기능으로 전달
        if (dialogueManager != null)
        {
            dialogueManager.SendRecordedAudio(
                _recordingRole,
                wavBytes
            );
        }
    }

    private void OnDisable()
    {
        CancelRecording();
    }

    public void CancelRecording()
    {
        if (micIconObject != null) micIconObject.SetActive(false);
        if (_isRecording)
        {
            Microphone.End(_selectedMicDevice);
            _isRecording = false;
        }
    }

    // WAV 파일로 변환
    private byte[] ConvertSamplesToWav(
        float[] samples,
        int channels,
        int sampleRate)
    {
        int byteRate = sampleRate * channels * 2;
        int blockAlign = channels * 2;
        int subChunk2Size = samples.Length * 2;
        int chunkSize = 36 + subChunk2Size;

        using (var memoryStream =
            new MemoryStream())
        using (var writer =
            new BinaryWriter(memoryStream))
        {
            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("RIFF"));

            writer.Write(chunkSize);

            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("WAVE"));

            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("fmt "));

            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write((short)blockAlign);
            writer.Write((short)16);

            writer.Write(
                System.Text.Encoding.ASCII
                    .GetBytes("data"));

            writer.Write(subChunk2Size);

            foreach (var sample in samples)
            {
                short intSample = (short)(
                    Mathf.Clamp(sample, -1f, 1f)
                    * short.MaxValue);

                writer.Write(intSample);
            }

            return memoryStream.ToArray();
        }
    }
}
