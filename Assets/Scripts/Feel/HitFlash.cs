using UnityEngine;

/// <summary>
/// 피격 시 스프라이트를 잠깐 하얗게 번쩍이게 한다 (Space/SpriteFlash 셰이더 사용).
/// 같은 오브젝트의 Enemy·Boss가 피해를 입으면 자동으로 반응한다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class HitFlash : MonoBehaviour
{
    public Color flashColor = Color.white;
    [Tooltip("번쩍임이 사라지는 시간 (초)")]
    public float duration = 0.09f;
    [Tooltip("맞았을 때 번쩍이는 세기 (0~1). 계속 맞는 보스는 낮게")]
    [Range(0f, 1f)] public float hitStrength = 1f;

    // 화면을 크게 차지하는 적은 온몸이 하얘지면 눈이 아프므로 옅게 (그림 반지름이 이 범위일 때 1배 → BigShare배)
    private const float SmallSize = 0.4f, BigSize = 0.85f, BigShare = 0.32f;

    private static readonly int AmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int ColorId = Shader.PropertyToID("_FlashColor");
    private static Material flashMaterial;

    private SpriteRenderer spriteRenderer;
    private MaterialPropertyBlock block;
    private float timer;
    private float strength;

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        block = new MaterialPropertyBlock();

        if (flashMaterial == null) flashMaterial = Resources.Load<Material>("Materials/SpriteFlash");
        if (flashMaterial != null) spriteRenderer.sharedMaterial = flashMaterial;

        if (TryGetComponent(out Enemy enemy)) enemy.Damaged += OnDamaged;
        else if (TryGetComponent(out Boss boss)) boss.Damaged += OnDamaged;
        Vector2 half = spriteRenderer.bounds.extents;
        hitStrength = Mathf.Min(hitStrength, Mathf.Lerp(1f, BigShare, Mathf.InverseLerp(SmallSize, BigSize, Mathf.Max(half.x, half.y))));

        Apply(0f);
        enabled = false;
    }

    /// <summary>약한 총알일수록 옅게. 연사 무기를 맞는 동안 계속 하얗게 보이지 않도록 이미 더 밝으면 그대로 둠</summary>
    private void OnDamaged(float damage)
    {
        float amount = hitStrength * Mathf.Lerp(0.3f, 1f, damage / 3f);
        if (!enabled || amount >= Mathf.Clamp01(timer / duration) * strength + 0.15f) Flash(amount);
    }


    public void Flash(float amount = 1f)
    {
        strength = Mathf.Clamp01(amount);
        timer = duration;
        Apply(strength);
        enabled = true;
    }

    private void Update()
    {
        timer -= Time.unscaledDeltaTime;
        Apply(Mathf.Clamp01(timer / duration) * strength);
        if (timer <= 0f) enabled = false;
    }

    private void Apply(float amount)
    {
        spriteRenderer.GetPropertyBlock(block);
        block.SetFloat(AmountId, amount);
        block.SetColor(ColorId, flashColor);
        spriteRenderer.SetPropertyBlock(block);
    }
}
