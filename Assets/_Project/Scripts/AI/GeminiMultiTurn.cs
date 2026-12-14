using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;

public partial class GeminiAPI
{
    private const int MaxTurns = 8;

    private readonly Dictionary<NpcRole, List<JObject>>
        history = new Dictionary<NpcRole, List<JObject>>();

    public void ClearHistory(NpcRole role)
    {
        history.Remove(role);
    }

    private string LoadKey()
    {
        try
        {
            string path = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "BE-THE-ONE", "gemini-key.txt");

            Debug.Log("[Gemini] 실제 검색 경로: " + path);
            Debug.Log("[Gemini] 파일 존재 여부: " + File.Exists(path));

            return File.Exists(path)
                ? File.ReadAllText(path).Trim()
                : null;
        }
        catch (Exception e)
        {
            Debug.LogError("[Gemini] 파일 읽기 오류: " + e.Message);
            return null;
        }
    }

    public IEnumerator SendTurn(
        NpcRole role,
        string systemPrompt,
        string text,
        byte[] wav,
        Action<NpcTurnResult> callback)
    {
        string key = LoadKey();

        Debug.Log("[Gemini] Force Failure: " + forceFailure);
        Debug.Log("[Gemini] Key Loaded: " + !string.IsNullOrEmpty(key));

        if (forceFailure)
        {
            Debug.LogError("[Gemini] 강제 실패 모드 활성화");
            callback(null);
            yield break;
        }

        if (string.IsNullOrEmpty(key))
        {
            Debug.LogError("[Gemini] API 키 읽기 실패");
            callback(null);
            yield break;
        }

        Debug.Log("[Gemini] API 요청 준비 완료");

        if (!history.ContainsKey(role))
            history[role] = new List<JObject>();

        var turns = history[role];
        var parts = new JArray();

        if (wav != null && wav.Length > 0)
        {
            parts.Add(new JObject
            {
                ["text"] = "플레이어 음성을 받아적고 대답해."
            });

            parts.Add(new JObject
            {
                ["inlineData"] = new JObject
                {
                    ["mimeType"] = "audio/wav",
                    ["data"] = Convert.ToBase64String(wav)
                }
            });
        }
        else
        {
            parts.Add(new JObject
            {
                ["text"] = text ?? ""
            });
        }

        var contents = new JArray();

        foreach (var turn in turns)
            contents.Add(turn.DeepClone());

        contents.Add(new JObject
        {
            ["role"] = "user",
            ["parts"] = parts
        });

        var body = new JObject
        {
            ["systemInstruction"] = new JObject
            {
                ["parts"] = new JArray(
                    new JObject { ["text"] = systemPrompt })
            },
            ["contents"] = contents,
            ["generationConfig"] = new JObject
            {
                ["responseMimeType"] = "application/json"
            }
        };

        const int maxRetries = 2;
        for (int attempt = 0; attempt <= maxRetries; attempt++)
        {
            using (var req = new UnityWebRequest(URL, "POST"))
            {
                req.uploadHandler = new UploadHandlerRaw(
                    Encoding.UTF8.GetBytes(
                        body.ToString(Formatting.None)));

                req.downloadHandler = new DownloadHandlerBuffer();

                req.SetRequestHeader(
                    "Content-Type", "application/json");
                req.SetRequestHeader("x-goog-api-key", key);
                req.timeout = 15;

                float start = Time.realtimeSinceStartup;
                yield return req.SendWebRequest();

                Debug.Log(
                    $"[Gemini] {role}: " +
                    $"{Time.realtimeSinceStartup - start:F1}s " +
                    $"HTTP {req.responseCode}");

                if (req.result != UnityWebRequest.Result.Success)
                {
                    if (req.responseCode == 503 && attempt < maxRetries)
                    {
                        float delay = Mathf.Pow(2f, attempt)
                            + UnityEngine.Random.Range(0f, 0.25f);
                        Debug.LogWarning($"[Gemini] HTTP 503 - Retry {attempt + 1}/{maxRetries} in {delay:F1}s");
                        yield return new WaitForSecondsRealtime(delay);
                        continue;
                    }

                    Debug.LogError("[Gemini] HTTP: " + req.responseCode);
                    Debug.LogError("[Gemini] Error: " + req.error);
                    Debug.LogError("[Gemini] Response: " + req.downloadHandler.text);

                    callback(null);
                    yield break;
                }
                NpcTurnResult result = null;

                try
                {
                    var response = JObject.Parse(
                        req.downloadHandler.text);

                    var responseParts = response
                        ["candidates"]?[0]?["content"]?["parts"];

                    var sb = new StringBuilder();

                    if (responseParts != null)
                    {
                        foreach (var part in responseParts)
                        {
                            if (part["thought"]?.Value<bool>() != true)
                                sb.Append((string)part["text"]);
                        }
                    }

                    result = JsonConvert
                        .DeserializeObject<NpcTurnResult>(
                            sb.ToString());
                }
                catch (Exception e)
                {
                    Debug.LogWarning(
                        "[Gemini] JSON parse failed: " + e.Message);
                }

                if (result == null ||
                    string.IsNullOrWhiteSpace(result.reply))
                {
                    callback(null);
                    yield break;
                }

                if (text != null)
                    result.transcript = text;

                result.labels = result.labels ?? new string[0];

                if (!string.IsNullOrWhiteSpace(result.transcript))
                {
                    turns.Add(new JObject
                    {
                        ["role"] = "user",
                        ["parts"] = new JArray(new JObject
                        {
                            ["text"] = result.transcript
                        })
                    });

                    turns.Add(new JObject
                    {
                        ["role"] = "model",
                        ["parts"] = new JArray(new JObject
                        {
                            ["text"] = result.reply
                        })
                    });

                    while (turns.Count > MaxTurns * 2)
                        turns.RemoveRange(0, 2);
                }

                Debug.Log("[Gemini] JSON SUCCESS");
                callback(result);
                yield break;
            }
        }
    }
}
