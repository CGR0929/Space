using UnityEngine;

/// <summary>
/// 플레이 영역(카메라에 보이는 게임 화면)의 월드 좌표 경계를 제공한다.
/// 이동 제한, 적·아이템 생성 위치, 화면 밖 총알 회수에 사용한다.
/// </summary>
public static class Playfield
{
    private static Camera cachedCamera;
    private static Rect cachedBounds = new Rect(-8.89f, -5f, 17.78f, 10f);
    private static int cachedFrame = -1;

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
                    float width = height * cachedCamera.aspect;
                    Vector3 c = cachedCamera.transform.position;
                    cachedBounds = new Rect(c.x - width * 0.5f, c.y - height * 0.5f, width, height);
                }
            }
            return cachedBounds;
        }
    }

    /// <summary>테스트 캡처용: 0이 아니면 실제 화면 대신 이 크기를 기준으로 배치</summary>
    public static Vector2Int ScreenSizeOverride { get; set; }

    /// <summary>화면 크기가 바뀌었을 때 경계·배치를 즉시 다시 계산</summary>
    public static void RefreshLayout()
    {
        cachedFrame = -1;
        LayoutChanged?.Invoke();
    }

    /// <summary>배치를 다시 계산해야 할 때 호출 (화면 크기 변경 등)</summary>
    public static event System.Action LayoutChanged;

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
}
