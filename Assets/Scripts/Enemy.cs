using UnityEngine;

/// <summary>
/// 일반 적: 이동 범위 안을 오가며 주기적으로 사격하고, 체력이 0이 되면 폭발한다.
/// 일반 스테이지에서는 처치 시 GameManager의 처치 수를 올린다 (보스 스테이지의 잡몹은 제외).
/// </summary>
public class Enemy : MonoBehaviour, IDamageable
{
    [Header("이동")]
    public float moveSpeed = 3f;
    public float minY = -4f;
    public float maxY = 4f;
    public float minX = -8f;
    public float maxX = 8f;
    public float smoothTime = 0.12f;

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

    private int currentHealth;
    private float fireTimer;
    private bool movingUp = true;
    private bool movingRight = true;
    private Vector3 currentVelocity;
    private Vector3 velocityRef;

    private void Start()
    {
        currentHealth = maxHealth;
        fireTimer = fireRate;
    }

    private void Update()
    {
        Move();

        fireTimer -= Time.deltaTime;
        if (fireTimer <= 0f)
        {
            Shoot();
            fireTimer = fireRate;
        }
    }

    private void Move()
    {
        Vector3 targetVelocity = new Vector3(movingRight ? 1f : -1f, movingUp ? 1f : -1f, 0f) * moveSpeed;
        currentVelocity = Vector3.SmoothDamp(currentVelocity, targetVelocity, ref velocityRef, smoothTime);

        Vector3 position = transform.position + currentVelocity * Time.deltaTime;
        position.x = Mathf.Clamp(position.x, minX, maxX);
        position.y = Mathf.Clamp(position.y, minY, maxY);
        transform.position = position;

        if (movingUp && position.y >= maxY) movingUp = false;
        else if (!movingUp && position.y <= minY) movingUp = true;

        if (movingRight && position.x >= maxX) movingRight = false;
        else if (!movingRight && position.x <= minX) movingRight = true;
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
        Damaged?.Invoke(damage);
        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        if (explosionEffect != null) Pool.Spawn(explosionEffect, transform.position, Quaternion.identity);
        if (deathSound != null) BGMManager.Instance?.PlaySFX(deathSound);

        // 보스 스테이지의 잡몹은 스테이지 진행에 영향을 주지 않음
        if (BossGameManager.instance == null && GameManager.instance != null)
            GameManager.instance.OnEnemyKilled();

        Destroy(gameObject);
    }
}
