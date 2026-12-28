using UnityEngine;

/// <summary>
/// 아이템 연출: 튀어나오듯 등장 → 둥실거림과 빛 맥동 → 사라지기 전 깜빡임 → 먹으면 반짝임.
/// </summary>
[RequireComponent(typeof(SpecialItem))]
public class ItemFeel : MonoBehaviour
{
    [Tooltip("뒤에서 빛나는 스프라이트 (선택)")]
    public SpriteRenderer glow;
    public Color glowColor = new Color(1f, 0.85f, 0.3f, 1f);

    public float bobHeight = 0.12f;
    public float bobSpeed = 2.4f;
    public float popTime = 0.35f;
    [Tooltip("남은 시간이 이 비율 아래로 떨어지면 깜빡이기 시작")]
    public float blinkBelow = 0.35f;

    private SpecialItem item;
    private SpriteRenderer spriteRenderer;
    private Vector3 baseScale;
    private float time;

    private void Awake()
    {
        item = GetComponent<SpecialItem>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
    }

    private void OnEnable()
    {
        SpecialItem.Collected += OnCollected;
        time = 0f;
        transform.localScale = Vector3.zero;
    }

    private void OnDisable()
    {
        SpecialItem.Collected -= OnCollected;
    }

    // SpecialItem이 위치를 옮긴 다음에 둥실거림을 더함
    private void LateUpdate()
    {
        time += Time.deltaTime;

        float pop = popTime > 0f ? Mathf.Clamp01(time / popTime) : 1f;
        transform.localScale = baseScale * Ease.OutBack(pop);
        transform.position = new Vector3(item.Anchor.x, item.Anchor.y, transform.position.z) + Vector3.up * (Mathf.Sin(time * bobSpeed) * bobHeight);

        bool visible = true;
        float remaining = item.RemainingRatio;
        if (remaining < blinkBelow)
        {
            // 끝에 가까울수록 빠르게 깜빡임
            float frequency = Mathf.Lerp(12f, 4f, remaining / blinkBelow);
            visible = Mathf.Sin(time * frequency * Mathf.PI * 2f) > -0.2f;
        }
        if (spriteRenderer != null) spriteRenderer.enabled = visible;

        if (glow != null)
        {
            glow.enabled = visible;
            Color c = glowColor;
            c.a *= 0.45f + 0.25f * Mathf.Sin(time * 5f);
            glow.color = c;
        }
    }

    private void OnCollected(SpecialItem collected)
    {
        if (collected != item) return;
        Effects.Pickup(transform.position, glowColor);
        Effects.Glow(transform.position, 2.4f, glowColor, 0.25f);
    }
}
