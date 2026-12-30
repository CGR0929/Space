using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 레벨이 오르거나 보스를 잡았을 때 뜨는 능력 카드 선택 화면 (무한 모드).
/// 카드 아래에 지금까지 모은 무기와 능력, 계열 세트를 보여 주고, 횟수가 남았으면 카드를 다시 뽑을 수 있다.
/// Resources/AbilitySelect 프리팹을 그때그때 불러 쓰고, 다 고르면 지운다. 시간이 멈춘 동안에도 움직인다.
/// </summary>
public class AbilitySelect : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform title;
    public Image titleImage;
    public Sprite levelTitle, rewardTitle;
    public AbilityCardView[] cards;
    public Button reroll;
    public TMP_Text rerollText;
    [Tooltip("처음 몇 번만 보여 주는 도움말 (세트, 진화 차례로)")]
    public Image tip;
    public Sprite[] tips;
    [Tooltip("선택되지 않은 카드의 색")]
    public Color dimColor = new Color(0.45f, 0.45f, 0.52f, 1f);
    [Tooltip("싸우던 중에 갑자기 뜨므로, 누르고 있던 키로 골라지지 않게 입력을 받지 않는 시간 (초)")]
    public float inputLock = 0.45f;

    /// <summary>지금 열려 있는 선택 화면 (없으면 null)</summary>
    public static AbilitySelect Current { get; private set; }

    /// <summary>나온 카드들 (왼쪽부터)</summary>
    public IReadOnlyList<AbilityCard> Offered => offered;
    /// <summary>고를 수 있는 상태인지: 화면이 뜬 뒤 손을 한 번 뗐다가 새로 눌러야 함 (조종하던 손가락으로 골라지지 않게)</summary>
    public bool CanPick => offered != null && !done && Time.unscaledTime >= unlockTime && Time.unscaledTime >= releasedAt + 0.12f;
    /// <summary>보스를 잡은 보상인지</summary>
    public bool IsReward { get; private set; }

    // 도움말은 이 레벨까지만
    private const int TipLevels = 9;

    private Func<List<AbilityCard>> draw;
    private List<AbilityCard> offered;
    private float unlockTime, releasedAt;
    private bool armed;
    private int highlighted = 1, picked;
    private bool done;

    /// <summary>카드를 뽑아 보여 주고, 고른 카드를 take에 넘길 때까지 기다린다</summary>
    public static IEnumerator Choose(Func<List<AbilityCard>> draw, bool reward, Action<AbilityCard> take)
    {
        AbilitySelect screen = Instantiate(Resources.Load<AbilitySelect>("AbilitySelect"));
        yield return screen.Run(draw, reward, take);
        Destroy(screen.gameObject);
    }

    private void Awake()
    {
        Current = this;
        Playfield.LayoutChanged += Place;
        Place();
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        Playfield.LayoutChanged -= Place;
    }

    private void Place()
    {
        foreach (AbilityCardView card in cards) card.Place(Playfield.IsPortrait);
    }

    private IEnumerator Run(Func<List<AbilityCard>> drawCards, bool reward, Action<AbilityCard> take)
    {
        draw = drawCards;
        IsReward = reward;
        titleImage.sprite = reward ? rewardTitle : levelTitle;
        titleImage.SetNativeSize();
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            cards[i].button.onClick.AddListener(() => Pick(index));
        }
        reroll.onClick.AddListener(Reroll);
        Deal();
        tip.gameObject.SetActive(Abilities.Level <= TipLevels);
        tip.sprite = tips[Abilities.Level % tips.Length];
        tip.SetNativeSize();

        CursorManager.SetVisible(true);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.LevelUp, 0.5f);
        unlockTime = Time.unscaledTime + inputLock;
        yield return Appear();

        while (!done) yield return null;

        CursorManager.SetVisible(false);
        AbilityCard card = offered[picked];
        BGMManager.Instance?.PlaySFX(card.kind == AbilityCardKind.Evolve ? ProceduralSfx.Evolve : ProceduralSfx.WeaponPicked, 0.6f);
        take(card);
        yield return Disappear();
    }

    /// <summary>카드를 뽑아 놓음. 진화 카드가 있으면 그 카드를 먼저 고른 상태로</summary>
    private void Deal()
    {
        offered = draw();
        highlighted = Mathf.Max(0, offered.FindIndex(c => c.kind == AbilityCardKind.Evolve));
        if (offered[highlighted].kind != AbilityCardKind.Evolve) highlighted = 1;
        for (int i = 0; i < cards.Length; i++) cards[i].Show(offered[i]);
        GetComponent<MenuAutoSelect>().firstSelected = cards[highlighted].button;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(cards[highlighted].gameObject);
        reroll.gameObject.SetActive(Abilities.Rerolls > 0);
        rerollText.SetText("REROLL  x{0}", Abilities.Rerolls);
    }

    /// <summary>카드 고르기 (0~2)</summary>
    public void Pick(int index)
    {
        if (!CanPick || index < 0 || index >= cards.Length) return;
        picked = index;
        done = true;
    }

    /// <summary>카드 세 장을 다시 뽑음</summary>
    public void Reroll()
    {
        if (!CanPick || !Abilities.UseReroll()) return;
        Deal();
        BGMManager.Instance?.PlaySFX(ProceduralSfx.WeaponSelect, 0.45f);
        unlockTime = Time.unscaledTime + 0.3f;
        StartCoroutine(Flip());
    }

    private void Update()
    {
        if (offered == null) return;
        // 화면이 뜰 때부터 누르고 있던 손가락이나 마우스를 뗄 때까지는 아무것도 고르지 않음
        if (!armed)
        {
            if (Pointer.current != null && Pointer.current.press.isPressed) releasedAt = Time.unscaledTime;
            else armed = CanPick;
        }
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        bool onReroll = selected == reroll.gameObject;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject == selected) highlighted = i;

        // Enter·클릭·A는 버튼이 직접 받고, 필살기 키(Space)로도 고를 수 있게
        if (CanPick && GameInput.SpecialPressed && selected != null)
        {
            if (onReroll) Reroll();
            else Pick(highlighted);
        }

        float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        // 손가락으로 할 때는 미리 고른 카드가 없으므로 모두 밝게
        bool all = !done && TouchControls.Active;
        for (int i = 0; i < cards.Length; i++) cards[i].Tint(all || i == (done ? picked : highlighted) && !(onReroll && !done) ? Color.white : dimColor, k);
    }

    // ───────────── 연출 ─────────────

    private IEnumerator Appear()
    {
        const float step = 0.05f, rise = 0.24f;
        var home = new Vector2[cards.Length];
        for (int i = 0; i < cards.Length; i++) home[i] = Rect(i).anchoredPosition;
        Vector2 titleHome = title.anchoredPosition;
        float total = rise + step * cards.Length;
        yield return Tween.Run(total, t =>
        {
            float time = t * total;
            group.alpha = Mathf.Clamp01(time / 0.12f);
            title.anchoredPosition = titleHome + Vector2.up * (160f * (1f - Ease.OutCubic(Mathf.Clamp01(time / rise))));
            for (int i = 0; i < cards.Length; i++)
                Rect(i).anchoredPosition = home[i] + Vector2.down * (700f * (1f - Ease.OutBack(Mathf.Clamp01((time - step * i) / rise))));
        }, unscaled: true);
        ScreenLayout.Settle(this);
    }

    /// <summary>다시 뽑으면 카드가 옆으로 접혔다 펴짐</summary>
    private IEnumerator Flip()
    {
        yield return Tween.Run(0.22f, t =>
        {
            for (int i = 0; i < cards.Length; i++) cards[i].turn = Mathf.Lerp(0.15f, 1f, Ease.OutBack(t));
        }, unscaled: true);
    }

    private IEnumerator Disappear()
    {
        group.interactable = false;
        yield return Tween.Run(0.2f, t =>
        {
            group.alpha = 1f - Ease.InQuad(t);
            for (int i = 0; i < cards.Length; i++)
                if (i != picked) Rect(i).anchoredPosition += Vector2.down * (60f * t);
        }, unscaled: true);
    }

    private RectTransform Rect(int i) => (RectTransform)cards[i].transform;
}
