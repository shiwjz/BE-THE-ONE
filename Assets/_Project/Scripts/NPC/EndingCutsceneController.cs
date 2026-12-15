using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class EndingCutsceneController : MonoBehaviour
{
    [Header("Ending UI")]
    public GameObject endingCanvas;
    public Image endingA;
    public Image endingB;

    [Header("Timing")]
    public float fadeDuration = 0.5f;
    public float displayDuration = 4f;

    private bool isPlaying = false;

    void Awake()
    {
        endingCanvas.SetActive(false);
    }

    public void PlayEnding(
        string endingCode, Action onFinished = null)
    {
        if (isPlaying)
            return;

        Image selectedImage = null;

        if (endingCode == "A")
            selectedImage = endingA;
        else if (endingCode == "B")
            selectedImage = endingB;

        // 엔딩 C는 일러스트 없이 결과 화면으로
        if (selectedImage == null)
        {
            onFinished?.Invoke();
            return;
        }

        StartCoroutine(
            PlaySequence(selectedImage, onFinished));
    }

    IEnumerator PlaySequence(
        Image selectedImage, Action onFinished)
    {
        isPlaying = true;

        endingA.gameObject.SetActive(false);
        endingB.gameObject.SetActive(false);

        SetAlpha(selectedImage, 0f);

        selectedImage.gameObject.SetActive(true);
endingCanvas.SetActive(true);

SetAlpha(selectedImage, 0f);

// 검은 화면 먼저 표시
yield return new WaitForSecondsRealtime(0.3f);

// 일러스트 등장
yield return Fade(selectedImage, 0f, 1f);

        // 일러스트 유지
        yield return new WaitForSecondsRealtime(
            displayDuration);

        // 일러스트 사라짐
        yield return Fade(selectedImage, 1f, 0f);

        endingCanvas.SetActive(false);
        isPlaying = false;

        Debug.Log("[Ending] 엔딩 연출 완료");

        onFinished?.Invoke();
    }

    IEnumerator Fade(Image image, float from, float to)
    {
        float elapsed = 0f;

        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;

            float t = Mathf.Clamp01(
                elapsed / fadeDuration);

            SetAlpha(image, Mathf.Lerp(from, to, t));

            yield return null;
        }

        SetAlpha(image, to);
    }

    void SetAlpha(Image image, float alpha)
    {
        Color color = image.color;
        color.a = alpha;
        image.color = color;
    }

    [ContextMenu("Test Ending A")]
    public void TestEndingA()
    {
        if (Application.isPlaying)
            PlayEnding("A");
    }

    [ContextMenu("Test Ending B")]
    public void TestEndingB()
    {
        if (Application.isPlaying)
            PlayEnding("B");
    }
}