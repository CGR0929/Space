using UnityEngine;

/// <summary>
/// 플레이어 사격: 자동 연사, 총 강화(1줄 → 2줄 → 3줄), 필살기 레이저(Space·A).
/// 강화는 다음 라운드로 이어지고 맞으면 한 단계 내려간다. 다시 시작하면 라운드를 시작할 때의 단계로 돌아간다.
/// </summary>
public class PlayerShooting : MonoBehaviour
{
    [Header("총알")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    [Tooltip("단계별 발사 간격 (초): 1줄, 2줄, 3줄")]
    public float[] fireRates = { 0.25f, 0.32f, 0.36f };

    [Header("총 강화")]
    public Transform leftFirePoint;
    public Transform rightFirePoint;
    [Tooltip("3단계에서 양옆 총알이 벌어지는 각도 (도)")]
    public float sideAngle = 4f;
    [Tooltip("이미 최대 단계일 때 강화 아이템을 먹으면 받는 점수")]
    public int maxedScore = 500;

    [Header("필살기 레이저")]
    public GameObject laserPrefab;
    public Transform laserFirePoint;

    [Header("사운드")]
    [SerializeField] private AudioClip shootClip;
    [SerializeField, Range(0f, 1f)] private float shootVolume = 0.6f;

    /// <summary>총알을 쏠 때마다 호출 (머즐 플래시 등 연출용)</summary>
    public event System.Action<Transform> Fired;
    /// <summary>레이저를 쏠 때 호출</summary>
    public event System.Action LaserFired;

    /// <summary>총 단계가 바뀔 때 호출 (이전, 현재)</summary>
    public event System.Action<int, int> WeaponChanged;

    public const int MaxWeaponLevel = 3;
    /// <summary>총 단계 (1~3)</summary>
    public int WeaponLevel { get; private set; } = 1;
    public bool IsSpecialReady { get; private set; }

    // 이번 라운드를 시작할 때의 단계 (Retry하면 여기로)
    private static int stageStartLevel = 1;

    private float nextFireTime;
    private PlayerSpecialEnergy energy;
    private LaserBeam laser;

    private void Awake()
    {
        energy = GetComponent<PlayerSpecialEnergy>();
        WeaponLevel = Mathf.Clamp(stageStartLevel, 1, MaxWeaponLevel);
        if (TryGetComponent(out PlayerHealth health)) health.Damaged += _ => SetWeaponLevel(WeaponLevel - 1);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => stageStartLevel = 1;

    /// <summary>새 게임을 시작할 때 1단계로</summary>
    public static void BeginRun() => stageStartLevel = 1;

    /// <summary>다음 라운드로 총 단계를 이어 감 (라운드 클리어 때 GameManager가 호출)</summary>
    public void CarryToNextStage() => stageStartLevel = WeaponLevel;

    private void Start()
    {
        // 첫 발사 때 끊기지 않도록 총알을 미리 만들어 둠
        Pool.Prewarm(bulletPrefab, 12);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || GameFlow.InCutscene)
            return;

        // 레이저를 쏘는 동안에는 기본 사격을 멈춤
        if (laser == null || !laser.IsFiring) HandleNormalFire();
        HandleSpecialFire();
    }

    private void HandleNormalFire()
    {
        if (Time.time < nextFireTime || bulletPrefab == null) return;
        nextFireTime = Time.time + fireRates[Mathf.Clamp(WeaponLevel, 1, fireRates.Length) - 1];

        // 1단계: 가운데 / 2단계: 양옆 / 3단계: 가운데 + 살짝 벌어지는 양옆
        if (WeaponLevel != 2) Fire(firePoint, 0f);
        if (WeaponLevel >= 2)
        {
            float angle = WeaponLevel >= 3 ? sideAngle : 0f;
            Fire(leftFirePoint, angle);
            Fire(rightFirePoint, -angle);
        }

        if (shootClip != null) BGMManager.Instance?.PlaySFX(shootClip, shootVolume);
    }

    private void Fire(Transform point, float angle)
    {
        if (point == null) return;
        Pool.Spawn(bulletPrefab, point.position, point.rotation * Quaternion.Euler(0f, 0f, angle));
        Fired?.Invoke(point);
    }

    private void HandleSpecialFire()
    {
        if (!IsSpecialReady || !GameInput.SpecialPressed || laser != null) return;

        IsSpecialReady = false;
        if (energy != null) energy.ConsumeEnergy();

        if (laserPrefab != null && laserFirePoint != null)
        {
            GameObject go = Instantiate(laserPrefab, laserFirePoint.position, laserFirePoint.rotation);
            if (go.TryGetComponent(out laser)) laser.Begin(laserFirePoint);
        }
        LaserFired?.Invoke();
    }

    public void EnableSpecialAttack() => IsSpecialReady = true;

    /// <summary>총 강화 아이템: 한 단계 올림. 이미 최대면 점수로 바꿔 줌</summary>
    public void UpgradeWeapon()
    {
        if (WeaponLevel >= MaxWeaponLevel)
        {
            ScoreKeeper.AddBonus(maxedScore, transform.position + Vector3.up * 0.9f);
            return;
        }
        SetWeaponLevel(WeaponLevel + 1);
    }

    private void SetWeaponLevel(int level)
    {
        int previous = WeaponLevel;
        WeaponLevel = Mathf.Clamp(level, 1, MaxWeaponLevel);
        if (WeaponLevel != previous) WeaponChanged?.Invoke(previous, WeaponLevel);
    }
}
