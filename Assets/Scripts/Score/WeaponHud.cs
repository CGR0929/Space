using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>오른쪽 패널의 총 단계 표시 (칸 3개). 올라가면 새 칸이 튀고, 내려가면 빨갛게 번쩍인다.</summary>
public class WeaponHud : MonoBehaviour
{
    public Image[] pips;
    public TMP_Text levelText;
    public Color onColor = new Color(1f, 0.62f, 0.13f);
    public Color maxColor = new Color(1f, 0.85f, 0.35f);
    public Color offColor = new Color(0.16f, 0.2f, 0.3f);

    private PlayerShooting shooting;
    private float punch;
    private float hurt;
    private int punched = -1;

    private void Start()
    {
        shooting = FindAnyObjectByType<PlayerShooting>();
        if (shooting != null) shooting.WeaponChanged += OnWeaponChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        if (shooting != null) shooting.WeaponChanged -= OnWeaponChanged;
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
        if (levelText != null)
        {
            if (max) levelText.text = "MAX";
            else levelText.SetText("LV {0}", level);
            levelText.color = max ? maxColor : onColor;
        }
    }

    private void Update()
    {
        if (punch <= 0f && hurt <= 0f) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 3f);
        hurt = Mathf.MoveTowards(hurt, 0f, Time.unscaledDeltaTime * 2f);
        Refresh();
    }
}
