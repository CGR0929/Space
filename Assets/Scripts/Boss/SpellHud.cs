using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 스펠카드 표시: 이름이 가운데에서 나타나 오른쪽 위로 올라가고, 남은 시간과 보너스를 보여준다.
/// 중간 보스는 체력 막대도 함께 나온다. 짧은 알림 글(SPELL BREAK, EXTEND 등)도 여기서 띄운다.
/// (Resources/SpellHud 프리팹, 처음 쓸 때 만들어 씬과 함께 사라짐)
/// </summary>
public class SpellHud : MonoBehaviour
{
    [Header("스펠카드")]
    public CanvasGroup card;
    public RectTransform namePlate;
    public TMP_Text nameText;
    public TMP_Text timeText;
    public TMP_Text bonusText;
    [Header("체력 막대 (중간 보스)")]
    public CanvasGroup bar;
    [Tooltip("오른쪽 앵커를 옮겨서 길이를 바꿈")]
    public RectTransform barFill;
    [Header("알림")]
    public CanvasGroup message;
    public TMP_Text messageTitle;
    public TMP_Text messageSub;

    public Color timeColor = new Color(0.75f, 0.95f, 1f);
    public Color hurryColor = new Color(1f, 0.4f, 0.35f);
    public Color bonusColor = new Color(1f, 0.85f, 0.45f);
    public Color failedColor = new Color(0.72f, 0.76f, 0.86f);

    // 이만큼 남으면 숫자가 붉어지고 1초마다 소리
    private const float Hurry = 10f;

    private static SpellHud instance;

    private SpellCard current;
    private Func<float> health;
    private Vector2 plateHome;
    private float fill = 1f;
    private int lastSecond;
    // 화면에 써 둔 값: 달라졌을 때만 글자를 새로 만듦
    private int writtenSecond = -1, writtenBonus = -1;
    private float nextBonus;
    private bool showingMessage;
    private bool rushed;    // 다른 글자가 기다리고 있어 빨리 지나가야 하는지
    private readonly Queue<(string title, string sub, Color color)> messages = new Queue<(string, string, Color)>();

    private static SpellHud Instance
    {
        get
        {
            if (instance != null) return instance;
            SpellHud prefab = Resources.Load<SpellHud>("SpellHud");
            return instance = prefab != null ? Instantiate(prefab) : null;
        }
    }

    private void Awake()
    {
        plateHome = namePlate.anchoredPosition;
        card.alpha = bar.alpha = message.alpha = 0f;
    }

    public static void Show(SpellCard spell, Func<float> health)
    {
        SpellHud hud = Instance;
        if (hud == null) return;
        hud.current = spell;
        hud.health = health;
        hud.lastSecond = Mathf.CeilToInt(spell.TimeLeft);
        hud.fill = 0f;
        hud.writtenSecond = hud.writtenBonus = -1;
        hud.nextBonus = 0f;
        hud.nameText.text = spell.name;
        hud.StartCoroutine(hud.Introduce());
    }

    public static void Hide(SpellCard spell, bool broken, int bonus)
    {
        if (instance == null || instance.current != spell) return;
        instance.current = null;
        if (bonus > 0) Message("SPELL BREAK!", $"NO MISS BONUS  +{bonus}", new Color(1f, 0.85f, 0.35f));
        else if (broken) Message("SPELL BREAK!", "BONUS FAILED", new Color(0.7f, 0.85f, 1f));
        else Message("TIME OUT", "BONUS FAILED", new Color(1f, 0.5f, 0.45f));
        BGMManager.Instance?.PlaySFX(bonus > 0 ? ProceduralSfx.SpellBonus : ProceduralSfx.SpellStart, 0.55f);
    }

    /// <summary>플레이 화면 가운데에 잠깐 뜨는 알림 (여러 개면 차례로)</summary>
    public static void Message(string title, string sub, Color color)
    {
        SpellHud hud = Instance;
        if (hud == null) return;
        hud.messages.Enqueue((title, sub, color));
        if (!hud.showingMessage) hud.StartCoroutine(hud.ShowMessages());
    }

    /// <summary>알림 글이 다 사라질 때까지 기다림 (가운데에 큰 글자를 띄우기 전에). 기다리는 동안에는 알림이 더 빨리 지나감</summary>
    public static IEnumerator WaitMessages(float longest = 2f)
    {
        for (float t = 0f; t < longest && instance != null && instance.showingMessage; t += Time.deltaTime)
        {
            instance.rushed = true;
            yield return null;
        }
        if (instance != null) instance.rushed = false;
    }

    /// <summary>이름이 가운데에서 크게 나타났다가 제자리로 올라감</summary>
    private IEnumerator Introduce()
    {
        // 앞 스펠의 알림 글이 남아 있으면 겹치지 않게 사라질 때까지 잠깐 기다림
        for (float wait = 0.5f; showingMessage && wait > 0f; wait -= Time.deltaTime) yield return null;

        Vector2 from = plateHome + new Vector2(-170f, -330f);
        yield return Tween.Run(0.9f, t =>
        {
            float k = Ease.InOutSine(Mathf.Clamp01((t - 0.4f) / 0.6f));
            card.alpha = Mathf.Clamp01(t / 0.15f);
            namePlate.anchoredPosition = Vector2.Lerp(from, plateHome, k);
            namePlate.localScale = Vector3.one * Mathf.Lerp(1.55f + 0.6f * (1f - Ease.OutCubic(Mathf.Clamp01(t / 0.2f))), 1f, k);
        });
    }

    private IEnumerator ShowMessages()
    {
        showingMessage = true;
        Transform root = message.transform;
        while (messages.Count > 0)
        {
            var (title, sub, color) = messages.Dequeue();
            messageTitle.text = title;
            messageTitle.color = color;
            messageSub.text = sub;
            yield return Tween.Run(0.22f, t =>
            {
                message.alpha = t;
                root.localScale = Vector3.one * Mathf.LerpUnclamped(1.5f, 1f, Ease.OutBack(t));
            });
            for (float t = 0f; t < (rushed ? 0.6f : 0.95f); t += Time.deltaTime) yield return null;
            yield return Tween.Run(0.25f, t => message.alpha = 1f - t);
        }
        showingMessage = false;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        bool running = current != null;
        if (!running) Fade(card, 0f, dt * 5f);
        Fade(bar, running && health != null ? 1f : 0f, dt * 4f);
        if (!running) return;

        // 막대는 처음에 차오른 뒤 실제 체력을 따라감
        if (health != null)
        {
            float target = health();
            if (fill != target)
            {
                fill = Mathf.MoveTowards(fill, target, dt * 2.2f);
                barFill.anchorMax = new Vector2(fill, 1f);
            }
        }

        float left = current.TimeLeft;
        int second = Mathf.CeilToInt(left);
        bool hurry = left <= Hurry;
        if (second != writtenSecond)
        {
            writtenSecond = second;
            timeText.SetText("{0}", second);
            timeText.color = hurry ? hurryColor : timeColor;
        }
        if (hurry && second != lastSecond && second > 0) BGMManager.Instance?.PlaySFX(ProceduralSfx.Tick, 0.4f);
        lastSecond = second;

        // 줄어드는 보너스는 1초에 6번까지만 새로 씀 (놓쳤을 때는 바로)
        int bonus = current.Bonus;
        if (bonus == writtenBonus || (bonus > 0 && Time.time < nextBonus)) return;
        writtenBonus = bonus;
        nextBonus = Time.time + 0.16f;
        if (bonus > 0) bonusText.SetText("BONUS  {0}", bonus);
        else bonusText.text = "BONUS  FAILED";
        bonusText.color = bonus > 0 ? bonusColor : failedColor;
    }

    private static void Fade(CanvasGroup group, float target, float step)
    {
        if (group.alpha != target) group.alpha = Mathf.MoveTowards(group.alpha, target, step);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
