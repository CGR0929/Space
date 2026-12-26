using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 메인 메뉴: 게임 시작·종료, 설정/설명서 창 닫기(Esc·B).
/// </summary>
public class MainMenuManager : MonoBehaviour
{
    [Header("게임 씬 이름")]
    public string gameSceneName = "Stage1";

    [Header("패널 (Esc·B로 닫기)")]
    public GameObject settingsPanel;
    public ManualManager manualManager;

    private void Start()
    {
        Time.timeScale = 1f;
        CursorManager.SetVisible(true);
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
    }

    public void OnStartButton()
    {
        // 새 게임은 항상 오프닝 스토리부터
        GameManager.isRetry = false;
        SceneManager.LoadScene(gameSceneName);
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
