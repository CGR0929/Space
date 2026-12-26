using UnityEngine;

/// <summary>
/// 아이템: 번개(필살기 레이저 충전) 또는 듀얼샷. 일정 시간이 지나면 사라진다.
/// </summary>
public class SpecialItem : MonoBehaviour
{
    public enum ItemType { Lightning, DualShot }
    public ItemType type = ItemType.Lightning;
    public float lifetime = 5f;

    [Tooltip("획득 시 효과음 (선택)")]
    public AudioClip pickupSound;

    /// <summary>남은 시간 비율 (1 → 0, 깜빡임 연출용)</summary>
    public float RemainingRatio => lifetime > 0f ? Mathf.Clamp01((despawnTime - Time.time) / lifetime) : 1f;

    private float despawnTime;
    private bool collected;

    private void OnEnable()
    {
        collected = false;
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {
        if (Time.time >= despawnTime) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player")) return;
        if (!other.TryGetComponent(out PlayerShooting shooter)) return;

        collected = true;
        switch (type)
        {
            case ItemType.Lightning:
                shooter.EnableSpecialAttack();
                if (other.TryGetComponent(out PlayerSpecialEnergy energy)) energy.GainEnergy();
                break;
            case ItemType.DualShot:
                shooter.EnableDualShot();
                break;
        }

        if (pickupSound != null) BGMManager.Instance?.PlaySFX(pickupSound);
        Collected?.Invoke(this);
        Destroy(gameObject);
    }

    /// <summary>아이템을 먹었을 때 (획득 연출용)</summary>
    public static event System.Action<SpecialItem> Collected;
}
