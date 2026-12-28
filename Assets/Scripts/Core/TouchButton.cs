using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 게임 화면 위의 터치 버튼 (필살기, 일시정지, 스토리 건너뛰기). 손가락이 닿는 순간 TouchControls가 눌림을 알려준다.
/// uGUI 버튼과 달리 다른 손가락으로 기체를 움직이는 중에도 바로 반응한다.
/// </summary>
public class TouchButton : MonoBehaviour
{
    public enum Kind { Special, Pause, Skip }

    public Kind kind;
    [Tooltip("그림보다 이만큼 바깥까지 눌린 것으로 봄 (캔버스 단위)")]
    public float padding = 24f;
    [Tooltip("눌렀을 때 커졌다 돌아오는 그림 (비워두면 없음)")]
    public RectTransform visual;

    /// <summary>지금 켜져 있는 버튼들</summary>
    public static readonly List<TouchButton> All = new List<TouchButton>();

    private float punch;

    private void OnEnable() => All.Add(this);

    private void OnDisable()
    {
        All.Remove(this);
        if (punch > 0f && visual != null) visual.localScale = Vector3.one;
        punch = 0f;
    }

    public bool Contains(Vector2 screenPoint)
    {
        var rectTransform = (RectTransform)transform;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPoint, null, out Vector2 local)) return false;
        Rect rect = rectTransform.rect;
        return local.x > rect.xMin - padding && local.x < rect.xMax + padding &&
               local.y > rect.yMin - padding && local.y < rect.yMax + padding;
    }

    public void Punch() => punch = 1f;

    private void Update()
    {
        if (punch <= 0f || visual == null) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 5f);
        visual.localScale = Vector3.one * (1f - 0.16f * punch);
    }
}
