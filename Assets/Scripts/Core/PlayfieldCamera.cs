using UnityEngine;

/// <summary>
/// 메인 카메라를 화면 가운데 3:4 세로 영역에만 그리도록 맞춘다.
/// 나머지 부분은 뒤쪽 카메라가 검게 지우고, 그 위에 양옆 패널 UI가 올라간다.
/// 창 크기가 바뀌면 자동으로 다시 맞춘다.
/// </summary>
[RequireComponent(typeof(Camera))]
[DisallowMultipleComponent]
public class PlayfieldCamera : MonoBehaviour
{
    private Camera cam;
    private Camera backdrop;
    private Vector2 lastScreenSize;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        CreateBackdrop();
    }

    private void OnEnable()
    {
        Playfield.LayoutChanged += Apply;
        Apply();
    }

    private void OnDisable()
    {
        Playfield.LayoutChanged -= Apply;
    }

    private void Update()
    {
        if (Playfield.ScreenSize != lastScreenSize)
            Playfield.RefreshLayout(); // → Apply (UI 배치도 함께 갱신)
    }

    private void Apply()
    {
        lastScreenSize = Playfield.ScreenSize;
        if (cam != null) cam.rect = Playfield.Viewport;
    }

    /// <summary>플레이 영역 바깥을 매 프레임 검게 지우는 카메라 (아무것도 그리지 않음)</summary>
    private void CreateBackdrop()
    {
        var go = new GameObject("BackdropCamera");
        go.transform.SetParent(transform, false);
        backdrop = go.AddComponent<Camera>();
        backdrop.clearFlags = CameraClearFlags.SolidColor;
        backdrop.backgroundColor = Color.black;
        backdrop.cullingMask = 0;
        backdrop.depth = cam.depth - 1f;
        backdrop.orthographic = true;
        backdrop.allowHDR = false;
        backdrop.allowMSAA = false;
    }
}
