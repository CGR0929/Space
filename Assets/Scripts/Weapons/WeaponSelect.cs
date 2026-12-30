using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 스테이지를 깰 때마다 뜨는 무기 선택 화면. 가운데 카드는 언제나 쓰던 무기의 다음 등급, 양옆은 새 무기 두 가지.
/// 무기가 이미 최고 등급이면 공격력 강화·공격 속도 강화·새 무기가 나오고, 카드 아래에 고르면 갖게 될 강화를 적는다.
/// Resources/WeaponSelect 프리팹을 그때그때 불러 쓰고, 다 고르면 지운다.
/// </summary>
public class WeaponSelect : MonoBehaviour
{
    public CanvasGroup group;
    public RectTransform title;
    [Tooltip("무기 카드 버튼 (왼쪽부터)")]
    public Button[] cards;
    [Tooltip("카드 그림 (WeaponType 순서로, 무기마다 등급 I~IV)")]
    public Sprite[] cardSprites;
    [Tooltip("세로 화면용 가로로 긴 카드 (cardSprites와 같은 순서)")]
    public Sprite[] wideCardSprites;
    [Tooltip("카드 위의 표시 (cards와 같은 순서)")]
    public Image[] ribbons;
    public Sprite upgradeRibbon;
    public Sprite newRibbon;
    [Tooltip("이미 가장 높은 등급이라 공격력이나 공격 속도를 올릴 때")]
    public Sprite boostRibbon;
    [Tooltip("공격력·공격 속도 강화 카드 (그리고 세로 화면용)")]
    public Sprite powerCard, speedCard, widePowerCard, wideSpeedCard;
    [Tooltip("카드 아래에 걸치는 판과 그 글: 고르면 갖게 될 강화 (cards와 같은 순서)")]
    public GameObject[] plates;
    public TMP_Text[] plateTexts;
    [Tooltip("지금 무기 이름")]
    public TMP_Text currentText;
    [Tooltip("선택되지 않은 카드의 색")]
    public Color dimColor = new Color(0.45f, 0.45f, 0.52f, 1f);
    [Tooltip("열리자마자 눌려서 골라지지 않도록 입력을 받지 않는 시간 (초)")]
    public float inputLock = 0.35f;

    /// <summary>지금 열려 있는 선택 화면 (없으면 null)</summary>
    public static WeaponSelect Current { get; private set; }

    /// <summary>카드로 나온 무기들 (왼쪽부터)</summary>
    public IReadOnlyList<WeaponOffer> Offered => offered;
    /// <summary>고를 수 있는 상태인지 (등장 연출이 끝났고 아직 고르지 않음)</summary>
    public bool CanPick => !done && Time.unscaledTime >= unlockTime;

    private List<WeaponOffer> offered;
    private Image[] images;
    private float unlockTime;
    private int highlighted;
    private int picked;
    private bool done;

    /// <summary>선택 화면을 띄우고, 고른 무기를 shooting에 적용할 때까지 기다린다</summary>
    public static IEnumerator Choose(PlayerShooting shooting)
    {
        WeaponSelect prefab = Resources.Load<WeaponSelect>("WeaponSelect");
        if (prefab == null || shooting == null) yield break;
        WeaponSelect screen = Instantiate(prefab);
        yield return screen.Run(shooting);
        Destroy(screen.gameObject);
    }

    private void Awake()
    {
        Current = this;
        Playfield.LayoutChanged += ShowCards;
    }

    private void OnDestroy()
    {
        if (Current == this) Current = null;
        Playfield.LayoutChanged -= ShowCards;
    }

    /// <summary>화면 방향에 맞는 카드 그림</summary>
    private void ShowCards()
    {
        if (offered == null) return;
        for (int i = 0; i < images.Length; i++)
        {
            images[i].sprite = CardSprite(offered[i], Playfield.IsPortrait);
            // 세로 화면에서는 아래 카드의 표시와, 가로 화면에서는 카드의 설명 줄과 겹치지 않게
            ((RectTransform)plates[i].transform).anchoredPosition = Vector2.up * (Playfield.IsPortrait ? 14f : -20f);
        }
    }

    private Sprite CardSprite(WeaponOffer offer, bool wide) => offer.kind switch
    {
        OfferKind.Power => wide ? widePowerCard : powerCard,
        OfferKind.Speed => wide ? wideSpeedCard : speedCard,
        _ => (wide ? wideCardSprites : cardSprites)[(int)offer.type * Weapons.MarkCount + offer.mark - 1],
    };

    /// <summary>강화를 "POWER +30%  SPEED +15%"처럼 (없으면 빈 글). 이번에 오르는 쪽은 밝게</summary>
    private static string BoostText(float power, float speed, OfferKind kind)
    {
        string Part(string label, float value, bool raised) =>
            value < 0.005f ? "" : raised ? $"<color=#FFE27A>{label} +{value * 100f:F0}%</color>" : $"{label} +{value * 100f:F0}%";
        string a = Part("POWER", power, kind == OfferKind.Power), b = Part("SPEED", speed, kind == OfferKind.Speed);
        return a != "" && b != "" ? a + "  " + b : a + b;
    }

    private IEnumerator Run(PlayerShooting shooting)
    {
        offered = Weapons.Offer(shooting, cards.Length);
        images = new Image[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            images[i] = cards[i].GetComponent<Image>();
            ribbons[i].sprite = offered[i].kind == OfferKind.New ? newRibbon : offered[i].kind == OfferKind.Upgrade ? upgradeRibbon : boostRibbon;
            ribbons[i].SetNativeSize();
            plateTexts[i].text = BoostText(offered[i].power, offered[i].speed, offered[i].kind);
            plates[i].SetActive(plateTexts[i].text != "");
            cards[i].onClick.AddListener(() => Pick(index));
        }
        ShowCards();
        if (currentText != null)
        {
            WeaponSpec spec = shooting.Spec;
            currentText.text = $"NOW  <color=#{ColorUtility.ToHtmlStringRGB(spec.color)}>{spec.label} {Weapons.Numeral(shooting.Mark)}</color> {shooting.BoostLabel}";
        }

        CursorManager.SetVisible(true);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.WeaponSelect, 0.5f);
        unlockTime = Time.unscaledTime + inputLock;
        yield return Appear();

        while (!done) yield return null;

        CursorManager.SetVisible(false);
        WeaponOffer choice = offered[picked];
        shooting.SetWeapon(choice.type, choice.mark, choice.power, choice.speed);
        yield return Disappear();
    }

    /// <summary>카드 고르기 (0~2, 가운데는 언제나 쓰던 무기를 키우는 카드)</summary>
    public void Pick(int index)
    {
        if (!CanPick || index < 0 || index >= cards.Length) return;
        picked = index;
        done = true;
    }

    private void Update()
    {
        if (offered == null) return;

        GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        for (int i = 0; i < cards.Length; i++)
            if (cards[i].gameObject == selected) highlighted = i;

        // Enter·클릭·A는 버튼이 직접 받고, 필살기 키(Space)로도 고를 수 있게
        if (CanPick && GameInput.SpecialPressed && selected != null) Pick(highlighted);

        float k = 1f - Mathf.Exp(-14f * Time.unscaledDeltaTime);
        for (int i = 0; i < images.Length; i++)
        {
            // 손가락으로 할 때는 미리 고른 카드가 없으므로 모두 밝게
            bool bright = i == (done ? picked : highlighted) || !done && TouchControls.Active;
            images[i].color = ribbons[i].color = Color.Lerp(images[i].color, bright ? Color.white : dimColor, k);
            plateTexts[i].alpha = Mathf.Lerp(plateTexts[i].alpha, bright ? 1f : 0.55f, k);
        }
    }

    /// <summary>화면이 어두워지며 카드가 아래에서 차례로 튀어 올라옴</summary>
    private IEnumerator Appear()
    {
        const float step = 0.07f, rise = 0.32f;
        var home = new Vector2[cards.Length];
        for (int i = 0; i < cards.Length; i++) home[i] = ((RectTransform)cards[i].transform).anchoredPosition;
        Vector2 titleHome = title.anchoredPosition;

        float total = rise + step * cards.Length;
        yield return Tween.Run(total, t =>
        {
            float time = t * total;
            group.alpha = Mathf.Clamp01(time / 0.18f);
            title.anchoredPosition = titleHome + Vector2.up * (160f * (1f - Ease.OutCubic(Mathf.Clamp01(time / rise))));
            for (int i = 0; i < cards.Length; i++)
            {
                float k = Mathf.Clamp01((time - step * i) / rise);
                ((RectTransform)cards[i].transform).anchoredPosition = home[i] + Vector2.down * (900f * (1f - Ease.OutBack(k)));
            }
        }, unscaled: true);
        ScreenLayout.Settle(this);
    }

    /// <summary>고른 카드는 커지며 빛나고 화면 전체가 사라짐</summary>
    private IEnumerator Disappear()
    {
        BGMManager.Instance?.PlaySFX(ProceduralSfx.WeaponPicked, 0.6f);
        group.interactable = false;
        yield return Tween.Run(0.28f, t =>
        {
            group.alpha = 1f - Ease.InQuad(t);
            for (int i = 0; i < cards.Length; i++)
                if (i != picked) ((RectTransform)cards[i].transform).anchoredPosition += Vector2.down * (60f * t);
        }, unscaled: true);
    }
}
