using UnityEngine;

public class NPCSpeech : MonoBehaviour
{
    private AudioSource audioSource;
    private AudioClip mumbleClip;

    private string speechText = "";
    private bool isSpeaking;
    private float stopTime;

    void Update()
    {
        if (isSpeaking && Time.time >= stopTime)
            StopSpeech();
    }

    void OnDisable()
    {
        if (audioSource != null)
            StopSpeech();
    }

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.loop = true;
        audioSource.minDistance = 1f;
        audioSource.maxDistance = 15f;
        audioSource.rolloffMode = AudioRolloffMode.Logarithmic;
        audioSource.volume = 0.25f;

        mumbleClip = CreateMumble();
    }

    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            StopSpeech();
            return;
        }

        speechText = text;
        stopTime = Time.time +
            Mathf.Max(0.3f, text.Length * 0.08f);
        isSpeaking = true;

        audioSource.Stop();
        audioSource.clip = mumbleClip;
        audioSource.pitch = Random.Range(0.85f, 1.15f);
        audioSource.Play();
    }

    public void StopSpeech()
    {
        isSpeaking = false;
        speechText = "";
        audioSource.Stop();
    }

    private AudioClip CreateMumble()
    {
        int sampleRate = 44100;
        int length = sampleRate * 2;
        float[] samples = new float[length];

        for (int i = 0; i < length; i++)
        {
            float t = (float)i / sampleRate;

            float frequency =
                140f + Mathf.Sin(t * 18f) * 35f;

            float envelope =
                Mathf.Pow(
                    Mathf.Max(0f, Mathf.Sin(t * 22f)), 2f);

            float fade = Mathf.Min(
                1f, Mathf.Min(t * 20f, (2f - t) * 20f));

            samples[i] =
                Mathf.Sin(2f * Mathf.PI * frequency * t)
                * envelope * fade * 0.35f;
        }

        AudioClip clip = AudioClip.Create(
            "NPC_Mumble", length, 1, sampleRate, false);

        clip.SetData(samples, 0);

        return clip;
    }
}


