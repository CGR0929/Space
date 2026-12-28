using UnityEngine;

/// <summary>
/// 아이템: 번개(필살기 레이저 충전), 총 강화(캡슐), 하트(잃은 목숨 하나 회복). 일정 시간이 지나면 사라진다.
/// 이미 가득 찬 것을 또 먹으면 점수로 바뀐다.
/// </summary>
public class SpecialItem : MonoBehaviour
{
    public enum ItemType { Lightning, WeaponUp, Heart }
    public ItemType type = ItemType.Lightning;
    public float lifetime = 5f;

    [Tooltip("기체 중심이 이 거리(월드) 안에 들어오면 획득. 피격 판정은 작지만 날개만 닿아도 먹을 수 있게")]
    public float pickupReach = 0.75f;

    [Tooltip("이미 가득 찼을 때 대신 받는 점수")]
    public int overflowScore = 300;
    [Tooltip("획득 시 효과음 (선택)")]
    public AudioClip pickupSound;

    /// <summary>남은 시간 비율 (1 → 0, 깜빡임 연출용)</summary>
    public float RemainingRatio => lifetime > 0f ? Mathf.Clamp01((despawnTime - Time.time) / lifetime) : 1f;

    private float despawnTime;
    private bool collected;
    private GameObject player;

    private void OnEnable()
    {
        collected = false;
        player = GameObject.FindGameObjectWithTag("Player");
        despawnTime = Time.time + lifetime;
    }

    private void Update()
    {
        if (Time.time >= despawnTime) Destroy(gameObject);
        else if (player != null && ((Vector2)(player.transform.position - transform.position)).sqrMagnitude < pickupReach * pickupReach)
            Collect(player);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) Collect(other.gameObject);
    }

    /// <summary>플레이어가 아이템을 먹음</summary>
    public void Collect(GameObject player)
    {
        if (collected || !player.TryGetComponent(out PlayerShooting shooter)) return;

        collected = true;
        switch (type)
        {
            case ItemType.Lightning:
                if (shooter.IsSpecialReady)
                {
                    // 필살기는 중첩되지 않음
                    Overflow();
                    break;
                }
                shooter.EnableSpecialAttack();
                if (player.TryGetComponent(out PlayerSpecialEnergy energy)) energy.GainEnergy();
                Narrator.Say("special", cooldown: 25f);
                break;
            case ItemType.WeaponUp:
                if (shooter.WeaponLevel == PlayerShooting.MaxWeaponLevel - 1) Narrator.Say("weapon_max", cooldown: 25f);
                shooter.UpgradeWeapon();
                BGMManager.Instance?.PlaySFX(ProceduralSfx.PowerUp, 0.55f);
                break;
            case ItemType.Heart:
                if (player.TryGetComponent(out PlayerHealth health) && !health.GainHeart()) Overflow();
                BGMManager.Instance?.PlaySFX(ProceduralSfx.HeartUp, 0.6f);
                break;
        }

        if (pickupSound != null) BGMManager.Instance?.PlaySFX(pickupSound);
        Collected?.Invoke(this);
        Destroy(gameObject);
    }

    private void Overflow() => ScoreKeeper.AddBonus(overflowScore, transform.position + Vector3.up * 0.6f);

    /// <summary>아이템을 먹었을 때 (획득 연출용)</summary>
    public static event System.Action<SpecialItem> Collected;
}
