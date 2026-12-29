using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 게임 오버 화면을 페이드 인으로 보여주고, 다시 시작·메인 메뉴 이동을 처리한다.
/// </summary>
public class GameOverManager : MonoBehaviour
{
    [Header("게임 오버 UI")]
    public GameObject gameOverPanel;
    public CanvasGroup canvasGroup;
    public float fadeDuration = 1.0f;
    [Tooltip("플레이어가 터지는 모습을 보여준 뒤 화면을 띄우기까지의 시간 (초, 실제 시간)")]
    public float showDelay = 0.8f;

    public static bool IsShowing { get; private set; }

    private void Start()
    {
        IsShowing = false;
        if (gameOverPanel != null) gameOverPanel.SetActive(false);
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    private void OnDestroy()
    {
        IsShowing = false;
    }

    public void ShowGameOver()
    {
        if (IsShowing) return;
        IsShowing = true;
        if (BGMManager.Instance != null) BGMManager.Instance.Dim = 0.4f;
        StartCoroutine(ShowRoutine());
    }

    private IEnumerator ShowRoutine()
    {
        if (showDelay > 0f)
            yield return new WaitForSecondsRealtime(showDelay);

        Time.timeScale = 0f;
        CursorManager.SetVisible(true);
        Narrator.Say("gameover", interrupt: true);

        if (gameOverPanel != null)
        {
            gameOverPanel.transform.SetAsLastSibling();
            gameOverPanel.SetActive(true);
        }

        if (canvasGroup == null) yield break;

        float time = 0f;
        while (time < fadeDuration)
        {
            time += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(time / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }

    /// <summary>다시 시작 (스토리는 건너뜀. 무한 모드는 처음부터)</summary>
    public void Retry()
    {
        GameManager.isRetry = true;
        if (Endless.Active) Endless.Begin();   // 무한 모드는 언제나 1웨이브, 0점부터
        else ScoreKeeper.RestoreCheckpoint();
        CursorManager.SetVisible(false);
        ScreenFader.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void GoToMainMenu()
    {
        GameManager.isRetry = false;
        CursorManager.SetVisible(true);
        ScreenFader.LoadScene("MainMenu");
    }
}
