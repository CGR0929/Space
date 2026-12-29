using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬을 옮길 때 화면을 검게 덮었다가 새 씬에서 다시 연다 (씬이 바뀌어도 유지됨).
/// 라운드 사이에는 플레이 영역만 덮어서 양옆 패널은 그대로 이어져 보인다.
/// </summary>
public class ScreenFader : MonoBehaviour
{
    private const float RevealTime = 0.45f;

    private static ScreenFader instance;

    /// <summary>전환 중인지 (메뉴 중복 입력·일시정지 막기)</summary>
    public static bool IsBusy => instance != null && instance.busy;

    private bool busy;
    private Image cover;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;

    /// <summary>화면을 덮고 → 씬 이동 → 다시 보여주기</summary>
    public static void LoadScene(string sceneName, bool playfieldOnly = false, float coverTime = 0.3f)
    {
        if (instance == null) Create();
        if (instance.busy) return;
        instance.StartCoroutine(instance.Transition(sceneName, playfieldOnly, coverTime));
    }

    /// <summary>씬은 그대로 두고 화면을 잠깐 덮은 사이에 whileDark를 실행한 뒤 연다. 다 덮였다가 열리기 시작하면 돌아온다</summary>
    public static IEnumerator Cover(System.Action whileDark, bool playfieldOnly = false, float coverTime = 0.25f)
    {
        if (instance == null) Create();
        while (instance.busy) yield return null;
        instance.busy = true;
        instance.cover.gameObject.SetActive(true);
        yield return instance.Fade(0f, 1f, coverTime, playfieldOnly);
        whileDark?.Invoke();
        yield return null;
        instance.busy = false;
        instance.StartCoroutine(instance.Reveal(playfieldOnly));
    }

    private IEnumerator Reveal(bool playfieldOnly)
    {
        yield return Fade(1f, 0f, RevealTime, playfieldOnly);
        if (!busy) cover.gameObject.SetActive(false);
    }

    private static void Create()
    {
        var go = new GameObject("ScreenFader", typeof(Canvas), typeof(GraphicRaycaster), typeof(ScreenFader));
        DontDestroyOnLoad(go);
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        instance = go.GetComponent<ScreenFader>();
        instance.cover = new GameObject("Cover", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        instance.cover.transform.SetParent(go.transform, false);
        instance.cover.gameObject.SetActive(false);
    }

    private IEnumerator Transition(string sceneName, bool playfieldOnly, float coverTime)
    {
        busy = true;
        cover.gameObject.SetActive(true);
        yield return Fade(0f, 1f, coverTime, playfieldOnly);

        Time.timeScale = 1f;
        SceneManager.LoadScene(sceneName);
        // 새 씬의 Start가 모두 끝나 화면이 준비될 때까지 덮어 둠
        yield return null;
        yield return null;

        busy = false;
        yield return Reveal(playfieldOnly);
    }

    private IEnumerator Fade(float from, float to, float duration, bool playfieldOnly)
    {
        for (float t = 0f; t < duration; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) // 로딩으로 끊긴 프레임은 짧게 셈
        {
            if (to < from && busy) yield break; // 여는 중에 새 전환이 시작되면 넘겨줌
            Apply(Mathf.Lerp(from, to, t / duration), playfieldOnly);
            yield return null;
        }
        Apply(to, playfieldOnly);
    }

    private void Apply(float alpha, bool playfieldOnly)
    {
        Rect area = playfieldOnly ? Playfield.Viewport : new Rect(0f, 0f, 1f, 1f);
        RectTransform rect = cover.rectTransform;
        rect.anchorMin = area.min;
        rect.anchorMax = area.max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        cover.color = new Color(0f, 0f, 0f, alpha);
    }
}
