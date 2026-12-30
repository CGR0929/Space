using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>능력 카드 한 장의 모습. 가로 화면에서는 세로로 긴 카드, 세로 화면(폰)에서는 가로로 긴 카드</summary>
public class AbilityCardView : MonoBehaviour
{
    public Button button;
    public Image frame;
    [Tooltip("희귀도별 틀: 파랑, 보라, 금색, 진화 (그리고 세로 화면용)")]
    public Sprite[] frames, wideFrames;
    public Image icon, description;
    public TMP_Text kindText, nameText, levelText, statText;
    [Tooltip("레벨 칸 5개")]
    public Image[] pips;
    [Header("진화 짝")]
    public GameObject partner;
    public Image partnerIcon;
    public TMP_Text partnerText;

    /// <summary>카드를 다시 뽑을 때 접히는 정도 (1 = 다 펴짐)</summary>
    [System.NonSerialized] public float turn = 1f;

    private static readonly Color pipOff = new Color(0.14f, 0.17f, 0.26f), pipOn = new Color(0.62f, 0.7f, 0.86f), pipNew = new Color(1f, 0.85f, 0.35f);
    private Color tint = Color.white;
    private AbilityCard card;

    /// <summary>카드 안의 배치 (가운데가 원점, 캔버스 단위)</summary>
    public void Place(bool wide)
    {
        ((RectTransform)transform).sizeDelta = wide ? new Vector2(1280f, 542f) : new Vector2(688f, 816f);
        frame.sprite = (wide ? wideFrames : frames)[Rarity(card)];
        Put(icon.rectTransform, wide ? -452f : 0f, wide ? -8f : 172f, wide ? 288f : 240f, wide ? 288f : 240f);
        Put(kindText.rectTransform, wide ? -452f : -124f, wide ? 196f : 342f, 320f, 56f);
        kindText.alignment = wide ? TextAlignmentOptions.Center : TextAlignmentOptions.Left;
        Put(nameText.rectTransform, wide ? 150f : 0f, wide ? 178f : 0f, wide ? 760f : 600f, 84f);
        Put(levelText.rectTransform, wide ? -20f : -120f, wide ? 104f : -66f, 300f, 52f);
        for (int i = 0; i < pips.Length; i++) Put(pips[i].rectTransform, (wide ? 160f : 60f) + i * 44f, wide ? 104f : -66f, 34f, 34f);
        Put(statText.rectTransform, wide ? 150f : 0f, wide ? 36f : -128f, wide ? 760f : 600f, 56f);
        Put(description.rectTransform, wide ? 150f : 0f, wide ? -78f : -252f, 0f, 0f);
        Put((RectTransform)partner.transform, wide ? 150f : 0f, wide ? -200f : -356f, 420f, 64f);
        if (description.sprite != null) FitDescription();
    }

    private static void Put(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchoredPosition = new Vector2(x, y);
        if (width > 0f) rect.sizeDelta = new Vector2(width, height);
    }

    private void FitDescription() => description.rectTransform.sizeDelta = description.sprite.rect.size;

    private static int Rarity(AbilityCard card) => card.kind == AbilityCardKind.Evolve ? 3 : Mathf.Clamp(card.gain, 1, 3) - 1;

    public void Show(AbilityCard shown)
    {
        card = shown;
        AbilityArt art = AbilityArt.Instance;
        bool ability = card.kind is AbilityCardKind.Level or AbilityCardKind.Evolve;
        AbilitySpec spec = Abilities.Get(card.id);
        int level = ability ? Abilities.LevelOf(card.id) : 0;
        bool evolve = card.kind == AbilityCardKind.Evolve;

        icon.sprite = art.Icon(card);
        description.sprite = art.Description(card);
        kindText.text = evolve ? "<color=#FFE27A>EVOLUTION</color>"
            : !ability ? "<color=#9FF0B4>BONUS</color>"
            : spec.IsWeapon ? $"<color=#{ColorUtility.ToHtmlStringRGB(AbilityText.ColorOf(spec.family))}>{AbilityText.NameOf(spec.family)}</color>" : "<color=#C9B8FF>SKILL</color>";
        nameText.text = evolve ? spec.evolvedLabel : ability ? spec.label : AbilityText.BonusName(card.kind);
        levelText.gameObject.SetActive(card.kind == AbilityCardKind.Level);
        levelText.text = level == 0 ? "<color=#FFE27A>NEW</color>" : $"LV {level} > <color=#FFE27A>{level + card.gain}</color>";
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i].gameObject.SetActive(card.kind == AbilityCardKind.Level);
            pips[i].color = i < level ? pipOn : i < level + card.gain ? pipNew : pipOff;
        }
        statText.text = AbilityText.Stat(card);

        // 짝: 무엇과 함께 있어야 진화하는지
        partner.SetActive(card.kind == AbilityCardKind.Level && spec.HasPartner);
        if (partner.activeSelf)
        {
            bool owned = Abilities.Has(spec.partner);
            partnerIcon.sprite = art.icons[(int)spec.partner];
            partnerIcon.color = owned ? Color.white : new Color(0.55f, 0.55f, 0.65f);
            partnerText.text = owned ? "<color=#FFE27A>EVOLVES WITH</color>" : "<color=#8D96B4>EVOLVES WITH</color>";
        }
        Place(Playfield.IsPortrait);
    }

    /// <summary>고른 카드는 밝게, 나머지는 어둡게</summary>
    public void Tint(Color target, float k)
    {
        tint = Color.Lerp(tint, target, k);
        frame.color = icon.color = description.color = tint;
        nameText.color = levelText.color = statText.color = kindText.color = partnerText.color = tint;
        transform.localRotation = Quaternion.Euler(0f, 90f * (1f - turn), 0f);
    }
}
