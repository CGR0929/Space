using UnityEngine;

/// <summary>
/// 세로 화면(폰)에서 남는 자리에 맞춰 상태 표시를 놓는다. 콤보는 적을 가리지 않게 아래 막대로 내리고,
/// 긴 폰에서는 모은 무기를 맨 아래 빈 곳에 크게 보여 준다. ScreenLayout이 기본 자리에 놓은 다음에 실행된다.
/// </summary>
[DefaultExecutionOrder(-140)]
public class PortraitHud : MonoBehaviour
{
    [Tooltip("콤보 (플레이 화면 위)")]
    public FitToPlayfield combo;
    [Tooltip("모은 무기 (무한 모드)")]
    public RectTransform build;

    // 아래 막대에서 필살기 버튼과 점수가 차지하는 높이, 모은 무기의 원래 높이 (캔버스 단위)
    private const float MainRow = 372f, BuildHeight = 262f, Margin = 24f;
    private const float SmallCombo = 1.2f, LargeCombo = 1.7f, LargestBuild = 2.1f;

    private FitToPlayfield.Region region;
    private Vector2 min, max;
    private Vector3 comboScale;

    private void Awake()
    {
        region = combo.region;
        min = combo.min;
        max = combo.max;
        comboScale = combo.transform.localScale;
    }

    private void OnEnable()
    {
        Playfield.LayoutChanged += Place;
        Place();
    }

    private void OnDisable() => Playfield.LayoutChanged -= Place;

    /// <summary>세로 화면에서 플레이 영역 아래에 남는 높이 (캔버스 단위)</summary>
    private static float BottomBar
    {
        get
        {
            Vector2 screen = Playfield.ScreenSize;
            return Playfield.Viewport.yMin * screen.y / Mathf.Min(screen.x / Playfield.PortraitWidth, screen.y / Playfield.PortraitHeight);
        }
    }

    private void Place()
    {
        bool portrait = Playfield.IsPortrait;
        float bar = BottomBar, scale = Mathf.Min(LargestBuild, (bar - MainRow - Margin) / BuildHeight);
        bool roomy = portrait && scale >= 1.25f;
        if (build != null && roomy)
        {
            build.anchorMin = build.anchorMax = new Vector2(0.5f, 1f);
            build.anchoredPosition = new Vector2(0f, -MainRow - BuildHeight * scale * 0.5f);
            build.localScale = Vector3.one * scale;
        }
        else if (build != null && portrait)
        {
            // 짧은 폰: 필살기 버튼과 점수 사이
            build.anchorMin = build.anchorMax = new Vector2(0f, 1f);
            build.anchoredPosition = new Vector2(640f, -178f);
            build.localScale = Vector3.one * 1.25f;
        }

        // 모은 무기가 필살기 버튼 옆을 쓰는 짧은 폰에서만 콤보가 플레이 화면 위에 남음
        bool below = portrait && (build == null || roomy);
        combo.region = below ? FitToPlayfield.Region.RightPanel : region;
        combo.min = below ? new Vector2(0.275f, 0f) : min;
        combo.max = below ? new Vector2(0.65f, 1f - 92f / Mathf.Max(200f, bar)) : portrait ? new Vector2(max.x, 0.985f) : max;
        combo.transform.localScale = below ? Vector3.one * LargeCombo : portrait ? Vector3.one * SmallCombo : comboScale;
        combo.Apply();
    }
}
