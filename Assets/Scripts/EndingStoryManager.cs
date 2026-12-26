using System.Collections;
using UnityEngine;

/// <summary>
/// 보스 처치 후 엔딩 스토리를 보여주고, 끝나면 클리어 화면으로 넘긴다.
/// BossGameManager가 StartEnding()을 호출한다.
/// </summary>
public class EndingStoryManager : StorySlideshow
{
    [Header("엔딩 BGM")]
    public AudioClip endingBGM;

    public static bool IsPlaying { get; private set; }

    private void Awake()
    {
        IsPlaying = false;
        if (panel != null) panel.gameObject.SetActive(false);
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    public void StartEnding()
    {
        if (IsPlaying) return;

        if (!HasContent)
        {
            GameLog.Warn("EndingStoryManager: 설정이 부족하여 엔딩을 생략하고 클리어 화면으로 갑니다.");
            FinishEnding();
            return;
        }

        gameObject.SetActive(true);
        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        IsPlaying = true;
        Time.timeScale = 0f;
        CursorManager.SetVisible(false);
        if (endingBGM != null) BGMManager.Instance?.PlayMusic(endingBGM);

        if (panel != null) panel.transform.SetAsLastSibling(); // 다른 UI보다 위에

        // 검은 배경은 클리어 화면 뒤에 그대로 두고, 엔딩 음악도 클리어 화면까지 이어서 재생
        yield return PlayFrames(hidePanelAtEnd: false);
        FinishEnding();
    }

    private void FinishEnding()
    {
        IsPlaying = false;

        if (BossGameManager.instance != null)
        {
            BossGameManager.instance.ShowClearUI();
            return;
        }

        ClearUIManager clearUI = FindAnyObjectByType<ClearUIManager>();
        if (clearUI != null) clearUI.ShowClear();
    }
}
