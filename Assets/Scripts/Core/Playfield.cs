using UnityEngine;

/// <summary>
/// 세로 플레이 영역 (3:4). 가로 화면에서는 가운데에 놓고 양옆을 패널로,
/// 세로 화면(폰)에서는 화면 폭을 채우고 위아래를 상태 표시 막대로 쓴다.
/// - Viewport: 화면에서 플레이 영역이 차지하는 비율 좌표 (카메라 rect·UI 배치용)
/// - Bounds  : 플레이 영역의 월드 좌표 경계 (이동 제한, 생성 위치, 화면 밖 판정용)
/// 월드 경계는 창 크기와 상관없이 항상 같다 (카메라 크기 × 3:4).
/// </summary>
public static class Playfield
{
    /// <summary>플레이 영역의 가로:세로 비율 (3:4)</summary>
    public const float Aspect = 0.75f;

    /// <summary>세로 화면 UI의 기준 크기 (캔버스 단위)</summary>
    public const float PortraitWidth = 1440f, PortraitHeight = 2560f;
    // 세로 화면에서 위아래 막대의 최소 높이 (캔버스 단위). 남는 공간은 엄지가 놓이는 아래쪽에 더 준다
    private const float TopBar = 230f, BottomBar = 330f, TopShare = 0.25f;

    private static Camera cachedCamera;
    private static Rect cachedBounds = new Rect(-4.5f, -6f, 9f, 12f);
    private static int cachedFrame = -1;

    /// <summary>테스트 캡처용: 0이 아니면 실제 화면 대신 이 크기를 기준으로 배치</summary>
    public static Vector2Int ScreenSizeOverride { get; set; }

    /// <summary>배치 계산에 쓰는 화면 크기 (픽셀)</summary>
    public static Vector2 ScreenSize =>
        ScreenSizeOverride != Vector2Int.zero
            ? (Vector2)ScreenSizeOverride
            : new Vector2(Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

    /// <summary>화면 안에서 플레이 영역이 차지하는 사각형 (0~1 비율 좌표)</summary>
    public static Rect Viewport
    {
        get
        {
            Vector2 size = ScreenSize;
            if (!IsPortrait)
            {
                float w = Aspect * size.y / size.x;
                return new Rect((1f - w) * 0.5f, 0f, w, 1f);
            }

            float unit = Mathf.Min(size.x / PortraitWidth, size.y / PortraitHeight);
            float bars = (TopBar + BottomBar) * unit;
            float height = Mathf.Min(size.x / Aspect, size.y - bars);
            float width = height * Aspect;
            float top = TopBar * unit + (size.y - height - bars) * TopShare;
            return new Rect((size.x - width) * 0.5f / size.x, (size.y - height - top) / size.y, width / size.x, height / size.y);
        }
    }

    /// <summary>화면이 세로로 긴지 (폰을 세로로 들었을 때)</summary>
    public static bool IsPortrait => ScreenSize.x < ScreenSize.y * 0.95f;

    /// <summary>화면 1픽셀에 해당하는 월드 거리 (손가락이 움직인 만큼 기체를 옮길 때)</summary>
    public static float WorldPerPixel => Bounds.width / (Viewport.width * ScreenSize.x);

    /// <summary>플레이 영역의 월드 좌표 사각형</summary>
    public static Rect Bounds
    {
        get
        {
            if (cachedFrame != Time.frameCount)
            {
                cachedFrame = Time.frameCount;
                if (cachedCamera == null) cachedCamera = Camera.main;
                if (cachedCamera != null && cachedCamera.orthographic)
                {
                    float height = cachedCamera.orthographicSize * 2f;
                    float width = height * Aspect;
                    Vector3 c = cachedCamera.transform.position - CameraShake.Offset;
                    cachedBounds = new Rect(c.x - width * 0.5f, c.y - height * 0.5f, width, height);
                }
            }
            return cachedBounds;
        }
    }

    /// <summary>배치를 다시 계산해야 할 때 호출 (화면 크기 변경 등)</summary>
    public static event System.Action LayoutChanged;

    /// <summary>화면 크기가 바뀌었을 때 경계·배치를 즉시 다시 계산</summary>
    public static void RefreshLayout()
    {
        cachedFrame = -1;
        cachedCamera = null;
        LayoutChanged?.Invoke();
    }

    public static float Left => Bounds.xMin;
    public static float Right => Bounds.xMax;
    public static float Bottom => Bounds.yMin;
    public static float Top => Bounds.yMax;

    /// <summary>점이 플레이 영역 밖으로 margin 이상 벗어났는지</summary>
    public static bool IsOutside(Vector2 position, float margin = 1f)
    {
        Rect b = Bounds;
        return position.x < b.xMin - margin || position.x > b.xMax + margin ||
               position.y < b.yMin - margin || position.y > b.yMax + margin;
    }

    /// <summary>플레이 영역 안쪽(가장자리에서 padding만큼 들어온 곳)으로 위치를 제한</summary>
    public static Vector2 Clamp(Vector2 position, Vector2 padding)
    {
        Rect b = Bounds;
        position.x = Mathf.Clamp(position.x, b.xMin + padding.x, b.xMax - padding.x);
        position.y = Mathf.Clamp(position.y, b.yMin + padding.y, b.yMax - padding.y);
        return position;
    }

    /// <summary>플레이 영역 안의 비율 좌표(0~1)를 월드 좌표로</summary>
    public static Vector2 FromNormalized(float nx, float ny)
    {
        Rect b = Bounds;
        return new Vector2(Mathf.Lerp(b.xMin, b.xMax, nx), Mathf.Lerp(b.yMin, b.yMax, ny));
    }

    public static Vector2 FromNormalized(Vector2 n) => FromNormalized(n.x, n.y);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        cachedCamera = null;
        cachedFrame = -1;
        LayoutChanged = null;
    }
}
