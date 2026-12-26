using UnityEngine;

/// <summary>
/// 스프라이트 하나가 커지면서 사라지는 효과 (퍼지는 고리, 순간 빛).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class ShockwaveEffect : MonoBehaviour
{
    [Tooltip("시작 크기 비율 (최종 크기 대비)")]
    public float startScale = 0.15f;

    private SpriteRenderer spriteRenderer;
    private Color color;
    private float size;
    private float duration;
    private float time;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    public void Play(float finalSize, Color tint, float seconds)
    {
        size = finalSize;
        color = tint;
        duration = Mathf.Max(0.01f, seconds);
        time = 0f;
        Apply(0f);
    }

    private void Update()
    {
        // 슬로 모션 중에도 일정하게 보이도록 실제 시간 기준
        time += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(time / duration);
        Apply(t);
        if (t >= 1f) Pool.Despawn(gameObject);
    }

    private void Apply(float t)
    {
        float s = size * Mathf.Lerp(startScale, 1f, Ease.OutCubic(t));
        transform.localScale = new Vector3(s, s, 1f);
        Color c = color;
        c.a *= 1f - Ease.InQuad(t);
        spriteRenderer.color = c;
    }
}
