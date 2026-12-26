using System.Collections;
using UnityEngine;

/// <summary>
/// 스테이지 시작 시 ROUND 문구를 보여준 뒤 게임을 시작한다.
/// 문구는 왼쪽에서 미끄러져 들어와 잠시 머문 뒤 오른쪽으로 빠져나간다.
/// </summary>
public class RoundIntroManager : MonoBehaviour
{
    [Header("연출")]
    public CanvasGroup roundPanel;
    [Tooltip("들어오고 나가는 시간 (초)")]
    public float fadeDuration = 0.6f;
    [Tooltip("가운데에 머무는 시간 (초)")]
    public float showDuration = 1.2f;
    [Tooltip("미끄러지는 거리 (캔버스 단위)")]
    public float slideDistance = 500f;

    [Header("게임 시작 타이밍")]
    public bool freezeGameAtStart = true;

    public static bool IsPlaying { get; private set; }

    private void Start()
    {
        IsPlaying = true;
        StartCoroutine(StartSequence());
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    private IEnumerator StartSequence()
    {
        if (freezeGameAtStart) Time.timeScale = 0f;

        // 오프닝 스토리가 끝날 때까지 대기 (StoryIntroManager.Start가 먼저 돌 수 있도록 한 프레임 쉼)
        yield return null;
        while (StoryIntroManager.IsPlaying)
        {
            if (freezeGameAtStart) Time.timeScale = 0f;
            yield return null;
        }

        BGMManager.Instance?.PlayBGM(BGMType.InGame);

        if (roundPanel != null)
            yield return ShowRoundIntro();

        StartGame();
    }

    private IEnumerator ShowRoundIntro()
    {
        RectTransform rect = roundPanel.transform as RectTransform;
        Vector2 center = rect != null ? rect.anchoredPosition : Vector2.zero;
        Vector3 baseScale = roundPanel.transform.localScale;

        roundPanel.alpha = 0f;
        roundPanel.gameObject.SetActive(true);

        // 들어오기: 왼쪽에서 감속하며 도착
        yield return Tween.Run(fadeDuration, t =>
        {
            float e = Ease.OutCubic(t);
            roundPanel.alpha = e;
            if (rect != null) rect.anchoredPosition = center + Vector2.left * slideDistance * (1f - e);
            roundPanel.transform.localScale = baseScale * Mathf.Lerp(1.15f, 1f, e);
        }, unscaled: true);

        yield return new WaitForSecondsRealtime(showDuration);

        // 나가기: 오른쪽으로 가속하며 사라짐
        yield return Tween.Run(fadeDuration, t =>
        {
            float e = Ease.InCubic(t);
            roundPanel.alpha = 1f - e;
            if (rect != null) rect.anchoredPosition = center + Vector2.right * slideDistance * e;
        }, unscaled: true);

        roundPanel.gameObject.SetActive(false);
        if (rect != null) rect.anchoredPosition = center;
        roundPanel.transform.localScale = baseScale;
    }

    private void StartGame()
    {
        if (freezeGameAtStart) Time.timeScale = 1f;
        IsPlaying = false;
        CursorManager.SetVisible(false);
    }
}
