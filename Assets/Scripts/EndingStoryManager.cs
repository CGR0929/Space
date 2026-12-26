using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스 처치 후 엔딩 스토리(그림 여러 장)를 보여주고, 끝나면 클리어 화면으로 넘깁니다.
/// BossGameManager가 StartEnding()을 호출합니다.
/// </summary>
public class EndingStoryManager : MonoBehaviour
{
    [Header("🎬 엔딩 연출")]
    [Tooltip("엔딩 동안 화면 전체를 덮는 검은 배경 패널")]
    public CanvasGroup panel;
    [Tooltip("엔딩 그림을 표시할 Image")]
    public Image image;
    [Tooltip("순서대로 보여줄 엔딩 그림들")]
    public Sprite[] frames;
    public float fadeIn = 0.5f;
    public float fadeOut = 0.4f;
    [Tooltip("그림 한 장을 보여주는 시간 (초)")]
    public float hold = 1.5f;
    [Tooltip("클릭/키로 넘기기 전에 최소한 보여주는 시간 (초)")]
    public float minShowTime = 0.5f;
    public bool clickToAdvance = true;
    public KeyCode advanceKey = KeyCode.Space;
    public KeyCode skipKey = KeyCode.Escape;

    [Header("🎵 엔딩 BGM")]
    public AudioClip endingBGM;
    private AudioSource audioSource;

    public static bool IsPlaying { get; private set; }

    void Awake()
    {
        IsPlaying = false;

        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.loop = true;
        audioSource.playOnAwake = false;

        // 시작 시에는 꺼져 있어야 함 (BossGameManager가 켜줄 것임)
        if (panel != null) panel.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        // 씬이 바뀌면 상태 초기화 (발사/일시정지가 막힌 채로 남지 않도록)
        IsPlaying = false;
    }

    /// <summary>
    /// 외부(BossGameManager)에서 호출하여 엔딩 시작
    /// </summary>
    public void StartEnding()
    {
        if (IsPlaying) return;

        if (panel == null || image == null || frames == null || frames.Length == 0)
        {
            Debug.LogWarning("❌ EndingStoryManager: 설정이 부족하여 엔딩을 생략하고 바로 클리어 화면으로 갑니다.");
            FinishEnding();
            return;
        }

        gameObject.SetActive(true);
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        IsPlaying = true;
        Debug.Log("🎬 엔딩 스토리 시작!");

        // 게임 정지 (연출 동안)
        Time.timeScale = 0f;

        // 커서 숨김 (엔딩 감상)
        CursorManager.Instance?.SetCursorVisible(false);

        // 🎵 엔딩 BGM 재생
        if (endingBGM != null)
        {
            // 기존 BGM 끄기
            if (BGMManager.Instance != null && BGMManager.Instance.bgmSource != null)
                BGMManager.Instance.bgmSource.Stop();

            audioSource.clip = endingBGM;
            audioSource.Play();
        }

        // 검은 배경을 먼저 깔고, 그 위에서 그림만 바꿔가며 보여줌
        // (그림 사이사이에 멈춘 게임 화면이 비치지 않도록)
        SetImageAlpha(0f);
        panel.alpha = 0f;
        panel.gameObject.SetActive(true);
        panel.transform.SetAsLastSibling(); // 다른 UI보다 위에 표시
        yield return Fade(a => panel.alpha = a, 0f, 1f, fadeIn);

        for (int i = 0; i < frames.Length; i++)
        {
            image.sprite = frames[i];
            yield return Fade(SetImageAlpha, 0f, 1f, fadeIn);

            // 대기 (클릭/키 입력으로 넘기기, ESC로 전체 건너뛰기)
            bool skipAll = false;
            float elapsed = 0f;
            while (elapsed < hold)
            {
                if (elapsed >= minShowTime)
                {
                    if (Input.GetKeyDown(skipKey)) { skipAll = true; break; }
                    if (clickToAdvance && (Input.GetKeyDown(advanceKey) || Input.GetMouseButtonDown(0))) break;
                }
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            yield return Fade(SetImageAlpha, 1f, 0f, fadeOut);
            if (skipAll) break;
        }

        // 엔딩 종료 처리 (검은 배경은 클리어 화면 뒤에 그대로 둠)
        FinishEnding();
    }

    void FinishEnding()
    {
        IsPlaying = false;

        // 엔딩 BGM은 클리어 화면에서도 계속 재생 (메인 메뉴로 가면 씬과 함께 정리됨)

        // 게임 클리어 화면 호출
        if (BossGameManager.instance != null)
        {
            BossGameManager.instance.ShowClearUI();
        }
        else
        {
            // 혹시 BossGameManager가 없으면 직접 찾아서 호출
            ClearUIManager clearUI = FindAnyObjectByType<ClearUIManager>();
            if (clearUI != null) clearUI.ShowClear();
        }

        Debug.Log("🎬 엔딩 스토리 종료 -> 클리어 화면 전환");
    }

    void SetImageAlpha(float alpha)
    {
        Color c = image.color;
        c.a = alpha;
        image.color = c;
    }

    /// <summary>
    /// Time.timeScale이 0이어도 동작하는 페이드 (unscaledDeltaTime 사용)
    /// </summary>
    IEnumerator Fade(System.Action<float> apply, float from, float to, float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            apply(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        apply(to);
    }
}
