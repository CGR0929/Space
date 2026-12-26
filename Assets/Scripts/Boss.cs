using UnityEngine;

/// <summary>
/// 보스: 등장 연출 후 공격 패턴을 반복하고, 체력이 0이 되면 BossGameManager에 알린다.
/// </summary>
public class Boss : MonoBehaviour, IDamageable
{
    [Header("체력")]
    public int maxHealth = 100;
    private int currentHealth;

    [Header("등장")]
    [Tooltip("자리 잡을 위치 (플레이 영역 비율 좌표). 화면 위 바깥에서 내려온다")]
    public Vector2 targetPosition = new Vector2(0.5f, 0.84f);
    [Tooltip("화면 위쪽 경계에서 얼마나 위에서 출발할지")]
    public float spawnAbove = 3.5f;
    public float entrySpeed = 2f;
    private bool hasEntered;
    private Vector3 entryTarget;

    [Header("공격 패턴")]
    [Tooltip("다음 패턴까지의 대기 시간 (초)")]
    public float patternInterval = 1f;
    private float patternTimer;
    private int currentPattern;

    [Header("이펙트 및 탄환")]
    public GameObject explosionEffect;
    [Tooltip("패턴 순서대로 발사할 총알 프리팹")]
    public GameObject[] bulletPrefabs;
    public Transform[] firePoints;

    [Header("사운드")]
    public AudioClip deathSound;

    /// <summary>피해를 입을 때마다 호출 (피격 연출용)</summary>
    public event System.Action<int> Damaged;

    public bool IsAlive => currentHealth > 0;

    private void Start()
    {
        currentHealth = maxHealth;
        hasEntered = false;

        Vector2 target = Playfield.FromNormalized(targetPosition);
        entryTarget = new Vector3(target.x, target.y, transform.position.z);
        transform.position = new Vector3(target.x, Playfield.Top + spawnAbove, transform.position.z);
    }

    private void Update()
    {
        if (!IsAlive) return;

        if (!hasEntered)
        {
            transform.position = Vector3.MoveTowards(transform.position, entryTarget, entrySpeed * Time.deltaTime);
            if ((transform.position - entryTarget).sqrMagnitude < 0.0001f) hasEntered = true;
            return;
        }

        patternTimer += Time.deltaTime;
        if (patternTimer < patternInterval) return;
        patternTimer = 0f;

        if (bulletPrefabs == null || bulletPrefabs.Length == 0 || firePoints == null || firePoints.Length == 0) return;

        FirePattern(currentPattern);
        currentPattern = (currentPattern + 1) % bulletPrefabs.Length;
    }

    private void FirePattern(int index)
    {
        foreach (Transform point in firePoints)
        {
            // 발사 위치가 보스와 함께 회전해 있으므로 총알도 그 방향(아래)으로
            if (point != null) Pool.Spawn(bulletPrefabs[index], point.position, point.rotation);
        }
    }

    public bool HasEntered() => hasEntered;

    public void TakeDamage(int damage)
    {
        // 등장 중이거나 이미 쓰러졌으면 피해 없음
        if (!hasEntered || !IsAlive) return;

        currentHealth -= damage;
        Damaged?.Invoke(damage);
        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        currentHealth = 0;

        if (explosionEffect != null) Pool.Spawn(explosionEffect, transform.position, Quaternion.identity);
        if (deathSound != null) BGMManager.Instance?.PlaySFX(deathSound);

        // 처치 이후 진행(폭발 연출 → 엔딩 스토리 → 클리어 화면)은 BossGameManager가 담당
        if (BossGameManager.instance != null)
        {
            BossGameManager.instance.OnBossDefeated();
        }
        else
        {
            ClearUIManager clearUI = FindAnyObjectByType<ClearUIManager>();
            if (clearUI != null) clearUI.ShowClear();
        }

        Destroy(gameObject);
    }

    /// <summary>현재 체력 비율 (0~1)</summary>
    public float GetHealthPercent() => maxHealth <= 0 ? 0f : (float)currentHealth / maxHealth;
}
