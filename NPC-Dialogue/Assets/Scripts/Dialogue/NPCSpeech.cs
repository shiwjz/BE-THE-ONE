using UnityEngine;

public class NPCSpeech : MonoBehaviour
{
    private AudioSource audioSource;
    private AudioClip mumbleClip;

    private string speechText = "";
    private bool isSpeaking;

    void Awake()
    {
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 0.5f;
        audioSource.volume = 0.25f;

        mumbleClip = CreateMumble();
    }

    public void Speak(string text)
    {
        speechText = text;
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

    void OnGUI()
    {
        if (!isSpeaking || Camera.main == null)
            return;

        Vector3 position =
            Camera.main.WorldToScreenPoint(
                transform.position + Vector3.up * 1.5f);

        if (position.z <= 0)
            return;

        float width = Mathf.Min(280f, Screen.width - 20f);
        float height = 85f;

        float x = Mathf.Clamp(
            position.x - width / 2,
            10f, Screen.width - width - 10f);

        float y = Mathf.Clamp(
            Screen.height - position.y - height,
            10f, Mathf.Max(10f, Screen.height - height));

        Rect bubble = new Rect(x, y, width, height);

        Color previousColor = GUI.color;

        GUI.color = Color.white;
        GUI.DrawTexture(bubble, Texture2D.whiteTexture);

        GUIStyle style = new GUIStyle(GUI.skin.label);
        style.fontSize = 18;
        style.wordWrap = true;
        style.alignment = TextAnchor.MiddleCenter;
        style.normal.textColor = Color.black;
        style.padding = new RectOffset(10, 10, 8, 8);

        GUI.Label(bubble, speechText, style);

        GUI.color = previousColor;
    }
}
