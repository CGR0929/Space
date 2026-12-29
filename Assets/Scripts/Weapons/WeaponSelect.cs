using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 스테이지를 깰 때마다 뜨는 무기 선택 화면. 가운데 카드는 언제나 쓰던 무기의 다음 등급, 양옆은 새 무기 두 가지.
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
    [Tooltip("이미 가장 높은 등급이라 더 오르지 않을 때")]
    public Sprite maxRibbon;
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
        Sprite[] sprites = Playfield.IsPortrait ? wideCardSprites : cardSprites;
        for (int i = 0; i < images.Length; i++)
            images[i].sprite = sprites[(int)offered[i].type * Weapons.MarkCount + offered[i].mark - 1];
    }

    private IEnumerator Run(PlayerShooting shooting)
    {
        offered = Weapons.Offer(shooting.Weapon, shooting.Mark, cards.Length);
        images = new Image[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            images[i] = cards[i].GetComponent<Image>();
            ribbons[i].sprite = !offered[i].upgrade ? newRibbon : offered[i].mark > shooting.Mark ? upgradeRibbon : maxRibbon;
            ribbons[i].SetNativeSize();
            cards[i].onClick.AddListener(() => Pick(index));
        }
        ShowCards();
        if (currentText != null)
        {
            WeaponSpec spec = shooting.Spec;
            currentText.text = $"NOW  <color=#{ColorUtility.ToHtmlStringRGB(spec.color)}>{spec.label} {Weapons.Numeral(shooting.Mark)}</color>";
        }

        CursorManager.SetVisible(true);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.WeaponSelect, 0.5f);
        unlockTime = Time.unscaledTime + inputLock;
        yield return Appear();

        while (!done) yield return null;

        CursorManager.SetVisible(false);
        shooting.SetWeapon(offered[picked].type, offered[picked].mark);
        yield return Disappear();
    }

    /// <summary>카드 고르기 (0~2, 가운데가 쓰던 무기의 업그레이드)</summary>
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
            bool bright = i == (done ? picked : highlighted);
            images[i].color = ribbons[i].color = Color.Lerp(images[i].color, bright ? Color.white : dimColor, k);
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
