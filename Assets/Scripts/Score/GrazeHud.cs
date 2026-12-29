using TMPro;
using UnityEngine;

/// <summary>왼쪽 패널의 GRAZE(탄 스치기) 횟수. 늘어날 때 살짝 튄다.</summary>
public class GrazeHud : MonoBehaviour
{
    public TMP_Text value;
    public Color idleColor = new Color(0.62f, 0.78f, 1f);
    public Color hotColor = Color.white;

    private int shown = -1;
    private float punch;

    private void Start()
    {
        if (value != null) value.color = Color.white;   // 색은 아래에서 CanvasRenderer로 입힘 (글자를 새로 만들지 않아 가벼움)
    }

    private void Update()
    {
        if (value == null) return;
        if (shown != ScoreKeeper.Graze)
        {
            if (shown >= 0) punch = 1f;
            shown = ScoreKeeper.Graze;
            value.SetText("{0}", shown);
        }
        CanvasRenderer ink = value.canvasRenderer;
        Color color = Color.Lerp(idleColor, hotColor, punch);
        if (ink.GetColor() != color) ink.SetColor(color);
        if (punch <= 0f) return;
        punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 5f);
        value.rectTransform.localScale = Vector3.one * (1f + 0.18f * punch);
    }
}
