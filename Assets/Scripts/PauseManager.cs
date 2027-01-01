using UnityEngine;

/// <summary>
/// 일시정지 메뉴 (Esc·Start). 일시정지 중 Esc·B는 한 단계 뒤로 (설명서 → 설정 → 일시정지 → 게임 재개).
/// 스토리·라운드 인트로·게임오버·보스 처치 후에는 일시정지하지 않는다.
/// </summary>
public class PauseManager : MonoBehaviour
{
    [Header("UI 연결")]
    public GameObject pausePanel;
    public GameObject settingsPanel;

    public static bool IsPaused { get; private set; }

    private ManualManager manualManager;
    private bool portrait;

    private void Start()
    {
        IsPaused = false;
        manualManager = FindAnyObjectByType<ManualManager>();
        portrait = Playfield.IsPortrait;
        Playfield.LayoutChanged += OnLayoutChanged;
    }

    private void OnDestroy()
    {
        IsPaused = false;
        Playfield.LayoutChanged -= OnLayoutChanged;
    }

    /// <summary>폰을 돌리면 화면이 통째로 바뀌므로 잠깐 멈춤</summary>
    private void OnLayoutChanged()
    {
        if (portrait == Playfield.IsPortrait) return;
        portrait = Playfield.IsPortrait;
        AutoPause();
    }

    private static bool CanPause =>
        !GameFlow.InCutscene && !ScreenFader.IsBusy && AbilitySelect.Current == null &&
        !BossGameManager.IsBossDefeated && !GameOverManager.IsShowing && !ClearUIManager.IsShowing;

    private void Update()
    {
        if (pausePanel == null || settingsPanel == null) return;

        bool pausePressed = GameInput.PausePressed;
        bool backPressed = GameInput.BackPressed;

        if (!IsPaused)
        {
            if (pausePressed && CanPause) PauseGame();
            return;
        }

        if (!pausePressed && !backPressed || ScreenFader.IsBusy) return;

        if (settingsPanel.activeSelf)
        {
            if (manualManager != null && manualManager.IsOpen)
                manualManager.CloseManual();
            else
                CloseSettingsAndReturnToPause();
        }
        else
        {
            ResumeGame();
        }
    }

    /// <summary>게임 창이 포커스를 잃으면(Alt+Tab 등) 자동으로 일시정지</summary>
    private void OnApplicationFocus(bool hasFocus)
    {
#if !UNITY_EDITOR
        if (!hasFocus) AutoPause();
#endif
    }

    /// <summary>게임을 안 보고 있을 때의 일시정지 (지금 멈출 수 있는 때만)</summary>
    public void AutoPause()
    {
        if (!IsPaused && CanPause && pausePanel != null && settingsPanel != null) PauseGame();
    }

    public void PauseGame()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
        settingsPanel.SetActive(false);
        CursorManager.SetVisible(true);
    }

    public void ResumeGame()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);
        CursorManager.SetVisible(false);
    }

    /// <summary>일시정지 메뉴에서 설정창 열기 (게임은 계속 정지)</summary>
    public void OpenSettings()
    {
        pausePanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    /// <summary>설정창 닫기 (일시정지 메뉴가 없으면 게임 재개)</summary>
    public void CloseSettings()
    {
        settingsPanel.SetActive(false);
        if (!pausePanel.activeSelf) ResumeGame();
    }

    /// <summary>설정창 닫고 일시정지 메뉴로 복귀</summary>
    public void CloseSettingsAndReturnToPause()
    {
        settingsPanel.SetActive(false);
        pausePanel.SetActive(true);
    }

    public void QuitToMainMenu()
    {
        // 멈춘 화면 그대로 어두워진 뒤 메뉴로 (시간은 전환할 때 되돌림)
        GameManager.isRetry = false;
        ScoreKeeper.SaveBest();
        RankingService.SubmitRun();
        RewardBanner.Show(RunReward.Grant());
        CursorManager.SetVisible(true);
        ScreenFader.LoadScene("MainMenu");
    }
}
