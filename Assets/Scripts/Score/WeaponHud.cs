using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>오른쪽 패널의 무기 이름·등급(최고 등급 뒤에 더한 화력은 "x1.3"처럼)과 강화 단계(칸 3개). 단계가 올라가면 새 칸이 튀고, 내려가면 빨갛게 번쩍인다.</summary>
public class WeaponHud : MonoBehaviour
{
    public Image[] pips;
    [Tooltip("무기 이름")]
    public TMP_Text nameText;
    public Color onColor = new Color(1f, 0.62f, 0.13f);
    public Color maxColor = new Color(1f, 0.85f, 0.35f);
    public Color offColor = new Color(0.16f, 0.2f, 0.3f);

    private PlayerShooting shooting;
    private float punch;
    private float hurt;
    private float namePunch;
    private int punched = -1;

    private void Start()
    {
        shooting = FindAnyObjectByType<PlayerShooting>();
        if (shooting != null)
        {
            shooting.WeaponChanged += OnWeaponChanged;
            shooting.WeaponSwitched += OnWeaponSwitched;
        }
        Refresh();
    }

    private void OnDestroy()
    {
        if (shooting == null) return;
        shooting.WeaponChanged -= OnWeaponChanged;
        shooting.WeaponSwitched -= OnWeaponSwitched;
    }

    private void OnWeaponSwitched(WeaponType type)
    {
        namePunch = 1f;
        Refresh();
    }

    private void OnWeaponChanged(int previous, int current)
    {
        if (current > previous) { punch = 1f; punched = current - 1; }
        else hurt = 1f;
        Refresh();
    }

    private void Refresh()
    {
        int level = shooting != null ? shooting.WeaponLevel : 1;
        bool max = level >= PlayerShooting.MaxWeaponLevel;
        for (int i = 0; i < pips.Length; i++)
        {
            Color on = max ? maxColor : onColor;
            pips[i].color = i < level ? on : Color.Lerp(offColor, new Color(1f, 0.2f, 0.2f), hurt);
            pips[i].rectTransform.localScale = Vector3.one * (i == punched ? 1f + 0.7f * punch : 1f);
        }
        if (nameText != null && shooting != null)
        {
            string label = $"{shooting.Spec.label} {Weapons.Numeral(shooting.Mark)}";
            // 배율까지 적으면 칸을 넘지 않게 이름을 조금 작게
            nameText.text = shooting.BoostPower > 1.005f ? $"<size=85%>{label}</size> {shooting.BoostLabel}" : label;
            nameText.color = shooting.Spec.color;
            nameText.rectTransform.localScale = Vector3.one * (1f + 0.35f * namePunch);
        }
    }

    private void Update()
    {
        if (punch <= 0f && hurt <= 0f && namePunch <= 0f) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 3f);
        hurt = Mathf.MoveTowards(hurt, 0f, Time.unscaledDeltaTime * 2f);
        namePunch = Mathf.MoveTowards(namePunch, 0f, Time.unscaledDeltaTime * 3f);
        Refresh();
    }
}
