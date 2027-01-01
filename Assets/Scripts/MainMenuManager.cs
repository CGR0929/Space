using UnityEngine;

/// <summary>
/// 메인 메뉴: START를 누르면 모드(스토리·무한)를 고른다.
///   스토리: 난이도를 고르면 오프닝부터 시작
///   무한  : 난이도 없이 바로 시작. 순위표에 올릴 아이디가 아직 없으면 먼저 물어본다(건너뛸 수 있음)
/// RANKING은 온라인 순위표를 열고, PRACTICE는 라운드를 먼저 고르고 난이도를 고른다. 열린 창은 Esc·B로도 닫힌다.
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("게임 씬 이름")]
    public string gameSceneName = "Stage1";

    [Header("패널 (Esc·B로 닫기)")]
    public GameObject settingsPanel;
    public ManualManager manualManager;
    public GameObject modePanel;
    public GameObject difficultyPanel;
    public GameObject practicePanel;

    // 연습할 라운드 (0이면 처음부터 하는 보통 게임)
    private int practiceRound;

    private void Start()
    {
        Time.timeScale = 1f;
        Practice.End();
        Endless.End();
        CursorManager.SetVisible(true);
        Narrator.Stop();
        BGMManager.Instance?.PlayBGM(BGMType.MainMenu);
        // 지난 판에서 열린 메달이 남아 있으면 알림
        Medals.Check();
        RewardBanner.ShowMedals();

        if (manualManager == null) manualManager = FindAnyObjectByType<ManualManager>();
    }

    private void Update()
    {
        if (!GameInput.BackPressed || OverlayScreen.AnyOpen) return;

        if (manualManager != null && manualManager.IsOpen)
            manualManager.CloseManual();
        else if (settingsPanel != null && settingsPanel.activeSelf)
            settingsPanel.SetActive(false);
        else if (difficultyPanel != null && difficultyPanel.activeSelf)
            CloseDifficulty();
        else if (modePanel != null && modePanel.activeSelf)
            CloseMode();
        else
            ClosePractice();
    }

    /// <summary>START 버튼: 모드 선택 화면 열기</summary>
    public void OnStartButton()
    {
        if (modePanel != null) modePanel.SetActive(true);
        else ChooseStory();
    }

    public void CloseMode()
    {
        if (modePanel != null) modePanel.SetActive(false);
    }

    /// <summary>STORY 카드: 난이도 선택으로</summary>
    public void ChooseStory()
    {
        practiceRound = 0;
        OpenDifficulty();
    }

    /// <summary>ENDLESS 카드: (아이디가 없으면 먼저 정하고) 바로 시작</summary>
    public void ChooseEndless()
    {
        if (PlayerId.HasId || PlayerId.Skipped) StartEndless();
        else IdEntry.Open(canSkip: true, StartEndless);
    }

    private void StartEndless()
    {
        GameManager.isRetry = false;
        ScreenFader.LoadScene(Endless.Begin());
    }

    /// <summary>HANGAR 버튼: 기체·강화·메달 화면 열기</summary>
    public void OnHangarButton() => HangarScreen.Open();

    /// <summary>RANKING 버튼: 온라인 순위표 열기</summary>
    public void OnRankingButton() => RankingScreen.Open();

    /// <summary>PRACTICE 버튼: 라운드 선택 화면 열기</summary>
    public void OnPracticeButton()
    {
        if (practicePanel != null) practicePanel.SetActive(true);
    }

    /// <summary>연습할 라운드를 고름 (1~3, 4 = 보스). 이어서 난이도를 고른다</summary>
    public void ChoosePractice(int round)
    {
        practiceRound = round;
        OpenDifficulty();
    }

    public void ClosePractice()
    {
        if (practicePanel != null) practicePanel.SetActive(false);
    }

    private void OpenDifficulty()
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

        ScoreKeeper.BeginRun();
        if (practiceRound > 0)
        {
            // 연습은 오프닝 스토리 없이 바로
            GameManager.isRetry = true;
            ScreenFader.LoadScene(Practice.Begin(practiceRound));
            return;
        }

        // 새 게임은 항상 오프닝 스토리부터
        GameManager.isRetry = false;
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
