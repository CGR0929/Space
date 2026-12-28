using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 패널 뒤의 별 배경. 가로 화면에서는 씬에 정해 둔 부분을 보여주고,
/// 세로 화면의 납작한 막대에서는 별이 찌그러지지 않게 막대 크기만큼만 잘라 보여준다.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class PanelSky : MonoBehaviour
{
    // 배경 그림의 도트 수와, 세로 화면에서 도트 하나의 크기 (캔버스 단위)
    private static readonly Vector2 Dots = new Vector2(1328f, 440f);
    private const float DotSize = 3.5f;

    private RawImage image;
    private Rect landscape;

    private void Awake()
    {
        image = GetComponent<RawImage>();
        landscape = image.uvRect;
        Apply();
    }

    private void OnRectTransformDimensionsChange() => Apply();

    private void Apply()
    {
        if (image == null) return;
        Vector2 size = ((RectTransform)transform).rect.size / DotSize;
        image.uvRect = Playfield.IsPortrait
            ? new Rect(landscape.x, 0.2f, size.x / Dots.x, size.y / Dots.y)
            : landscape;
    }
}
