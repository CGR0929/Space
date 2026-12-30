using UnityEngine;

/// <summary>
/// 아이템: 번개(필살기 게이지를 한 번에 채움, 아주 드묾), 총 강화(캡슐), 하트(잃은 목숨 하나 회복).
/// 위에서 천천히 떨어지고, 기체가 가까이 가거나 회수선(ItemLine) 위로 올라가면 빨려 온다. 바닥 아래로 내려가면 놓친 것.
/// 이미 가득 찬 것을 또 먹으면 점수로 바뀐다.
/// </summary>
public class SpecialItem : MonoBehaviour
{
    public enum ItemType { Lightning, WeaponUp, Heart }
    public ItemType type = ItemType.Lightning;

    [Header("움직임 (월드 단위)")]
    public float fallSpeed = 1.25f;
    [Tooltip("이 거리 안에 들어오면 기체로 빨려 옴")]
    public float magnetRange = 1.7f;
    public float homingSpeed = 13f;
    [Tooltip("기체 중심이 이 거리 안에 들어오면 획득. 피격 판정은 작지만 날개만 닿아도 먹을 수 있게")]
    public float pickupReach = 0.75f;

    [Tooltip("이미 가득 찼을 때 대신 받는 점수")]
    public int overflowScore = 300;
    [Tooltip("획득 시 효과음 (선택)")]
    public AudioClip pickupSound;

    /// <summary>화면에 떨어지고 있는 아이템 수</summary>
    public static int ActiveCount { get; private set; }

    /// <summary>둥실거림을 뺀 실제 위치 (연출은 ItemFeel이 더함)</summary>
    public Vector2 Anchor { get; private set; }

    /// <summary>놓치기까지 남은 정도 (1 → 0, 바닥에 가까워지면 깜빡임)</summary>
    public float RemainingRatio => Mathf.Clamp01((Anchor.y - Playfield.Bottom + 0.5f) / 6f);

    private bool collected;
    private bool homing;
    private float speed;

    private void OnEnable()
    {
        ActiveCount++;
        collected = homing = false;
        speed = 0f;
        Anchor = transform.position;
    }

    private void OnDisable() => ActiveCount--;

    private void Update()
    {
        float dt = Time.deltaTime;
        PlayerHealth player = PlayerHealth.Current;
        if (player != null)
        {
            Vector2 target = player.transform.position;
            float distance = (target - Anchor).magnitude;
            if (distance < pickupReach)
            {
                Collect(player.gameObject);
                return;
            }
            if (distance < magnetRange * Abilities.MagnetReach || ItemLine.Collecting) homing = true;
            if (homing)
            {
                speed = Mathf.MoveTowards(speed, homingSpeed, homingSpeed * 2.5f * dt);
                Anchor = Vector2.MoveTowards(Anchor, target, speed * dt);
            }
        }

        if (!homing || player == null) Anchor += Vector2.down * (fallSpeed * dt);
        transform.position = new Vector3(Anchor.x, Anchor.y, transform.position.z);
        if (Anchor.y < Playfield.Bottom - 0.5f) Destroy(gameObject);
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
                if (player.TryGetComponent(out PlayerSpecialEnergy energy)) energy.GainEnergy();
                else shooter.EnableSpecialAttack();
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

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => ActiveCount = 0;
}
