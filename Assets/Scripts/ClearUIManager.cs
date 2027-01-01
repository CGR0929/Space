using System.Collections;
using UnityEngine;

/// <summary>
/// 게임 클리어 화면을 페이드 인으로 보여주고, 메인 메뉴 이동을 처리한다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class ClearUIManager : MonoBehaviour
{
    [Header("클리어 UI")]
    public GameObject clearPanel;
    [Tooltip("페이드 효과용 캔버스 그룹 (비워두면 자동 할당)")]
    public CanvasGroup canvasGroup;
    public float fadeDuration = 1f;

    public static bool IsShowing { get; private set; }

    private void Start()
    {
        IsShowing = false;
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (clearPanel != null) clearPanel.SetActive(false);
        if (canvasGroup != null) canvasGroup.alpha = 0f;
    }

    private void OnDestroy()
    {
        IsShowing = false;
    }

    public void ShowClear()
    {
        if (IsShowing) return;
        IsShowing = true;
        if (!Practice.Active && !Endless.Active)
        {
            Career.Raise(CareerStat.BestClear, (int)Difficulty.Current + 1);
            if (ScoreKeeper.Grade.Index == 0) Career.Add(CareerStat.PerfectClears);
        }

        if (clearPanel != null) clearPanel.SetActive(true);
        Time.timeScale = 0f;
        CursorManager.SetVisible(true);
        BGMManager.Instance?.PlayBGM(BGMType.Result);
        Narrator.Say("victory", interrupt: true);

        if (canvasGroup != null) StartCoroutine(FadeIn());
    }

    public void GoToMainMenu()
    {
        GameManager.isRetry = false;
        CursorManager.SetVisible(true);
        ScreenFader.LoadScene("MainMenu");
    }

    private IEnumerator FadeIn()
    {
        float elapsed = 0f;
        canvasGroup.alpha = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            canvasGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;
    }
}
