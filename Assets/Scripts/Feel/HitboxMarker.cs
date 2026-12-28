using UnityEngine;

/// <summary>
/// 기체 한가운데의 피격 판정 표시. 이 점에 탄이 닿을 때만 맞는다.
/// 평소에는 은은하게, 저속 이동 중에는 또렷해지고 조준 고리가 돌며 나타난다.
/// </summary>
public class HitboxMarker : MonoBehaviour
{
    public SpriteRenderer dot;
    public SpriteRenderer ring;
    [Range(0f, 1f)] public float idleAlpha = 0.75f;
    public float ringSize = 1.5f;
    public float ringSpin = 120f;

    private PlayerController controller;
    private float focus;
    private Vector3 ringScale;

    private void Awake()
    {
        controller = GetComponentInParent<PlayerController>();
        ringScale = ring.transform.localScale;
    }

    private void LateUpdate()
    {
        focus = Mathf.MoveTowards(focus, controller != null && controller.Focused ? 1f : 0f, Time.deltaTime * 8f);
        bool show = !GameFlow.InCutscene;

        SetAlpha(dot, show ? Mathf.Lerp(idleAlpha, 1f, focus) : 0f);
        SetAlpha(ring, show ? focus * 0.85f : 0f);
        ring.transform.localScale = ringScale * Mathf.Lerp(ringSize, 1f, Ease.OutCubic(focus));
        ring.transform.Rotate(0f, 0f, ringSpin * Time.deltaTime);
    }

    private static void SetAlpha(SpriteRenderer sr, float alpha)
    {
        Color c = sr.color;
        c.a = alpha;
        sr.color = c;
        sr.enabled = alpha > 0.01f;
    }
}
