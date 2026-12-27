using UnityEngine;

/// <summary>
/// 일반 적: 화면 위에서 내려와 상단 구역을 좌우로 오가며 아래로 사격하고, 체력이 0이 되면 폭발한다.
/// 일반 스테이지에서는 처치 시 GameManager의 처치 수를 올린다 (보스 스테이지의 잡몹은 제외).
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
    [Tooltip("총알이 나가는 위치들")]
    public Transform[] firePoints;

    [Header("사운드")]
    public AudioClip deathSound;

    /// <summary>피해를 입을 때마다 호출 (피격 연출용)</summary>
    public event System.Action<int> Damaged;

    public bool IsAlive => currentHealth > 0;
    public int CurrentHealth => currentHealth;
    /// <summary>화면 위에서 내려오는 중인지</summary>
    public bool IsEntering => entering;

    private int currentHealth;
    private float fireTimer;
    private bool entering = true;
    private Vector2 entryTarget;
    private Vector2 entryVelocity;
    private float baseY;
    private float direction;
    private float currentSpeedX;
    private float speedRef;
    private float bobPhase;
    private float kick;

    private void Start()
    {
        DifficultySettings difficulty = Difficulty.Settings;
        maxHealth = Difficulty.Scale(maxHealth, difficulty.enemyHealth);
        moveSpeed *= difficulty.enemyMove;
        fireRate *= difficulty.fireInterval;

        currentHealth = maxHealth;
        fireTimer = fireRate * Random.Range(0.6f, 1f);

        float targetY = Mathf.Lerp(Playfield.Bottom, Playfield.Top, Random.Range(patrolHeight.x, patrolHeight.y));
        float targetX = Mathf.Clamp(transform.position.x, Playfield.Left + edgePadding, Playfield.Right - edgePadding);
        entryTarget = new Vector2(targetX, targetY);
        baseY = targetY;
        direction = Random.value < 0.5f ? -1f : 1f;
        bobPhase = Random.value * Mathf.PI * 2f;
    }

    private void Update()
    {
        kick = Mathf.MoveTowards(kick, 0f, 1.5f * Time.deltaTime);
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

    private void SetPosition(Vector2 position)
    {
        transform.position = new Vector3(position.x, position.y, transform.position.z);
    }

    private void Shoot()
    {
        if (bulletPrefab == null) return;

        if (firePoints != null && firePoints.Length > 0)
        {
            foreach (Transform point in firePoints)
            {
                if (point != null) Pool.Spawn(bulletPrefab, point.position, point.rotation);
            }
        }
        else
        {
            Pool.Spawn(bulletPrefab, transform.position, transform.rotation);
        }
    }

    public void TakeDamage(int damage)
    {
        if (!IsAlive) return;

        currentHealth -= damage;
        kick = hitKick;
        Damaged?.Invoke(damage);
        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        Vector3 position = transform.position;
        if (explosionEffect != null) Pool.Spawn(explosionEffect, position, Quaternion.identity);
        Effects.Sparks(position);
        Effects.Shockwave(position, 1.8f, new Color(1f, 0.7f, 0.35f, 0.8f), 0.3f);
        CameraShake.Add(0.18f);
        if (deathSound != null) BGMManager.Instance?.PlaySFX(deathSound);

        // 보스 스테이지의 잡몹은 스테이지 진행에 영향을 주지 않음
        if (BossGameManager.instance == null && GameManager.instance != null)
            GameManager.instance.OnEnemyKilled();

        Destroy(gameObject);
    }
}
