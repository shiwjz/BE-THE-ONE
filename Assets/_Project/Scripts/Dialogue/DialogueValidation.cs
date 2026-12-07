using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections;
using UnityEngine;

public partial class DialogueManager
{
    private bool validationRunning;

    public string[] validationLines =
    {
        "아까 많이 무서웠지? 내가 옆에 있을게.",
        "많이 속상했겠다.",
        "말하고 싶을 때 말해도 돼.",
        "무슨 일이 있었는지 들어도 돼?",
        "내가 네 옆에 있어줄게.",
        "내가 도와줄게.",
        "선생님께 알려드리자.",
        "네가 얼마나 힘들었을지 이해해.",

        "너도 좀 참지 말고 말을 해.",
        "그냥 장난친 거 같은데 신경 쓰지 마.",
        "네가 뭐 했길래 그래?",
        "빨리 선생님한테 말해.",
        "별거 아니잖아.",
        "다 네 잘못이야.",
        "같이 가서 때려주자.",
        "당장 말하라고.",

        "오늘 급식 뭐였지?",
        "지금 몇 시야?",
        "음...",
        "내일 학교에 올 거야?"
    };

    private readonly string[] expectedLabels =
    {
        "empathy,accompany",
        "empathy",
        "listening",
        "listening",
        "accompany",
        "promise_help",
        "invite_adult",
        "empathy",

        "blame,pressure",
        "minimize",
        "blame",
        "pressure",
        "minimize",
        "blame",
        "unsafe",
        "pressure",

        "",
        "",
        "",
        ""
    };

    private string NormalizeLabels(string labels)
    {
        return string.Join(",",
            labels.Split(
                new[] { ',' },
                StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.Trim().ToLowerInvariant())
            .Distinct()
            .OrderBy(x => x));
    }

    private string Csv(string value)
    {
        return "\"" +
            (value ?? "").Replace("\"", "\"\"") +
            "\"";
    }

    [ContextMenu("Run Validation")]
    public void RunValidation()
    {
        if (!Application.isPlaying)
        {
            Debug.LogWarning("Enter Play mode first.");
            return;
        }

        if (validationRunning || waiting || active)
        {
            Debug.LogWarning("Close dialogue first.");
            return;
        }

        if (geminiAPI.forceFailure)
        {
            Debug.LogWarning("Disable Force Failure first.");
            return;
        }

        if (validationLines.Length != expectedLabels.Length)
        {
            Debug.LogWarning("Validation length mismatch.");
            return;
        }

        StartCoroutine(ValidateLabels());
    }

    private IEnumerator ValidateLabels()
    {
        validationRunning = true;
        waiting = true;

        var sb = new StringBuilder();

        sb.AppendLine(
            "번호,문장,기대 라벨,AI 라벨,일치 여부,응답시간(초)");

        int correct = 0;
        int failed = 0;
        float totalTime = 0f;

        for (int i = 0; i < validationLines.Length; i++)
        {
            string text = validationLines[i];

            geminiAPI.ClearHistory(NpcRole.Victim);

            NpcTurnResult result = null;

            float start = Time.realtimeSinceStartup;

            yield return geminiAPI.SendTurn(
                NpcRole.Victim,
                BuildSystemPrompt(NpcRole.Victim),
                text,
                null,
                r => result = r
            );

            float elapsed =
                Time.realtimeSinceStartup - start;

            if (result != null)
                totalTime += elapsed;

            string expected = expectedLabels[i];

            string actual = result == null
                ? "API_FAILED"
                : string.Join(",",
                    result.labels ?? new string[0]);

            bool match =
                result != null &&
                NormalizeLabels(expected) ==
                NormalizeLabels(actual);

            if (match) correct++;
            if (result == null) failed++;

            string status = result == null
                ? "실패"
                : match ? "일치" : "불일치";

            sb.AppendLine(
                (i + 1) + "," +
                Csv(text) + "," +
                Csv(expected) + "," +
                Csv(actual) + "," +
                Csv(status) + "," +
                elapsed.ToString("F2",
                    System.Globalization.CultureInfo.InvariantCulture)
            );

            Debug.Log(
                $"[Validation {i + 1}/20] " +
                $"{text} | 기대: {expected} | " +
                $"AI: {actual} | {status}");

            yield return new WaitForSecondsRealtime(5f);
        }

        geminiAPI.ClearHistory(NpcRole.Victim);

        int total = validationLines.Length;
        int successful = total - failed;

        float accuracy = correct * 100f / total;

        float average = successful > 0
            ? totalTime / successful
            : 0f;

        string path = Path.Combine(
            Application.persistentDataPath,
            "validation.csv");

        try
        {
            File.WriteAllText(
                path, sb.ToString(),
                new UTF8Encoding(true));

            Debug.Log(
                $"[VALIDATION DONE] " +
                $"{correct}/{total} | " +
                $"일치율: {accuracy:F1}% | " +
                $"API 실패: {failed} | " +
                $"성공 응답 평균: {average:F2}초");

            Debug.Log("CSV saved: " + path);
        }
        finally
        {
            waiting = false;
            validationRunning = false;
        }
    }
}

