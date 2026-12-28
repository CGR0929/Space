using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 스토리 그림을 한 장씩 보여주는 공통 기능 (오프닝·엔딩).
/// 입력은 매 프레임 확인하므로 페이드 중에도 바로 반응한다.
///   Space·Enter·클릭·A : 다음 그림 (그림이 최소 시간 이상 보인 뒤)
///   Esc·Start          : 남은 그림 모두 건너뛰기
/// </summary>
public abstract class StorySlideshow : MonoBehaviour
{
    [Header("스토리 연출")]
    [Tooltip("스토리 동안 화면 전체를 덮는 배경 패널")]
    public CanvasGroup panel;
    [Tooltip("그림을 표시할 Image")]
    public Image image;
    [Tooltip("순서대로 보여줄 그림들")]
    public Sprite[] frames;
    public float fadeIn = 0.5f;
    public float fadeOut = 0.4f;
    [Tooltip("그림 한 장을 보여주는 시간 (초)")]
    public float hold = 1.5f;
    [Tooltip("그림마다 읽어 주는 내레이션 (Resources/Voice의 파일 이름). 말이 끝날 때까지 그림을 보여준다")]
    public string[] voiceLines;
    [Tooltip("넘기기 입력을 받기 전에 최소한 보여주는 시간 (초)")]
    public float minShowTime = 0.3f;
    public bool clickToAdvance = true;

    private bool running;
    private bool skipRequested;
    private bool advanceRequested;

    protected bool HasContent => panel != null && image != null && frames != null && frames.Length > 0;

    protected virtual void Update()
    {
        if (!running) return;

        if (GameInput.SkipPressed) skipRequested = true;
        else if (clickToAdvance && GameInput.AdvancePressed) advanceRequested = true;
    }

    /// <summary>패널을 깔고 그림을 순서대로 보여준다. hidePanelAtEnd가 false면 배경 패널은 남겨 둔다.
    /// fadePanelIn이 false면 배경 패널을 처음부터 덮어 둔다.</summary>
    protected IEnumerator PlayFrames(bool hidePanelAtEnd, bool fadePanelIn = true)
    {
        running = true;
        skipRequested = advanceRequested = false;

        SetImageAlpha(0f);
        panel.alpha = fadePanelIn ? 0f : 1f;
        panel.gameObject.SetActive(true);
        if (fadePanelIn) yield return Fade(a => panel.alpha = a, 0f, 1f, fadeIn);
        panel.alpha = 1f;

        for (int i = 0; i < frames.Length && !skipRequested; i++)
        {
            image.sprite = frames[i];
            advanceRequested = false;
            float voice = voiceLines != null && i < voiceLines.Length ? Narrator.Say(voiceLines[i], interrupt: true) : 0f;
            float holdTime = Mathf.Max(hold, voice - fadeIn + 0.3f);
            yield return Fade(SetImageAlpha, 0f, 1f, fadeIn);

            float shown = 0f;
            while (!skipRequested && shown < holdTime && !(advanceRequested && shown >= minShowTime))
            {
                shown += Time.unscaledDeltaTime;
                yield return null;
            }

            if (!skipRequested)
                yield return Fade(SetImageAlpha, image.color.a, 0f, fadeOut);
        }

        if (skipRequested) Narrator.Stop();
        // 건너뛴 경우에도 그림이 툭 끊기지 않도록 짧게 페이드 아웃
        if (image.color.a > 0f)
            yield return Fade(SetImageAlpha, image.color.a, 0f, 0.25f, ignoreSkip: true);

        if (hidePanelAtEnd)
        {
            yield return Fade(a => panel.alpha = a, 1f, 0f, fadeOut, ignoreSkip: true);
            panel.gameObject.SetActive(false);
        }

        running = false;
    }

    /// <summary>실제 시간 기준 페이드 (건너뛰기 입력이 들어오면 즉시 멈춤)</summary>
    private IEnumerator Fade(Action<float> apply, float from, float to, float duration, bool ignoreSkip = false)
    {
        float t = 0f;
        while (t < duration)
        {
            if (skipRequested && !ignoreSkip) yield break;
            apply(Mathf.Lerp(from, to, t / duration));
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        apply(to);
    }

    private void SetImageAlpha(float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }
}
