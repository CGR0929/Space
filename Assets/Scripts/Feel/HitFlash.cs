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

        Apply(0f);
        enabled = false;
    }

    private void OnDamaged(int damage) => Flash(hitStrength);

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
