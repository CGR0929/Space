using System.Collections;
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

    [Header("처치 연출")]
    [Tooltip("연쇄 폭발이 이어지는 시간 (실제 시간, 초). BossGameManager의 엔딩 대기보다 짧아야 함")]
    public float deathChainDuration = 1f;
    [Tooltip("연쇄 폭발 동안의 시간 배율 (슬로 모션)")]
    public float deathSlowMotion = 0.3f;
    [Tooltip("연쇄 폭발 하나의 크기 배율 (최소~최대, 폭발 프리팹 크기 기준)")]
    public Vector2 chainExplosionSize = new Vector2(0.16f, 0.3f);
    [Tooltip("마지막 큰 폭발의 크기 배율")]
    public float finalExplosionSize = 0.85f;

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
        foreach (Collider2D c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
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

        StartCoroutine(DeathSequence());
    }

    /// <summary>슬로 모션 속 연쇄 폭발 → 큰 폭발과 번쩍임 후 사라짐</summary>
    private IEnumerator DeathSequence()
    {
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        HitFlash flash = GetComponent<HitFlash>();
        Bounds area = sr != null ? sr.bounds : new Bounds(transform.position, Vector3.one * 3f);
        Vector3 basePosition = transform.position;

        bool slowMotion = Mathf.Approximately(Time.timeScale, 1f);
        if (slowMotion) Time.timeScale = deathSlowMotion;
        ScreenFlash.Flash(Color.white, 0.5f, 0.2f);

        float elapsed = 0f;
        int count = 0;
        while (elapsed < deathChainDuration)
        {
            Vector3 p = new Vector3(
                Random.Range(area.min.x, area.max.x) * 0.7f + area.center.x * 0.3f,
                Random.Range(area.min.y, area.max.y) * 0.7f + area.center.y * 0.3f,
                basePosition.z - 0.1f);
            SpawnExplosion(p, Random.Range(chainExplosionSize.x, chainExplosionSize.y));
            Effects.Sparks(p, 0.8f);
            CameraShake.Add(0.22f);
            if (flash != null) flash.Flash(0.7f);
            if (deathSound != null && count % 3 == 2) BGMManager.Instance?.PlaySFX(deathSound, 0.5f);

            // 흔들리며 조금씩 가라앉음
            transform.position = basePosition + (Vector3)(Random.insideUnitCircle * 0.08f) + Vector3.down * (elapsed * 0.3f);

            const float interval = 0.08f;
            elapsed += interval;
            count++;
            yield return new WaitForSecondsRealtime(interval);
        }

        // 엔딩이 시간을 멈췄으면 건드리지 않음
        if (slowMotion && Mathf.Approximately(Time.timeScale, deathSlowMotion)) Time.timeScale = 1f;

        Vector3 center = area.center;
        SpawnExplosion(center, finalExplosionSize);
        Effects.Sparks(center, 2.2f);
        Effects.Shockwave(center, 10f, new Color(1f, 0.85f, 0.6f, 1f), 0.6f);
        Effects.Glow(center, 8f, Color.white, 0.35f);
        ScreenFlash.Flash(Color.white, 0.85f, 0.6f);
        CameraShake.Add(1f);

        Destroy(gameObject);
    }

    private void SpawnExplosion(Vector3 position, float size)
    {
        if (explosionEffect == null) return;
        GameObject go = Pool.Spawn(explosionEffect, position, Quaternion.identity);
        if (go != null && go.TryGetComponent(out ExplosionEffect2D fx)) fx.SetSizeMultiplier(size);
    }

    /// <summary>현재 체력 비율 (0~1)</summary>
    public float GetHealthPercent() => maxHealth <= 0 ? 0f : (float)currentHealth / maxHealth;
}
