using System.Collections.Generic;
using UnityEngine;

/// <summary>적이 쏘는 탄막 모양</summary>
public enum EnemyAttack
{
    /// <summary>총구에서 정면으로 한 발씩</summary>
    Straight,
    /// <summary>플레이어를 향해 (count발을 spread 각도로 벌려서)</summary>
    Aimed,
    /// <summary>아래쪽 부채꼴</summary>
    Fan,
    /// <summary>사방으로 퍼지는 원형 (쏠 때마다 반 칸씩 돌아감)</summary>
    Ring,
}

/// <summary>
/// 일반 적: 화면 위에서 내려와 상단 구역을 좌우로 오가며 아래로 사격하고, 체력이 0이 되면 폭발한다.
/// 일반 스테이지에서는 처치 시 GameManager의 처치 수를 올린다 (보스 스테이지의 잡몹은 제외).
/// 편대형(SwarmEnemy)·돌진형(ChargerEnemy)·중장갑형(HeavyEnemy)은 이 클래스를 물려받아 움직임만 바꾼다.
/// </summary>
public class Enemy : MonoBehaviour, IDamageable
{
    [Header("이동")]
    [Tooltip("좌우 순찰 속도")]
    public float moveSpeed = 3f;
    [Tooltip("진입·방향 전환이 부드러운 정도 (작을수록 빠름)")]
    public float smoothTime = 0.12f;
    [Tooltip("화면 위에서 자리까지 내려오는 시간 (초)")]
    public float entryTime = 0.6f;
    [Tooltip("자리 잡을 높이 범위 (플레이 영역 비율, 아래~위)")]
    public Vector2 patrolHeight = new Vector2(0.58f, 0.9f);
    [Tooltip("위아래로 흔들리는 폭")]
    public float bobAmount = 0.25f;
    public float bobSpeed = 1.6f;
    [Tooltip("좌우 가장자리 여유")]
    public float edgePadding = 0.6f;
    [Tooltip("맞았을 때 위로 밀리는 거리")]
    public float hitKick = 0.12f;

    [Header("전투·체력")]
    public int maxHealth = 3;
    [Tooltip("사망 시 생성될 폭발 이펙트")]
    public GameObject explosionEffect;
    [Tooltip("발사할 총알 프리팹")]
    public GameObject bulletPrefab;
    [Tooltip("발사 간격 (초)")]
    public float fireRate = 2f;
    [Tooltip("탄막 모양")]
    public EnemyAttack attack = EnemyAttack.Straight;
    [Tooltip("한 번에 쏘는 탄 수 (난이도에 따라 늘고 줄어듦)")]
    public int shotCount = 3;
    [Tooltip("퍼지는 각도 (조준·부채꼴)")]
    public float shotSpread = 24f;
    public float shotSpeed = 4.5f;
    [Tooltip("이어서 쏘는 횟수와 그 간격 (초)")]
    public int burst = 1;
    public float burstInterval = 0.16f;
    [Tooltip("총알이 나가는 위치들")]
    public Transform[] firePoints;
    [Tooltip("기체에 부딪혔을 때 피해를 주는 반경 (월드 단위, 0이면 부딪혀도 피해 없음)")]
    public float contactRadius = 0f;

    [Header("처치")]
    [Tooltip("처치 점수 (콤보 배율이 곱해짐)")]
    public int scoreValue = 100;
    [Tooltip("쓰러질 때 흩어지는 코인 수")]
    public int gems = 2;
    [Tooltip("쓰러질 때 떨어뜨리는 아이템 (비워두면 없음)")]
    public GameObject dropItem;
    [Tooltip("폭발 연출의 크기 배율")]
    public float explosionScale = 1f;

    [Header("사운드")]
    public AudioClip deathSound;

    /// <summary>피해를 입을 때마다 호출 (피격 연출용)</summary>
    public event System.Action<float> Damaged;

    public bool IsAlive => currentHealth > 0;
    public float CurrentHealth => currentHealth;
    /// <summary>피해를 받지 않는 상태인지 (중간 보스의 등장·퇴장)</summary>
    protected virtual bool Shielded => false;
    /// <summary>화면 위에서 내려오는 중인지</summary>
    public virtual bool IsEntering => entering;

    /// <summary>지금 화면에 살아 있는 적의 수 (스포너가 한꺼번에 몰리지 않게 조절)</summary>
    public static int AliveCount => active.Count;
    /// <summary>나와 있는 적들 (보조 무기가 표적을 고를 때)</summary>
    public static IReadOnlyList<Enemy> All => active;
    private static readonly List<Enemy> active = new List<Enemy>();

    // 이보다 아래(플레이 영역 비율)에서는 쏘지 않음
    private const float LowestShot = 0.32f;

    private float currentHealth;
    private PlayerHealth player;
    private float fireTimer;
    private int burstLeft;
    private float burstTimer;
    private int volley;
    private bool entering = true;
    private Vector2 entryTarget;
    private Vector2 entryVelocity;
    private float baseY;
    private float direction;
    private float currentSpeedX;
    private float speedRef;
    private float bobPhase;
    private float kick;
    private float xp;               // 쓰러뜨리면 얻는 경험치 (무한 모드)
    private float frozenUntil;
    private float acid, acidUntil, nextAcid;
    private AbilityShot aura;

    // 정예의 체력·사격 간격·크기 배율
    private const float EliteHealth = 2.4f, EliteFire = 0.72f, EliteSize = 1.18f;

    /// <summary>정예: 붉은 빛을 두른 더 크고 단단하고 자주 쏘는 적 (무한 모드). 쓰러뜨리면 코인과 점수를 두 배로 준다</summary>
    public bool IsElite { get; private set; }

    /// <summary>정예로 만듦 (스포너가 만들자마자 호출)</summary>
    public void Promote()
    {
        IsElite = true;
        maxHealth = Mathf.RoundToInt(maxHealth * EliteHealth);
        fireRate *= EliteFire;
        if (shotCount > 1) shotCount += attack == EnemyAttack.Ring ? 4 : 2;
        scoreValue *= 2;
        gems = gems * 2 + 1;
        contactRadius *= EliteSize;
        transform.localScale *= EliteSize;
    }

    private void TickAura()
    {
        if (aura == null) aura = AbilityShot.Spawn(AbilityArt.Instance.eliteAura, transform.position, -1);
        aura.Age += Time.deltaTime;
        aura.Position = transform.position;
        aura.Turn(40f * Time.deltaTime);
        aura.Size((Radius * 2f + 0.9f) / aura.SpriteSize.x * (1f + 0.06f * Mathf.Sin(aura.Age * 6f)));
    }

    private void DropAura()
    {
        if (aura != null) aura.Despawn();
        aura = null;
    }

    // 부식은 이 간격으로 깎고, 마지막으로 맞은 뒤 이만큼 이어짐 (초)
    private const float AcidStep = 0.5f, AcidTime = 2.5f;
    // 한 마리가 주는 가장 많은 경험치 (중간 보스)
    private const float MaxXp = 60f;

    /// <summary>보조 무기가 맞았는지 재는 몸집 (월드 단위)</summary>
    public float Radius { get; private set; } = 0.5f;
    public float Health => currentHealth;
    /// <summary>보조 무기가 노릴 수 있는지: 살아 있고, 화면 안이고, 피해를 받음</summary>
    public bool Targetable => IsAlive && !Shielded && !Playfield.IsOutside(transform.position, 0f);
    /// <summary>얼어붙어 움직이지도 쏘지도 못하는지</summary>
    public bool IsFrozen => Time.time < frozenUntil;
    /// <summary>얼릴 수 있는지와 부식에 걸리는 정도 (중간 보스는 얼지 않고 덜 부식됨)</summary>
    protected virtual bool CanFreeze => true;
    protected virtual float AcidShare => 1f;
    /// <summary>FINISHER가 듣는 정도와, 쓰러질 때 되갚아 쏘는지 (중간 보스는 덜 듣고, 쏘지 않음)</summary>
    public virtual float FinishShare => 1f;
    protected virtual int RevengeShots => IsElite ? Endless.EliteRevenge : Endless.Revenge;

    private void OnEnable() => active.Add(this);
    private void OnDisable()
    {
        active.Remove(this);
        DropAura();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => active.Clear();

    /// <summary>유도탄이 따라갈 표적: 기체 앞쪽(좌우 Arsenal.SightWidth 안)에서 가장 가까운 적, 없으면 보스. 한자리에 가만히 있으면 없음</summary>
    public static Transform Nearest(Vector2 from)
    {
        if (Arsenal.IsIdle || PlayerHealth.Current == null) return null;
        float ship = PlayerHealth.Current.transform.position.x;
        Transform best = null;
        float bestDistance = float.MaxValue;
        foreach (Enemy e in active)
        {
            if (!e.IsAlive || Playfield.IsOutside(e.transform.position, 0f)) continue;
            Vector2 p = e.transform.position;
            float d = (p - from).sqrMagnitude;
            if (d < bestDistance && Mathf.Abs(p.x - ship) < Arsenal.SightWidth + e.Radius * 0.5f) { bestDistance = d; best = e.transform; }
        }
        Boss boss = Boss.Current;
        if (best == null && boss != null && boss.IsAlive && boss.HasEntered() && Mathf.Abs(boss.transform.position.x - ship) < Arsenal.SightWidth + 1f) best = boss.transform;
        return best;
    }

    protected virtual void Start()
    {
        DifficultySettings difficulty = Difficulty.Settings;
        xp = Mathf.Min(maxHealth, MaxXp);   // 웨이브만큼 단단해지기 전의 체력
        // 앞 스테이지는 아직 무기가 약하므로 적도 조금 덜 단단함
        maxHealth = Difficulty.Scale(maxHealth, difficulty.enemyHealth / Mathf.Sqrt(Difficulty.StageEase));
        moveSpeed *= difficulty.enemyMove;
        fireRate *= difficulty.fireInterval * Difficulty.StageEase;

        currentHealth = maxHealth;
        if (TryGetComponent(out Collider2D hull)) Radius = Mathf.Max(0.3f, (hull.bounds.extents.x + hull.bounds.extents.y) * 0.5f);
        fireTimer = fireRate * Random.Range(0.05f, 0.4f);

        float targetY = Mathf.Lerp(Playfield.Bottom, Playfield.Top, Random.Range(patrolHeight.x, patrolHeight.y));
        float targetX = Mathf.Clamp(transform.position.x, Playfield.Left + edgePadding, Playfield.Right - edgePadding);
        entryTarget = new Vector2(targetX, targetY);
        baseY = targetY;
        direction = Random.value < 0.5f ? -1f : 1f;
        bobPhase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        if (!IsAlive) return;
        kick = Mathf.MoveTowards(kick, 0f, 1.5f * Time.deltaTime);
        if (acid > 0f && Time.time >= nextAcid) Corrode();
        if (!IsAlive) return;
        if (!IsFrozen) Tick();
        if (contactRadius > 0f) CheckContact();
        if (IsElite && IsAlive) TickAura();
    }

    /// <summary>매 프레임의 움직임과 공격 (종류별로 바꿔 씀)</summary>
    protected virtual void Tick()
    {
        if (entering) Enter();
        else Patrol();

        // 화면 안에 들어온 뒤부터 사격
        if (entering && transform.position.y > Playfield.Top - 0.5f) return;

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            Shoot();
            fireTimer = fireRate;
        }
        TickBurst();
    }

    /// <summary>이어 쏘기의 나머지 발사</summary>
    private void TickBurst()
    {
        if (burstLeft <= 0) return;
        burstTimer -= Time.deltaTime;
        if (burstTimer > 0f) return;
        burstLeft--;
        burstTimer = burstInterval;
        FireOnce();
    }

    private void Enter()
    {
        Vector2 position = Vector2.SmoothDamp(transform.position, entryTarget, ref entryVelocity, entryTime * 0.35f);
        SetPosition(position);

        if ((position - entryTarget).sqrMagnitude < 0.0025f)
            entering = false;
    }

    private void Patrol()
    {
        float minX = Playfield.Left + edgePadding;
        float maxX = Playfield.Right - edgePadding;
        Vector2 position = transform.position;

        if (position.x >= maxX) direction = -1f;
        else if (position.x <= minX) direction = 1f;

        currentSpeedX = Mathf.SmoothDamp(currentSpeedX, direction * moveSpeed, ref speedRef, smoothTime * 3f);
        position.x = Mathf.Clamp(position.x + currentSpeedX * Time.deltaTime, minX, maxX);

        bobPhase += bobSpeed * Time.deltaTime;
        position.y = baseY + Mathf.Sin(bobPhase) * bobAmount + kick;
        SetPosition(position);
    }

    protected void SetPosition(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    /// <summary>앞(그림의 왼쪽)이 direction을 향하게 돌림</summary>
    protected void Face(Vector2 direction)
    {
        if (direction.sqrMagnitude < 0.0001f) return;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 180f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>살아 있는 플레이어 (없으면 null)</summary>
    protected PlayerHealth Player
    {
        get
        {
            if (player == null) player = FindAnyObjectByType<PlayerHealth>();
            return player != null && player.IsAlive ? player : null;
        }
    }

    /// <summary>몸으로 들이받기: 기체 중심이 반경 안에 들어오면 하트 하나를 깎고, 약한 적은 함께 터진다</summary>
    private void CheckContact()
    {
        PlayerHealth target = Player;
        if (target == null || target.IsInvulnerable) return;
        Vector2 offset = target.transform.position - transform.position;
        if (offset.sqrMagnitude > contactRadius * contactRadius) return;

        target.TakeDamage(1);
        OnRammed();
    }

    /// <summary>플레이어를 들이받은 뒤 (기본: 자신도 피해를 입음)</summary>
    protected virtual void OnRammed() => TakeDamage(3);

    /// <summary>공격 시작: 첫 발을 쏘고 나머지는 burstInterval 간격으로 이어짐</summary>
    protected virtual void Shoot()
    {
        FireOnce();
        burstLeft = burst - 1;
        burstTimer = burstInterval;
    }

    /// <summary>탄막 한 겹 (기체 옆이나 아래로 지나간 뒤에는 쏘지 않음)</summary>
    protected void FireOnce()
    {
        if (bulletPrefab == null || BulletPatterns.Crowded) return;
        Vector2 origin = MuzzlePosition;
        if (origin.y < Mathf.Lerp(Playfield.Bottom, Playfield.Top, LowestShot) || BulletPatterns.TooClose(origin, shotSpeed)) return;
        switch (attack)
        {
            case EnemyAttack.Aimed:
                PlayerHealth target = Player;
                float aim = target != null ? BulletPatterns.AngleTo(origin, target.transform.position) : BulletPatterns.Down;
                BulletPatterns.Spread(bulletPrefab, origin, aim, BulletPatterns.ScaleOdd(shotCount), shotSpread, shotSpeed);
                break;

            case EnemyAttack.Fan:
                BulletPatterns.Spread(bulletPrefab, origin, BulletPatterns.Down, BulletPatterns.Scale(shotCount), shotSpread, shotSpeed);
                break;

            case EnemyAttack.Ring:
                int count = BulletPatterns.Scale(shotCount);
                BulletPatterns.Ring(bulletPrefab, transform.position, count, (volley % 2) * 180f / count + BulletPatterns.Down, shotSpeed);
                break;

            default:
                if (firePoints == null || firePoints.Length == 0) Pool.Spawn(bulletPrefab, transform.position, transform.rotation);
                else
                    foreach (Transform point in firePoints)
                        if (point != null) Pool.Spawn(bulletPrefab, point.position, point.rotation);
                break;
        }
        volley++;
    }

    protected Vector2 MuzzlePosition =>
        firePoints != null && firePoints.Length == 1 && firePoints[0] != null ? firePoints[0].position : transform.position;

    /// <summary>얼림 (중간 보스는 얼지 않음). 얼었으면 true</summary>
    public bool Freeze(float seconds)
    {
        if (!CanFreeze || !IsAlive || IsEntering) return false;
        bool fresh = !IsFrozen;
        frozenUntil = Mathf.Max(frozenUntil, Time.time + seconds);
        return fresh;
    }

    /// <summary>부식시킴: 잠시 동안 1초마다 최대 체력의 rate만큼 깎임</summary>
    public void Corrode(float rate)
    {
        if (acid <= 0f) nextAcid = Time.time + AcidStep;
        acid = rate * AcidShare;
        acidUntil = Time.time + AcidTime;
    }

    private void Corrode()
    {
        nextAcid += AcidStep;
        if (Time.time > acidUntil) { acid = 0f; return; }
        float damage = maxHealth * acid * AcidStep;
        if (!Shielded) Abilities.Dealt[(int)AbilityId.Acid] += Mathf.Min(damage, currentHealth);
        Effects.Impact(transform.position + (Vector3)(Random.insideUnitCircle * (Radius * 0.7f)), new Color(0.55f, 1f, 0.25f));
        TakeDamage(damage);
    }

    public void TakeDamage(float damage)
    {
        if (!IsAlive || Shielded) return;

        currentHealth -= damage;
        kick = Mathf.Max(kick, hitKick * Mathf.Clamp01(damage / 1.5f));   // 조금씩 자주 깎이는 피해에는 덜 밀림
        Damaged?.Invoke(damage);
        if (currentHealth <= 0) Die();
    }

    protected virtual void Die()
    {
        Vector3 position = transform.position;
        if (explosionEffect != null)
        {
            GameObject blast = Pool.Spawn(explosionEffect, position, Quaternion.identity);
            if (!Mathf.Approximately(explosionScale, 1f) && blast.TryGetComponent(out ExplosionEffect2D effect))
                effect.SetSizeMultiplier(explosionScale);
        }
        Effects.Sparks(position, explosionScale);
        Effects.Shockwave(position, 1.8f * explosionScale, new Color(1f, 0.7f, 0.35f, 0.8f), 0.3f);
        CameraShake.Add(0.18f * explosionScale);
        if (deathSound != null) BGMManager.Instance?.PlaySFX(deathSound, Mathf.Clamp01(explosionScale));
        if (dropItem != null) Instantiate(dropItem, Playfield.Clamp(position, Vector2.one * 0.8f), Quaternion.identity);

        ScoreKeeper.AddKill(scoreValue, position);
        Abilities.AddXp(xp);
        ScoreGem.Burst(position, gems);
        Arsenal.OnKill(this);
        TakeRevenge();

        Remove();
    }

    /// <summary>무한 모드의 뒤쪽 웨이브: 쓰러지면서 탄을 되갚아 쏨 (얼어 있으면 쏘지 못함). 정예는 사방으로 터짐</summary>
    private void TakeRevenge()
    {
        int shots = Endless.Active ? RevengeShots : 0;
        Vector2 origin = transform.position;
        if (shots <= 0 || IsFrozen || bulletPrefab == null || BulletPatterns.Crowded || PlayerHealth.Current == null || Playfield.IsOutside(origin, 0f)) return;
        if (IsElite) BulletPatterns.Ring(bulletPrefab, origin, shots, Random.Range(0f, 360f), 2.6f);
        else BulletPatterns.Spread(bulletPrefab, origin, BulletPatterns.AngleTo(origin, PlayerHealth.Current.transform.position), shots, 12f * (shots - 1), 3.2f);
    }

    /// <summary>쓰러지지 않고 달아남 (점수 없이 라운드만 진행)</summary>
    protected void Retreat() => Remove();

    private void Remove()
    {
        DropAura();
        // 보스 스테이지의 잡몹은 스테이지 진행에 영향을 주지 않음
        if (BossGameManager.instance == null && GameManager.instance != null)
            GameManager.instance.OnEnemyKilled();

        Destroy(gameObject);
    }
}
