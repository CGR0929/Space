using UnityEngine;

/// <summary>
/// 플레이어 사격: 자동 연사, 듀얼샷 아이템(일정 시간 2발), 필살기 레이저(Space·A).
/// </summary>
public class PlayerShooting : MonoBehaviour
{
    [Header("총알")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float fireRate = 0.25f;

    [Header("듀얼샷")]
    public Transform leftFirePoint;
    public Transform rightFirePoint;
    [Tooltip("듀얼샷 지속 시간 (초)")]
    public float dualShotDuration = 10f;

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

    public bool IsDualShotActive => dualShotTimer > 0f;
    public bool IsSpecialReady { get; private set; }

    private float nextFireTime;
    private float dualShotTimer;
    private PlayerSpecialEnergy energy;
    private LaserBeam laser;

    private void Awake()
    {
        energy = GetComponent<PlayerSpecialEnergy>();
    }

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

        if (dualShotTimer > 0f) dualShotTimer -= Time.deltaTime;
    }

    private void HandleNormalFire()
    {
        if (Time.time < nextFireTime || bulletPrefab == null) return;
        nextFireTime = Time.time + fireRate;

        if (IsDualShotActive && leftFirePoint != null && rightFirePoint != null)
        {
            Fire(leftFirePoint);
            Fire(rightFirePoint);
        }
        else if (firePoint != null)
        {
            Fire(firePoint);
        }

        if (shootClip != null) BGMManager.Instance?.PlaySFX(shootClip, shootVolume);
    }

    private void Fire(Transform point)
    {
        Pool.Spawn(bulletPrefab, point.position, point.rotation);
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

    public void EnableDualShot() => dualShotTimer = dualShotDuration;
}
