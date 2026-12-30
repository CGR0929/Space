using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>무한 모드 플레이 화면: 플레이 영역 아래쪽 끝의 경험치 바와 레벨, 옆 패널의 모은 무기</summary>
public class AbilityHud : MonoBehaviour
{
    [Tooltip("경험치 바 (플레이 영역의 아래쪽 끝에 맞춤)")]
    public RectTransform bar;
    public RectTransform fill;
    public Image fillImage;
    public TMP_Text levelText;
    [Tooltip("모은 무기 (첫 카드를 고른 뒤부터 보임)")]
    public GameObject build;
    [Tooltip("모은 무기가 보이면 자리를 내주는 것 (조작 안내)")]
    public CanvasGroup[] replaced;

    private static readonly Color calm = new Color(0.35f, 0.75f, 1f), full = new Color(1f, 0.92f, 0.55f);
    private float shown;
    private int level = -1;
    private float flash;

    private void OnEnable()
    {
        Playfield.LayoutChanged += Place;
        Abilities.Changed += ShowBuild;
        Place();
        ShowBuild();
    }

    private void OnDisable()
    {
        Playfield.LayoutChanged -= Place;
        Abilities.Changed -= ShowBuild;
    }

    private void Place()
    {
        Rect view = Playfield.Viewport;
        bar.anchorMin = new Vector2(view.xMin, view.yMin);
        bar.anchorMax = new Vector2(view.xMax, view.yMin);
        bar.sizeDelta = new Vector2(0f, Playfield.IsPortrait ? 20f : 10f);
    }

    private void ShowBuild()
    {
        bool any = Abilities.Weapons.Count > 0;
        if (build.activeSelf != any) build.SetActive(any);
        foreach (CanvasGroup guide in replaced) guide.alpha = any ? 0f : 1f;
    }

    private void Update()
    {
        // 레벨이 오르면 끝까지 찼다가 다시 처음부터
        float target = Abilities.Level > level && level > 0 ? 1f : Abilities.XpRatio;
        shown = Mathf.MoveTowards(shown, target, Time.unscaledDeltaTime * 3f);
        if (level != Abilities.Level && (level < 0 || shown >= 1f))
        {
            if (level > 0) flash = 1f;
            level = Abilities.Level;
            levelText.SetText("LV {0}", level);
            shown = 0f;
        }
        flash = Mathf.MoveTowards(flash, 0f, Time.unscaledDeltaTime * 1.6f);
        fill.anchorMax = new Vector2(Mathf.Max(0.002f, shown), 1f);
        fillImage.color = Color.Lerp(calm, full, flash);
        levelText.transform.localScale = Vector3.one * (1f + 0.35f * flash);
    }
}
