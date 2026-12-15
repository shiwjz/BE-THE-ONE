using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class StartMenuController : MonoBehaviour
{
    public GameObject startCanvas;
    public GameObject background;
    public GameObject howToPlayPanel;

    public WitnessSceneDirector witnessDirector;

    [Header("Gameplay Controls")]
    public Behaviour[] gameplayControls;

    private bool gameStarted = false;
    private float startTime;
private float endTime;
private bool gameEnded = false;

public void StopPlayTime()
{
    if (!gameStarted || gameEnded)
        return;

    endTime = Time.realtimeSinceStartup;
    gameEnded = true;
}

public string GetPlayTime()
{
    if (!gameStarted)
        return "00분 00초";

    float elapsed = gameEnded
        ? endTime - startTime
        : Time.realtimeSinceStartup - startTime;

    int minutes = Mathf.FloorToInt(elapsed / 60f);
    int seconds = Mathf.FloorToInt(elapsed % 60f);

    return $"{minutes:D2}분 {seconds:D2}초";
}


    void Awake()
    {
        SetGameplayControls(false);
    }

    void Start()
    {
        ShowMainMenu();
    }

    void SetGameplayControls(bool value)
    {
        foreach (Behaviour control in gameplayControls)
        {
            if (control != null)
                control.enabled = value;
        }
    }

    public void ShowHowToPlay()
    {
        background.SetActive(false);
        howToPlayPanel.SetActive(true);

        Debug.Log("[Menu] 조작 방법 열기");
    }

    public void ShowMainMenu()
    {
        howToPlayPanel.SetActive(false);
        background.SetActive(true);

        Debug.Log("[Menu] 시작 메뉴");
    }

    public void StartGame()
    {
        if (gameStarted)
            return;

        if (witnessDirector == null)
        {
            Debug.LogWarning("WitnessSceneDirector 연결 필요");
            return;
        }

        gameStarted = true;
        startTime = Time.realtimeSinceStartup;

        if (startCanvas != null)
            startCanvas.SetActive(false);

        witnessDirector.PlayScene();

        StartCoroutine(EnableGameplay());

        Debug.Log("[Game] 게임 시작");
    }

    IEnumerator EnableGameplay()
    {
        yield return null;

        SetGameplayControls(true);
    }

    public void ExitGame()
    {
        Debug.Log("[Game] 게임 종료");

#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
    public void RestartGame()
{
    Time.timeScale = 1f;

    SceneManager.LoadScene(
        SceneManager.GetActiveScene().name
    );
}
}