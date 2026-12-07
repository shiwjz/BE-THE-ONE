using System;
using System.IO;
using System.Text;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public partial class GeminiAPI : MonoBehaviour
{
    private const string URL =
        "https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent";

    public bool forceFailure = false;

    [Serializable]
    public class Part
    {
        public string text;
        public bool thought;
    }

    [Serializable]
    public class Content
    {
        public Part[] parts;
    }

    [Serializable]
    public class RequestData
    {
        public Content[] contents;
    }

    [Serializable]
    public class Candidate
    {
        public Content content;
    }

    [Serializable]
    public class ResponseData
    {
        public Candidate[] candidates;
    }

    public IEnumerator GenerateResponse(
        string situation,
        Action<string> callback)
    {
        if (forceFailure)
        {
            Debug.LogWarning("Gemini: Forced failure test");
            callback(null);
            yield break;
        }

        string keyPath = Path.Combine(
            Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData),
            "BE-THE-ONE",
            "gemini-key.txt"
        );

        string apiKey = "";

        try
        {
            if (File.Exists(keyPath))
                apiKey = File.ReadAllText(keyPath).Trim();
        }
        catch
        {
            Debug.LogWarning("Gemini key read failed.");
        }

        if (string.IsNullOrEmpty(apiKey))
        {
            Debug.LogWarning("Gemini API key not found.");
            callback(null);
            yield break;
        }

        string prompt =
            "너는 학교 선생님 NPC야. " +
            "학생의 말을 이해하고 친절하게 조언해 줘. " +
            "한국어로 두 문장 이내로 답변해. " +
            "마크다운이나 특수기호는 사용하지 마. " +
            "학생의 상황: " + situation;

        RequestData data = new RequestData
        {
            contents = new Content[]
            {
                new Content
                {
                    parts = new Part[]
                    {
                        new Part { text = prompt }
                    }
                }
            }
        };

        string json = JsonUtility.ToJson(data);

        using (UnityWebRequest request =
            new UnityWebRequest(URL, "POST"))
        {
            request.uploadHandler =
                new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(json));

            request.downloadHandler =
                new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.SetRequestHeader(
                "x-goog-api-key", apiKey);

            request.timeout = 12;

            yield return request.SendWebRequest();

            if (request.result !=
                UnityWebRequest.Result.Success)
            {
                Debug.LogWarning(
                    "Gemini API Failed: " +
                    request.responseCode);

                callback(null);
                yield break;
            }

            string answer = null;

            try
            {
                ResponseData response =
                    JsonUtility.FromJson<ResponseData>(
                        request.downloadHandler.text);

                if (response?.candidates != null &&
                    response.candidates.Length > 0)
                {
                    Part[] parts =
                        response.candidates[0].content?.parts;

                    if (parts != null)
                    {
                        StringBuilder result =
                            new StringBuilder();

                        foreach (Part part in parts)
                        {
                            if (!part.thought &&
                                !string.IsNullOrWhiteSpace(part.text))
                            {
                                result.Append(part.text);
                            }
                        }

                        answer = result.ToString().Trim();
                    }
                }
            }
            catch
            {
                Debug.LogWarning("Gemini response parse failed.");
            }

            if (string.IsNullOrWhiteSpace(answer))
            {
                callback(null);
            }
            else
            {
                Debug.Log("Gemini API SUCCESS");
                callback(answer);
            }
        }
    }
}

