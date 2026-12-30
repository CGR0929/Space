using UnityEngine;

/// <summary>
/// 플레이어 사격: 지금 무기(Weapons)로 자동 연사, 총 강화(1~3단계), 필살기 레이저(Space·A).
/// 무기와 등급(I~IV), 강화 단계는 다음 라운드로 이어지고, 하트를 잃을 때마다 강화가 한 단계 내려간다 (강화 아이템으로 되찾음).
/// 다시 시작하면 라운드를 시작할 때의 무기와 단계로 돌아간다.
/// 저속 이동 중에는 탄이 가운데로 모여 한 점을 집중 공격한다.
/// </summary>
public class PlayerShooting : MonoBehaviour
{
    [Header("총알")]
    [Tooltip("무기별 총알 프리팹 (WeaponType 순서)")]
    public GameObject[] weaponBullets;
    public Transform firePoint;
    public Transform leftFirePoint;
    public Transform rightFirePoint;

    [Header("총 강화")]
    [Tooltip("이미 최대 단계일 때 강화 아이템을 먹으면 받는 점수")]
    public int maxedScore = 500;

    [Header("필살기 레이저")]
    public GameObject laserPrefab;
    public Transform laserFirePoint;

    [Header("사운드")]
    [Tooltip("기본 무기 발사음 (다른 무기는 코드로 만든 소리)")]
    [SerializeField] private AudioClip shootClip;

    /// <summary>총알을 쏠 때마다 총구마다 호출 (머즐 플래시 등 연출용)</summary>
    public event System.Action<Transform> Fired;
    /// <summary>레이저를 쏠 때 호출</summary>
    public event System.Action LaserFired;
    /// <summary>총 단계가 바뀔 때 호출 (이전, 현재)</summary>
    public event System.Action<int, int> WeaponChanged;
    /// <summary>무기 종류나 등급, 강화가 바뀔 때 호출</summary>
    public event System.Action<WeaponType> WeaponSwitched;

    public const int MaxWeaponLevel = Weapons.LevelCount;

    /// <summary>총 강화 단계 (1~3)</summary>
    public int WeaponLevel { get; private set; } = 1;
    public WeaponType Weapon { get; private set; }
    /// <summary>무기 등급 (1~4 = I~IV)</summary>
    public int Mark { get; private set; } = 1;
    public WeaponSpec Spec => Weapons.Get(Weapon);
    /// <summary>최고 등급에서 더한 공격력·공격 속도 강화 (0.15 = 15%). 무한 모드에서만 쌓이고 한 판이 끝나면 사라진다</summary>
    public float PowerBoost { get; private set; }
    public float SpeedBoost { get; private set; }
    /// <summary>강화로 커진 화력 배율</summary>
    public float BoostPower => (1f + PowerBoost) * (1f + SpeedBoost);
    /// <summary>강화 배율을 무기 이름 옆에 적는 글 (TMP)</summary>
    public string BoostLabel => BoostPower > 1.005f ? $"<size=62%><color=#FFE27A>x{BoostPower:0.0#}</color></size>" : "";
    public bool IsSpecialReady { get; private set; }

    // 이번 라운드를 시작할 때의 무기와 단계 (Retry하면 여기로)
    private static int stageStartLevel = 1;
    private static int stageStartMark = 1;
    private static WeaponType stageStartWeapon = WeaponType.Vulcan;

    // 끊긴 프레임 뒤에 한꺼번에 쏟아지지 않도록 한 프레임에 쏘는 횟수를 제한
    private const int MaxVolleysPerFrame = 4;
    // 공격 속도를 아무리 올려도 1초에 이보다 많은 총알은 만들지 않음 (폰에서도 느려지지 않게). 넘는 만큼은 한 발을 더 세게
    private const float MaxShotsPerSecond = 100f;
    // 저속 이동 중 탄이 퍼지는 정도
    private const float FocusSpread = 0.42f;

    private float nextFireTime;
    private int volleyCount;
    private float shotPower = 1f;
    private PlayerSpecialEnergy energy;
    private LaserBeam laser;
    private PlayerController controller;

    /// <summary>필살기 레이저를 쏘는 중인지</summary>
    public bool IsLaserFiring => laser != null && laser.IsFiring;

    private void Awake()
    {
        energy = GetComponent<PlayerSpecialEnergy>();
        controller = GetComponent<PlayerController>();
        Mark = stageStartMark;
        WeaponLevel = Mathf.Clamp(stageStartLevel, 1, MaxWeaponLevel);
        Weapon = stageStartWeapon;
        // 하트를 잃으면 총 강화가 한 단계 풀림: 강화 아이템을 다시 먹어야 되찾을 수 있음 (보호막·필살기로 막은 공격은 해당 없음)
        if (TryGetComponent(out PlayerHealth health)) health.Damaged += _ => LoseWeaponLevel(health.IsAlive);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => BeginRun();

    /// <summary>새 게임: 기본 무기 1단계부터 (연습 모드는 그 라운드에 어울리는 등급과 단계로 시작)</summary>
    public static void BeginRun(int mark = 1, int level = 1)
    {
        stageStartLevel = level;
        stageStartMark = mark;
        stageStartWeapon = WeaponType.Vulcan;
        Weapons.BeginRun();
    }

    /// <summary>다음 라운드로 무기와 단계를 이어 감 (라운드 클리어 때 GameManager가 호출)</summary>
    public void CarryToNextStage()
    {
        stageStartLevel = WeaponLevel;
        stageStartWeapon = Weapon;
        stageStartMark = Mark;
    }

    private void Start()
    {
        // 첫 발사 때 끊기지 않도록 총알을 미리 만들어 둠
        Pool.Prewarm(BulletPrefab, 24);
        Effects.Prewarm();
    }

    private GameObject BulletPrefab => (int)Weapon < weaponBullets.Length ? weaponBullets[(int)Weapon] : null;

    /// <summary>무기와 등급을 바꿈 (강화 단계는 그대로)</summary>
    public void SetWeapon(WeaponType type, int mark = 1, float powerBoost = 0f, float speedBoost = 0f)
    {
        mark = Mathf.Clamp(mark, 1, Weapons.MarkCount);
        if (Weapon == type && Mark == mark && PowerBoost == powerBoost && SpeedBoost == speedBoost) return;
        Weapon = type;
        Mark = mark;
        PowerBoost = powerBoost;
        SpeedBoost = speedBoost;
        nextFireTime = 0f;
        Pool.Prewarm(BulletPrefab, 24);
        WeaponSwitched?.Invoke(type);
    }

    private void Update()
    {
        if (Time.timeScale == 0f || GameFlow.InCutscene)
            return;

        // 레이저를 쏘는 동안에는 기본 사격을 멈춤
        if (!IsLaserFiring) HandleNormalFire();
        HandleSpecialFire();
    }

    private void HandleNormalFire()
    {
        if (Time.time < nextFireTime || BulletPrefab == null) return;

        WeaponSpec spec = Spec;
        int level = WeaponLevel - 1;
        int shots = spec.ShotsPerVolley(level, Mark);
        float wanted = spec.interval[level] / ((1f + SpeedBoost) * Abilities.Haste);
        float interval = Mathf.Max(wanted, (shots + Abilities.ExtraShots) / MaxShotsPerSecond);
        // 추가 탄(MULTI)은 총알이 늘어난 만큼 한 발을 나눠서, 무기와 상관없이 같은 비율로 강해지게 함
        shotPower = Weapons.EndlessPower(spec, Mark, level) * (1f + PowerBoost) * (interval / wanted)
            * Abilities.PowerOf(Abilities.GunFamily) * Abilities.PiercePower(spec.type == WeaponType.Lance || spec.marks[Mark - 1].pierce)
            * Abilities.MultiPower * shots / (shots + Abilities.ExtraShots);

        // 발사 간격이 한 프레임보다 짧을 수 있어(개틀링) 밀린 만큼 이어서 쏨
        nextFireTime = Mathf.Max(nextFireTime, Time.time - interval * (MaxVolleysPerFrame - 1));
        while (nextFireTime <= Time.time)
        {
            Volley(spec, level, Time.time - nextFireTime);
            nextFireTime += interval;
        }
    }

    /// <summary>한 번의 발사. late는 이미 지난 시간 (그만큼 앞에서 출발)</summary>
    private void Volley(WeaponSpec spec, int level, float late)
    {
        WeaponMark mark = spec.marks[Mark - 1];
        float focus = controller != null && controller.Focused ? FocusSpread : 1f;
        int shots = spec.shots[level] + mark.shots + Abilities.ExtraShots;
        float spread = spec.spread[level] * mark.spread * focus;
        volleyCount++;

        switch (spec.pattern)
        {
            case FirePattern.Parallel:
                for (int i = 0; i < shots; i++)
                {
                    float k = i - (shots - 1) * 0.5f;
                    Shoot(spec, level, firePoint, k * spec.spacing, -k * spread, late);
                }
                // 양옆 보조포
                for (int i = 1; i <= mark.sideShots; i++)
                {
                    float angle = mark.sideAngle * i * focus;
                    Shoot(spec, level, leftFirePoint, 0f, angle, late, mark.sidePower);
                    Shoot(spec, level, rightFirePoint, 0f, -angle, late, mark.sidePower);
                }
                Fired?.Invoke(firePoint);
                break;

            case FirePattern.Alternate:
                for (int i = 0; i < shots; i++)
                {
                    Transform point = (volleyCount + i) % 2 == 0 ? leftFirePoint : rightFirePoint;
                    Shoot(spec, level, point, 0f, Random.Range(-spread, spread), late);
                    Fired?.Invoke(point);
                }
                break;

            case FirePattern.Fan:
                for (int i = 0; i < shots; i++)
                    Shoot(spec, level, firePoint, 0f, spread * (0.5f - i / (float)(shots - 1)), late);
                Fired?.Invoke(firePoint);
                break;

            case FirePattern.Missiles:
                for (int i = 0; i < shots; i++)
                {
                    bool left = i % 2 == 0;
                    Shoot(spec, level, left ? leftFirePoint : rightFirePoint, 0f, spread * (1 + i / 2) * (left ? 1f : -1f), late);
                }
                Fired?.Invoke(leftFirePoint);
                Fired?.Invoke(rightFirePoint);
                break;
        }

        if (spec.shake > 0f) CameraShake.Add(spec.shake);
        if (volleyCount % spec.soundEvery == 0) PlayShotSound(spec);
    }

    private void Shoot(WeaponSpec spec, int level, Transform point, float offset, float angle, float late, float power = 1f)
    {
        if (point == null) return;
        // 바깥 줄일수록 조금 뒤에서 나가 화살촉 모양이 되게
        Vector3 position = point.position + Vector3.right * offset + Vector3.down * (Mathf.Abs(offset) * 0.35f);
        GameObject go = Pool.Spawn(BulletPrefab, position, point.rotation * Quaternion.Euler(0f, 0f, angle));
        if (go != null && go.TryGetComponent(out PlayerBulletController2D bullet))
        {
            WeaponMark mark = spec.marks[Mark - 1];
            float splash = spec.splash[level] + mark.splash;
            bullet.Launch(spec.damage[level] * mark.power * power * shotPower, splash, late, mark.pierce, mark.size, mark.fragments, Abilities.ExtraPierce);
        }
    }

    private void PlayShotSound(WeaponSpec spec)
    {
        AudioClip clip = spec.type == WeaponType.Vulcan ? shootClip : ProceduralSfx.Shot(spec.type);
        if (clip != null) BGMManager.Instance?.PlaySFX(clip, spec.volume);
    }

    private void HandleSpecialFire()
    {
        if (!IsSpecialReady || !GameInput.SpecialPressed || laser != null) return;

        IsSpecialReady = false;
        ScoreKeeper.OnSpecialUsed();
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

    /// <summary>맞아서 총 강화가 한 단계 내려감 (이미 1단계면 그대로)</summary>
    private void LoseWeaponLevel(bool announce)
    {
        if (WeaponLevel <= 1) return;
        SetWeaponLevel(WeaponLevel - 1);
        if (!announce) return;
        ScorePopup.ShowText(transform.position + Vector3.up * 0.7f, "POWER DOWN", new Color(1f, 0.42f, 0.36f));
        BGMManager.Instance?.PlaySFX(ProceduralSfx.PowerDown, 0.5f);
    }

    private void SetWeaponLevel(int level)
    {
        int previous = WeaponLevel;
        WeaponLevel = Mathf.Clamp(level, 1, MaxWeaponLevel);
        if (WeaponLevel != previous) WeaponChanged?.Invoke(previous, WeaponLevel);
    }
}
