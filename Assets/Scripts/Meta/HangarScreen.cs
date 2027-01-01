using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 격납고 화면 (메인 메뉴의 HANGAR). 두 쪽으로 되어 있다.
///   HANGAR : 왼쪽에서 기체를 넘겨 보며 사거나 고르고, 오른쪽에서 크레딧으로 강화를 산다.
///   MEDALS : 도전 과제 20개. 하나를 고르면 조건과 진행도, 보상이 나온다.
/// </summary>
public class HangarScreen : OverlayScreen
{
    [Serializable]
    public class UpgradeCell
    {
        public Button button;
        public Image icon;
        public TMP_Text name, value, cost;
        [Tooltip("단계 표시 (왼쪽부터)")]
        public Image[] pips;
    }

    [Header("기체")]
    public Image shipImage;
    public TMP_Text shipName, shipGood, shipBad, shipAction, shipCount;
    public Button prevShip, nextShip, shipButton;

    [Header("강화")]
    public UpgradeCell[] cells;

    [Header("메달")]
    public Button[] medals;
    public Image medalIcon;
    public TMP_Text medalName, medalHow, medalProgress, medalReward, medalCount;
    [Tooltip("진행도 막대 (가로 크기를 바꿈)")]
    public RectTransform medalBar;
    [Tooltip("지금 보고 있는 메달 뒤의 표시")]
    public RectTransform medalCursor;

    [Header("쪽")]
    public GameObject hangarPage;
    public GameObject medalPage;
    public Button pageButton, backButton;
    [Tooltip("쪽을 바꾸는 버튼의 그림: MEDALS / HANGAR")]
    public Sprite medalsSprite, hangarSprite;

    private static readonly Color Lit = new Color(1f, 0.72f, 0.2f), Unlit = new Color(0.2f, 0.26f, 0.42f);
    private static readonly Color Afford = new Color(1f, 0.86f, 0.42f), Short = new Color(1f, 0.45f, 0.4f), Done = new Color(0.55f, 0.9f, 1f);

    /// <summary>지금 열려 있는 격납고 (없으면 null)</summary>
    public static HangarScreen Current { get; private set; }

    /// <summary>지금 보고 있는 기체와 메달</summary>
    public ShipId ViewedShip { get; private set; }
    public int ViewedMedal { get; private set; } = -1;
    public bool ShowingMedals => medalPage.activeSelf;

    private float barWidth, valueSize;
    private bool portrait;
    private GameObject lastSelected;
    private Vector2 shipHome;

    public static void Open()
    {
        if (Current == null) Show<HangarScreen>("Hangar");
    }

    protected override void Awake()
    {
        base.Awake();
        Current = this;
        barWidth = medalBar.sizeDelta.x;
        valueSize = cells[0].value.fontSize;
        shipHome = shipImage.rectTransform.anchoredPosition;

        backButton.onClick.AddListener(Close);
        pageButton.onClick.AddListener(() => ShowPage(!ShowingMedals));
        prevShip.onClick.AddListener(() => ShowShip((int)ViewedShip - 1));
        nextShip.onClick.AddListener(() => ShowShip((int)ViewedShip + 1));
        shipButton.onClick.AddListener(ShipAction);
        for (int i = 0; i < cells.Length; i++)
        {
            int id = i;
            cells[i].button.onClick.AddListener(() => BuyUpgrade(id));
        }
        for (int i = 0; i < medals.Length; i++)
        {
            int index = i;
            medals[i].onClick.AddListener(() => ShowMedal(index));
        }

        Hangar.Changed += Refresh;
        Career.Changed += Refresh;
        ViewedShip = Hangar.Ship;
        medalPage.SetActive(false);
        hangarPage.SetActive(true);
        Refresh();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Hangar.Changed -= Refresh;
        Career.Changed -= Refresh;
        if (Current == this) Current = null;
    }

    private void Update()
    {
        // 살 수 없는 기체는 어둡게, 보고 있는 기체는 천천히 떠 있음
        shipImage.rectTransform.anchoredPosition = shipHome + Vector2.up * (Mathf.Sin(Time.unscaledTime * 2.2f) * 14f);
        if (ShowingMedals) FollowSelection();
        if (portrait != Playfield.IsPortrait) Refresh();
        if (OnTop && GameInput.BackPressed) Close();
    }

    /// <summary>방향키·패드로 메달 사이를 옮겨 다니면 설명도 따라 바뀜</summary>
    private void FollowSelection()
    {
        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        if (selected == null || selected == lastSelected) return;
        lastSelected = selected;
        for (int i = 0; i < medals.Length; i++)
            if (medals[i].gameObject == selected && i != ViewedMedal) ShowMedal(i);
    }

    // ───────────── 쪽 ─────────────

    public void ShowPage(bool medalsPage)
    {
        hangarPage.SetActive(!medalsPage);
        medalPage.SetActive(medalsPage);
        ((Image)pageButton.targetGraphic).sprite = medalsPage ? hangarSprite : medalsSprite;
        if (medalsPage && ViewedMedal < 0) ShowMedal(FirstOpenMedal());
        Refresh();
        Selectable first = medalsPage ? medals[Mathf.Max(0, ViewedMedal)] : shipButton;
        if (EventSystem.current != null && !TouchControls.Active) EventSystem.current.SetSelectedGameObject(first.gameObject);
    }

    /// <summary>아직 못 받은 첫 메달 (다 받았으면 첫 번째)</summary>
    private static int FirstOpenMedal()
    {
        for (int i = 0; i < Medals.Count; i++)
            if (!Medals.IsUnlocked(i)) return i;
        return 0;
    }

    // ───────────── 기체 ─────────────

    public void ShowShip(int index)
    {
        ViewedShip = (ShipId)((index % Hangar.ShipCount + Hangar.ShipCount) % Hangar.ShipCount);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Tick, 0.5f);
        Refresh();
        StartCoroutine(Punch(shipImage.rectTransform, 1.12f));
    }

    /// <summary>기체 버튼: 없으면 사고, 있으면 그 기체로 바꿔 탐</summary>
    public void ShipAction()
    {
        if (Hangar.Ship == ViewedShip) return;
        if (Hangar.Owns(ViewedShip))
        {
            Hangar.Select(ViewedShip);
            BGMManager.Instance?.PlaySFX(ProceduralSfx.WeaponPicked, 0.5f);
        }
        else if (Hangar.BuyShip(ViewedShip))
        {
            BGMManager.Instance?.PlaySFX(ProceduralSfx.Evolve, 0.55f);
            RewardBanner.ShowMedals();
        }
        else
        {
            Deny(shipAction.rectTransform);
            return;
        }
        StartCoroutine(Punch(shipImage.rectTransform, 1.2f));
    }

    // ───────────── 강화 ─────────────

    public void BuyUpgrade(int index)
    {
        UpgradeCell cell = cells[index];
        if (Hangar.Buy((UpgradeId)index))
        {
            BGMManager.Instance?.PlaySFX(ProceduralSfx.PowerUp, 0.5f);
            StartCoroutine(Punch(cell.icon.rectTransform, 1.3f));
            RewardBanner.ShowMedals();
        }
        else Deny(cell.cost.rectTransform);
    }

    // ───────────── 메달 ─────────────

    public void ShowMedal(int index)
    {
        ViewedMedal = Mathf.Clamp(index, 0, Medals.Count - 1);
        RefreshMedals();
    }

    // ───────────── 그리기 ─────────────

    private void Refresh()
    {
        if (this == null) return;
        HangarArt art = HangarArt.Instance;

        bool owned = Hangar.Owns(ViewedShip), inUse = Hangar.Ship == ViewedShip;
        shipImage.sprite = art.Ship(ViewedShip);
        shipImage.color = owned ? Color.white : new Color(0.42f, 0.46f, 0.6f);
        shipName.text = Hangar.NameOf(ViewedShip);
        shipGood.text = Hangar.GoodOf(ViewedShip);
        shipBad.text = Hangar.BadOf(ViewedShip);
        shipCount.SetText("{0} / {1}", (int)ViewedShip + 1, Hangar.ShipCount);
        int price = Hangar.CostOf(ViewedShip);
        shipAction.text = inUse ? "IN USE" : owned ? "SELECT" : $"BUY  {price}";
        shipAction.color = inUse ? Done : owned ? Color.white : Career.Credits >= price ? Afford : Short;

        // 폰의 세로 화면은 칸이 좁아서, 말을 줄이고 글자를 키움
        portrait = Playfield.IsPortrait;
        for (int i = 0; i < cells.Length; i++)
        {
            UpgradeCell cell = cells[i];
            var id = (UpgradeId)i;
            int level = Hangar.LevelOf(id), cost = Hangar.CostOf(id);
            string effect = portrait ? Hangar.ShortEffectOf(id) : Hangar.EffectOf(id);
            cell.value.fontSize = valueSize * (portrait ? 1.28f : 1f);
            cell.icon.sprite = art.upgrades[i];
            cell.name.text = Hangar.NameOf(id);
            cell.value.text = cost < 0
                ? $"{effect} <color=#8FE8FF>{Hangar.ValueText(id, level)}</color>"
                : $"{effect} {Hangar.ValueText(id, level)} > <color=#FFE27A>{Hangar.ValueText(id, level + 1)}</color>";
            cell.cost.text = cost < 0 ? "MAX" : cost.ToString();
            cell.cost.color = cost < 0 ? Done : Career.Credits >= cost ? Afford : Short;
            for (int p = 0; p < cell.pips.Length; p++) cell.pips[p].color = p < level ? Lit : Unlit;
        }
        RefreshMedals();
    }

    private void RefreshMedals()
    {
        HangarArt art = HangarArt.Instance;
        for (int i = 0; i < medals.Length; i++)
        {
            var image = (Image)medals[i].targetGraphic;
            image.sprite = art.Medal(i);
        }
        medalCount.SetText("MEDALS  {0} / {1}", Medals.UnlockedCount, Medals.Count);
        medalCursor.gameObject.SetActive(ViewedMedal >= 0);
        if (ViewedMedal < 0) return;
        medalCursor.anchoredPosition = ((RectTransform)medals[ViewedMedal].transform).anchoredPosition;

        MedalSpec medal = Medals.Get(ViewedMedal);
        bool unlocked = Medals.IsUnlocked(ViewedMedal);
        int progress = Medals.ProgressOf(ViewedMedal);
        medalIcon.sprite = art.Medal(ViewedMedal);
        medalName.text = medal.label;
        medalName.color = unlocked ? Afford : Color.white;
        medalHow.text = medal.how;
        medalProgress.text = unlocked ? "<color=#8FE8FF>COMPLETE</color>" : medal.once ? "NOT YET" : $"{progress} / {medal.goal}";
        medalReward.text = unlocked ? $"<color=#8C93A8>+{medal.reward}</color>" : $"+{medal.reward}";
        medalBar.sizeDelta = new Vector2(barWidth * progress / Mathf.Max(1, medal.goal), medalBar.sizeDelta.y);
        medalBar.GetComponent<Image>().color = unlocked ? Done : Lit;
    }

    private void Deny(RectTransform target)
    {
        BGMManager.Instance?.PlaySFX(ProceduralSfx.PowerDown, 0.35f);
        StartCoroutine(Shake(target));
    }

    private static IEnumerator Punch(RectTransform target, float size)
    {
        yield return Tween.Run(0.22f, t => target.localScale = Vector3.one * Mathf.LerpUnclamped(size, 1f, Ease.OutBack(t)), unscaled: true);
    }

    private static IEnumerator Shake(RectTransform target)
    {
        Vector2 home = target.anchoredPosition;
        yield return Tween.Run(0.25f, t => target.anchoredPosition = home + Vector2.right * (Mathf.Sin(t * 30f) * 10f * (1f - t)), unscaled: true);
        target.anchoredPosition = home;
    }
}
