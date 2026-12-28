using UnityEngine;

/// <summary>
/// UI를 세로 플레이 영역(또는 양옆 패널 영역)에 맞춰 배치한다.
/// RectTransform의 앵커를 해당 영역 안의 비율 좌표로 바꾸므로, 창 크기가 바뀌어도 자리를 지킨다.
/// (캔버스가 화면 전체를 덮는 Screen Space 캔버스여야 함)
/// </summary>
[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class FitToPlayfield : MonoBehaviour
{
    /// <summary>세로 화면에서는 왼쪽 패널이 위쪽 막대, 오른쪽 패널이 아래쪽 막대가 된다</summary>
    public enum Region { Playfield, LeftPanel, RightPanel }

    public Region region = Region.Playfield;
    [Tooltip("영역 안에서의 왼쪽 아래 (0~1)")]
    public Vector2 min = Vector2.zero;
    [Tooltip("영역 안에서의 오른쪽 위 (0~1)")]
    public Vector2 max = Vector2.one;

    private RectTransform rectTransform;

    private void OnEnable()
    {
        rectTransform = GetComponent<RectTransform>();
        Playfield.LayoutChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Playfield.LayoutChanged -= Apply;
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        if (isActiveAndEnabled) Apply();
    }

    private void Update()
    {
        // 에디터에서 게임 뷰 크기를 바꿀 때도 바로 반영
        if (!Application.isPlaying) Apply();
    }
#endif

    public void Apply()
    {
        if (rectTransform == null) return;

        Rect area = GetArea();
        rectTransform.anchorMin = new Vector2(area.x + area.width * min.x, area.y + area.height * min.y);
        rectTransform.anchorMax = new Vector2(area.x + area.width * max.x, area.y + area.height * max.y);
        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = Vector2.zero;
    }

    private Rect GetArea()
    {
        Rect vp = Playfield.Viewport;
        bool portrait = Playfield.IsPortrait;
        switch (region)
        {
            case Region.LeftPanel: return portrait ? new Rect(0f, vp.yMax, 1f, 1f - vp.yMax) : new Rect(0f, 0f, vp.xMin, 1f);
            case Region.RightPanel: return portrait ? new Rect(0f, 0f, 1f, vp.yMin) : new Rect(vp.xMax, 0f, 1f - vp.xMax, 1f);
            default: return vp;
        }
    }
}
