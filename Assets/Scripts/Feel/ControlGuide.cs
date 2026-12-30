using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 첫 판에만 나오는 조작 안내. 게임을 멈추지 않고, 기체를 직접 움직여 볼 때까지 적이 기다린다.
/// 터치와 키보드에서 한 번씩만 나온다. (Resources/ControlGuide 프리팹)
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class ControlGuide : MonoBehaviour
{
    public Image picture;
    public Sprite keyboard, touch;
    [Tooltip("읽을 수 있게 적어도 이만큼은 보임 (초)")]
    public float minTime = 3f;
    [Tooltip("움직이지 않아도 이만큼 지나면 사라짐 (초)")]
    public float maxTime = 9f;
    [Tooltip("이만큼 움직여 보면 사라짐 (월드 단위)")]
    public float practice = 3f;

    /// <summary>안내가 떠 있는지 (적이 나오지 않고 기다림)</summary>
    public static bool IsShowing { get; private set; }
    /// <summary>자동 테스트에서 끔</summary>
    public static bool Enabled { get; set; } = true;

    private const float FadeTime = 0.3f;

    private CanvasGroup group;
    private Transform ship;
    private Vector3 last;
    private float time, moved, leaving;

    private static string Key(bool touch) => touch ? "GuideTouch" : "GuideKeys";

    /// <summary>이 조작으로 처음 하는 판이면 안내를 띄움</summary>
    public static void ShowOnce(Transform ship)
    {
        bool touch = TouchControls.Active;
        if (!Enabled || IsShowing || ship == null || PlayerPrefs.GetInt(Key(touch), 0) > 0) return;
        ControlGuide prefab = Resources.Load<ControlGuide>("ControlGuide");
        if (prefab == null) return;
        ControlGuide guide = Instantiate(prefab);
        guide.ship = ship;
        guide.last = ship.position;
        guide.picture.sprite = touch ? guide.touch : guide.keyboard;
        IsShowing = true;
        PlayerPrefs.SetInt(Key(touch), 1);
        PlayerPrefs.Save();
    }

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        time += dt;
        if (ship == null) time = maxTime;
        else
        {
            moved += Vector2.Distance(ship.position, last);
            last = ship.position;
        }

        if (leaving <= 0f && (time >= maxTime || time >= minTime && moved >= practice)) leaving = dt;
        else if (leaving > 0f) leaving += dt;

        group.alpha = PauseManager.IsPaused ? 0f : leaving > 0f ? 1f - leaving / FadeTime : Mathf.Clamp01(time / FadeTime);
        picture.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, Ease.OutCubic(Mathf.Clamp01(time / FadeTime)));
        if (leaving >= FadeTime) Destroy(gameObject);
    }

    private void OnDestroy() => IsShowing = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        IsShowing = false;
        Enabled = true;
    }
}
