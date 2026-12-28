using UnityEngine;

/// <summary>
/// 메인 메뉴: START를 누르면 난이도 선택 화면이 열리고, 난이도를 고르면 게임이 시작된다.
/// 설정·설명서·난이도 창은 Esc·B로도 닫힌다.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("게임 씬 이름")]
    public string gameSceneName = "Stage1";

    [Header("패널 (Esc·B로 닫기)")]
    public GameObject settingsPanel;
    public ManualManager manualManager;
    public GameObject difficultyPanel;

    private void Start()
    {
        Time.timeScale = 1f;
        CursorManager.SetVisible(true);
        Narrator.Stop();
        BGMManager.Instance?.PlayBGM(BGMType.MainMenu);

        if (manualManager == null) manualManager = FindAnyObjectByType<ManualManager>();
    }

    private void Update()
    {
        if (!GameInput.BackPressed) return;

        if (manualManager != null && manualManager.IsOpen)
            manualManager.CloseManual();
        else if (settingsPanel != null && settingsPanel.activeSelf)
            settingsPanel.SetActive(false);
        else
            CloseDifficulty();
    }

    /// <summary>START 버튼: 난이도 선택 화면 열기</summary>
    public void OnStartButton()
    {
        if (difficultyPanel != null) difficultyPanel.SetActive(true);
        else StartGame((int)Difficulty.Current);
    }

    /// <summary>난이도 선택 화면 닫기 (BACK 버튼, Esc·B)</summary>
    public void CloseDifficulty()
    {
        if (difficultyPanel != null) difficultyPanel.SetActive(false);
    }

    /// <summary>난이도 카드: 0 = EASY, 1 = NORMAL, 2 = HARD</summary>
    public void StartGame(int difficulty)
    {
        Difficulty.Current = (DifficultyLevel)Mathf.Clamp(difficulty, 0, 2);
        PlayerPrefs.Save();

        // 새 게임은 항상 오프닝 스토리부터
        GameManager.isRetry = false;
        ScoreKeeper.BeginRun();
        PlayerShooting.BeginRun();
        ScreenFader.LoadScene(gameSceneName);
    }

    public void OnQuitButton()
    {
        PlayerPrefs.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
