using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 화면 위에서 내려오는 알림: 판이 끝나고 받은 크레딧과 새로 열린 메달을 하나씩 보여 준다.
/// 가로 화면의 메뉴에서는 오른쪽 위, 결과 화면에서는 제목을 가리지 않게 왼쪽 아래, 세로 화면(폰)에서는 위쪽 가운데에 뜬다.
/// 게임이 멈춰 있어도 움직인다.
/// </summary>
public class RewardBanner : MonoBehaviour
{
    public RectTransform panel;
    public CanvasGroup group;
    public Image icon;
    public TMP_Text title, detail;

    private struct Entry
    {
        public Sprite sprite;
        public string title, detail;
        public Color color;
        /// <summary>0보다 크면 제목의 숫자가 0부터 이 수까지 올라감</summary>
        public int count;
    }

    private static RewardBanner instance;
    private static readonly Queue<Entry> queue = new Queue<Entry>();

    private const float SlideTime = 0.25f, HoldTime = 2.3f, CreditsHoldTime = 3.4f;
    private static readonly Color Gold = new Color(1f, 0.83f, 0.35f), Cyan = new Color(0.55f, 0.9f, 1f);

    private bool running;
    /// <summary>가로 결과 화면: GAME OVER·CLEAR 글자를 가리지 않게 왼쪽 아래에서 올라옴</summary>
    private bool low;

    /// <summary>지금 보여 주고 있거나 기다리는 알림이 있는지 (테스트용)</summary>
    public static bool Busy => queue.Count > 0 || instance != null && instance.running;
    /// <summary>지금 화면에 적힌 제목 (테스트용)</summary>
    public static string ShownTitle => instance != null && instance.running ? instance.title.text : "";

    /// <summary>받은 크레딧을 알리고, 이어서 새로 열린 메달을 알림</summary>
    public static void Show(RunReward.Result reward)
    {
        if (reward.Total > 0)
        {
            var parts = new List<string>();
            if (reward.coins > 0) parts.Add($"COINS {reward.coins}");
            if (reward.bonus > 0) parts.Add($"BONUS {reward.bonus}");
            if (reward.daily > 0) parts.Add($"<color=#8FE8FF>FIRST RUN TODAY {reward.daily}</color>");
            HangarArt art = HangarArt.Instance;
            Add(new Entry { sprite = art != null ? art.credit : null, title = "CREDITS  +{0}", detail = string.Join("   ", parts), color = Gold, count = reward.Total });
        }
        ShowMedals();
    }

    /// <summary>새로 열린 메달을 알림</summary>
    public static void ShowMedals()
    {
        HangarArt art = HangarArt.Instance;
        for (MedalSpec medal = Medals.NextFresh(); medal != null; medal = Medals.NextFresh())
        {
            Add(new Entry
            {
                sprite = art != null ? art.medals[1 + medal.Tier] : null, title = "MEDAL  " + medal.label,
                detail = $"{medal.how}   <color=#FFD35A>+{medal.reward}</color>", color = Cyan,
            });
        }
    }

    private static void Add(Entry entry)
    {
        queue.Enqueue(entry);
        if (instance == null)
        {
            RewardBanner prefab = Resources.Load<RewardBanner>("RewardBanner");
            if (prefab == null) return;
            instance = Instantiate(prefab);
            DontDestroyOnLoad(instance.gameObject);
        }
        if (!instance.running) instance.StartCoroutine(instance.Run());
    }

    private void Awake()
    {
        group.alpha = 0f;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        if (instance == this) instance = null;
    }

    /// <summary>다시 싸우러 들어가면 남은 알림은 접음 (메뉴에서는 이어서 보여 줌)</summary>
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (scene.name == "MainMenu") return;
        queue.Clear();
        StopAllCoroutines();
        running = false;
        group.alpha = 0f;
    }

    private void Place()
    {
        bool portrait = Playfield.IsPortrait;
        low = !portrait && SceneManager.GetActiveScene().name != "MainMenu";
        var scaler = GetComponent<CanvasScaler>();
        scaler.referenceResolution = portrait ? new Vector2(Playfield.PortraitWidth, Playfield.PortraitHeight) : new Vector2(2560f, 1440f);
        scaler.matchWidthOrHeight = portrait ? 0f : 1f;
        panel.anchorMin = panel.anchorMax = panel.pivot = portrait ? new Vector2(0.5f, 1f) : low ? Vector2.zero : new Vector2(1f, 1f);
        panel.localScale = Vector3.one * (portrait ? 1.45f : 0.88f);   // 가로: 격납고 제목을 가리지 않는 크기
    }

    private Vector2 Shown => Playfield.IsPortrait ? new Vector2(0f, -48f) : low ? new Vector2(40f, 26f) : new Vector2(-40f, -36f);
    private Vector2 Hidden => Shown + new Vector2(0f, (panel.sizeDelta.y * panel.localScale.y + 90f) * (low ? -1f : 1f));

    private IEnumerator Run()
    {
        running = true;
        while (queue.Count > 0)
        {
            // 화면이 바뀌는 동안에는 기다림
            while (ScreenFader.IsBusy) yield return null;
            if (queue.Count == 0) break;
            Entry entry = queue.Dequeue();
            Place();
            icon.enabled = entry.sprite != null;
            icon.sprite = entry.sprite;
            title.color = entry.color;
            detail.text = entry.detail;
            SetTitle(entry, 0f);
            BGMManager.Instance?.PlaySFX(entry.count > 0 ? ProceduralSfx.PowerUp : ProceduralSfx.SpellBonus, 0.45f);

            yield return Tween.Run(SlideTime, t =>
            {
                panel.anchoredPosition = Vector2.LerpUnclamped(Hidden, Shown, Ease.OutBack(t));
                group.alpha = Mathf.Clamp01(t * 2f);
            }, unscaled: true);
            if (entry.count > 0) yield return Tween.Run(0.7f, t => SetTitle(entry, Ease.OutCubic(t)), unscaled: true);
            SetTitle(entry, 1f);
            yield return new WaitForSecondsRealtime(entry.count > 0 ? CreditsHoldTime : HoldTime);
            yield return Tween.Run(0.2f, t =>
            {
                panel.anchoredPosition = Vector2.Lerp(Shown, Hidden, t);
                group.alpha = 1f - t;
            }, unscaled: true);
        }
        group.alpha = 0f;
        running = false;
    }

    private void SetTitle(Entry entry, float t)
    {
        if (entry.count > 0) title.SetText(entry.title, Mathf.Round(entry.count * t));
        else title.text = entry.title;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        queue.Clear();
    }
}
