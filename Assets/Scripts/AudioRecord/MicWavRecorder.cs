using UnityEngine;
using System.IO;

#if UNITY_ANDROID
using UnityEngine.Android;
#endif

public class MicWavRecorder : MonoBehaviour
{
    [Header("Mic Wav Recorder Settings")]
    [SerializeField] private int sampleRate = 16000;
    [SerializeField] private int maxRecordingSeconds = 10; // seconds
    [SerializeField] private string FileName = "recorded_audio.wav";

    private AudioClip _recordingClip;
    private string _selectedMicDevice;
    private bool _isRecording = false;
    private float _recordingStartTime;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
#if UNITY_ANDROID
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }
#endif
        
        LogAvailableMic();
    }

    private void LogAvailableMic()
    {
        string[] devices = Microphone.devices;
        if (devices.Length == 0)
        {
            Debug.LogWarning("No microphone devices found.");
            return;
        }

        foreach (var device in devices)
        {
            Debug.Log("Found microphone device: " + device);
        }

        _selectedMicDevice = devices[0]; // Select the first available microphone
    }

    // Update is called once per frame
    void Update()
    {
        // 왼손 검지 트리거
        if(OVRInput.GetDown(OVRInput.RawButton.LIndexTrigger))
        {
            StartRecording();
        }
    }

    public void StartRecording()
    {
        if (_isRecording) return;
        if(string.IsNullOrEmpty(_selectedMicDevice) && Microphone.devices.Length > 0)
        {
            _selectedMicDevice = Microphone.devices[0];
        }

        _recordingClip = Microphone.Start(_selectedMicDevice, false, maxRecordingSeconds, sampleRate);
        _recordingStartTime = Time.time;
        _isRecording = true;
        Debug.Log("Mic Recording started...");
    }
    public void StopRecording()
    {
        if (!_isRecording) return;

        int recordedSamples = Microphone.GetPosition(_selectedMicDevice);
        Microphone.End(_selectedMicDevice);
        _isRecording = false;

        if(recordedSamples <= 0)
        {
            recordedSamples = sampleRate * maxRecordingSeconds;
        }

        float[] samples = new float[recordedSamples * _recordingClip.channels];
        _recordingClip.GetData(samples, 0);

        byte[] wavBytes = ConvertSamplesToWav(samples, _recordingClip.channels, sampleRate);
        string savePath = Path.Combine(Application.persistentDataPath, FileName);
        File.WriteAllBytes(savePath, wavBytes);
        Debug.Log("Mic Recording saved.");
    }

    // WAV 파일로 변환 후 저장
    private byte[] ConvertSamplesToWav(float[] samples, int channels, int sampleRate)
    {
        // WAV 파일 헤더 작성
        int byteRate = sampleRate * channels * 2; // 16-bit audio
        int blockAlign = channels * 2;
        int subChunk2Size = samples.Length * 2; // 16-bit audio
        int chunkSize = 36 + subChunk2Size;
        using (var memoryStream = new System.IO.MemoryStream())
        using (var writer = new System.IO.BinaryWriter(memoryStream))
        {
            // RIFF header
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(chunkSize);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVE"));
            // fmt subchunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("fmt "));
            writer.Write(16); // Subchunk1Size for PCM
            writer.Write((short)1); // AudioFormat PCM
            writer.Write((short)channels);
            writer.Write(sampleRate);
            writer.Write(byteRate);
            writer.Write((short)blockAlign);
            writer.Write((short)16); // BitsPerSample
            // data subchunk
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(subChunk2Size);
            // Write audio data
            foreach (var sample in samples)
            {
                short intSample = (short)(Mathf.Clamp(sample, -1f, 1f) * short.MaxValue);
                writer.Write(intSample);
            }
            return memoryStream.ToArray();
        }
    }
}
