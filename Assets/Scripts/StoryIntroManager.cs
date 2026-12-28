using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 스테이지 시작 시 오프닝 스토리를 보여준다. 다시 시작(Retry)으로 들어온 경우에는 건너뛴다.
/// </summary>
public class StoryIntroManager : StorySlideshow
{
    public bool freezeGameplay = true;

    [Header("스토리 BGM")]
    public AudioClip storyBGM;

    public static bool IsPlaying { get; private set; }

    private void Awake()
    {
        IsPlaying = false;
    }

    private void OnDestroy()
    {
        IsPlaying = false;
    }

    private void Start()
    {
        if (SceneManager.GetActiveScene().name == "MainMenu")
        {
            gameObject.SetActive(false);
            return;
        }

        if (GameManager.isRetry)
        {
            GameManager.isRetry = false;
            gameObject.SetActive(false);
            return;
        }

        if (!HasContent)
        {
            GameLog.Warn("StoryIntroManager: 패널·이미지·그림이 연결되지 않아 스토리를 건너뜁니다.");
            return;
        }

        StartCoroutine(Run());
    }

    private IEnumerator Run()
    {
        IsPlaying = true;

        if (storyBGM != null) BGMManager.Instance?.PlayMusic(storyBGM);
        else BGMManager.Instance?.StopBGM();

        if (freezeGameplay) Time.timeScale = 0f;
        CursorManager.SetVisible(false);

        yield return PlayFrames(hidePanelAtEnd: true, fadePanelIn: false);

        // 게임 BGM은 RoundIntroManager가 ROUND 문구와 함께 재생
        BGMManager.Instance?.StopBGM();
        IsPlaying = false;
        if (freezeGameplay) Time.timeScale = 1f;
    }
}
