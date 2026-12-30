using System.Collections;
using UnityEngine;

/// <summary>
/// 보스: 위에서 내려와 자리를 잡은 뒤 체력에 따라 페이즈별 탄막을 쏜다. 페이즈마다 이름과 제한 시간이 있는 스펠카드다.
/// 페이즈가 바뀔 때는 잠깐 무적이 되며 화면의 탄을 점수 조각으로 바꾸고, 체력이 0이 되면 BossGameManager에 알린다.
/// 제한 시간을 넘기면 보너스 없이 다음 페이즈로 넘어간다.
/// </summary>
public class Boss : MonoBehaviour, IDamageable, ILaserResistant
{
    [Header("체력")]
    public int maxHealth = 200;
    private float currentHealth;

    /// <summary>지금 씬의 보스 (없으면 null)</summary>
    public static Boss Current { get; private set; }

    [Header("등장")]
    [Tooltip("자리 잡을 위치 (플레이 영역 비율 좌표). 화면 위 바깥에서 내려온다")]
    public Vector2 targetPosition = new Vector2(0.5f, 0.84f);
    [Tooltip("화면 위쪽 경계에서 얼마나 위에서 출발할지")]
    public float spawnAbove = 3.5f;
    public float entrySpeed = 2f;
    private bool hasEntered;
    private Vector3 entryTarget;

    [Header("페이즈·탄막")]
    [Tooltip("체력 비율에 따라 바뀌는 페이즈 (첫 페이즈의 healthBelow는 1)")]
    public BossPhase[] phases;
    [Tooltip("탄막에 쓰는 총알 프리팹 (패턴의 bullet 번호)")]
    public GameObject[] bullets;
    [Tooltip("정면 사격(Volley) 위치")]
    public Transform[] firePoints;
    [Tooltip("탄막이 나가는 위치 (보스 중심 기준, 월드 단위)")]
    public Vector2 muzzleOffset = new Vector2(0f, -2f);
    [Tooltip("등장 후 첫 공격까지 대기 (초)")]
    public float firstAttackDelay = 0.8f;
    [Tooltip("페이즈 전환 중 무적 시간 (초)")]
    public float phaseTransitionTime = 1f;
    [Tooltip("총알 미리 만들어 둘 개수 (종류별)")]
    public int prewarmBullets = 80;

    [Header("점수")]
    [Tooltip("처치 점수 (콤보 배율이 곱해짐)과 페이즈를 넘길 때마다 받는 점수")]
    public int scoreValue = 5000;
    public int phaseScore = 1000;
    [Tooltip("페이즈를 넘길 때마다 순서대로 떨어뜨리는 아이템 (2페이즈로 갈 때, 3페이즈로 갈 때)")]
    public GameObject[] phaseDrops;

    [Header("이펙트")]
    public GameObject explosionEffect;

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
    public event System.Action<float> Damaged;
    /// <summary>페이즈가 바뀔 때 호출 (새 페이즈 번호, 0부터)</summary>
    public event System.Action<int> PhaseChanged;

    public bool IsAlive => currentHealth > 0;
    public int PhaseIndex => phaseIndex;
    public bool IsInvulnerable => invulnerable;
    public bool TakesLaser => IsAlive && hasEntered && !invulnerable;
    /// <summary>지금 쓰는 스펠카드 (등장·전환 중에는 null)</summary>
    public SpellCard Spell { get; private set; }

    private int phaseIndex;
    private bool invulnerable;
    private Coroutine attackRoutine;
    private HitFlash hitFlash;
    private Vector3 baseScale;
    private float moveTime;
    private float moveAmplitude;
    private PatternRunner runner;

    private void OnDestroy() { if (Current == this) Current = null; }

    private void Awake()
    {
        Current = this;
        hitFlash = GetComponent<HitFlash>();
        baseScale = transform.localScale;
    }

    private void Start()
    {
        maxHealth = Difficulty.Scale(maxHealth, Difficulty.Settings.bossHealth);
        currentHealth = maxHealth;
        hasEntered = false;
        phaseIndex = 0;

        Vector2 target = Playfield.FromNormalized(targetPosition);
        entryTarget = new Vector3(target.x, target.y, transform.position.z);
        transform.position = new Vector3(target.x, Playfield.Top + spawnAbove, transform.position.z);

        runner = new PatternRunner(bullets, () => (Vector2)transform.position + muzzleOffset, firePoints) { Ease = Difficulty.BossEase };
        runner.Prewarm(prewarmBullets);
        EnemyMarker.Follow(transform);
    }

    private void Update()
    {
        if (!IsAlive || RoundIntroManager.IsPlaying) return;

        if (!hasEntered)
        {
            transform.position = Vector3.MoveTowards(transform.position, entryTarget, entrySpeed * Time.deltaTime);
            if ((transform.position - entryTarget).sqrMagnitude < 0.0001f)
            {
                hasEntered = true;
                BeginSpell(firstAttackDelay);
            }
            return;
        }

        Move();
        if (Spell != null && Spell.Tick(Time.deltaTime)) TimeOut();
    }

    /// <summary>페이즈에 따라 좌우로 오가고 살짝 위아래로 떠 있음</summary>
    private void Move()
    {
        BossPhase phase = CurrentPhase;
        float targetAmplitude = phase != null ? phase.moveAmplitude : 0f;
        float speed = phase != null ? phase.moveSpeed : 0f;

        moveAmplitude = Mathf.MoveTowards(moveAmplitude, targetAmplitude, 1.2f * Time.deltaTime);
        moveTime += Time.deltaTime * speed;
        float x = entryTarget.x + Mathf.Sin(moveTime) * moveAmplitude;
        float y = entryTarget.y + Mathf.Sin(Time.time * 1.3f) * 0.08f;
        transform.position = new Vector3(x, y, entryTarget.z);
    }

    private BossPhase CurrentPhase =>
        phases != null && phases.Length > 0 ? phases[Mathf.Clamp(phaseIndex, 0, phases.Length - 1)] : null;

    /// <summary>지금 페이즈의 스펠카드와 탄막을 시작</summary>
    private void BeginSpell(float delay)
    {
        BossPhase phase = CurrentPhase;
        if (phase == null) return;
        Spell = SpellCard.Begin(phase.name, phase.timeLimit, phase.captureBonus);
        attackRoutine = StartCoroutine(runner.Loop(phase.patterns, phase.speedMultiplier, delay));
    }

    private void StopAttack()
    {
        if (attackRoutine != null) StopCoroutine(attackRoutine);
        attackRoutine = null;
    }

    /// <summary>제한 시간이 끝남: 남은 체력과 상관없이 다음 페이즈로 (마지막이면 끝)</summary>
    private void TimeOut()
    {
        Spell.End(false);
        if (phaseIndex + 1 < phases.Length)
        {
            currentHealth = Mathf.Min(currentHealth, maxHealth * phases[phaseIndex + 1].healthBelow);
            BeginPhase(phaseIndex + 1);
        }
        else Die();
    }

    // ───────────────────── 피해·페이즈 ─────────────────────

    public bool HasEntered() => hasEntered;

    public void TakeDamage(float damage)
    {
        // 등장 중·페이즈 전환 중이거나 이미 쓰러졌으면 피해 없음
        if (!hasEntered || !IsAlive || invulnerable) return;

        currentHealth -= damage;
        ScoreKeeper.KeepCombo();
        Damaged?.Invoke(damage);
        if (phaseIndex + 1 < phases.Length)
        {
            // 한 번에 큰 피해를 받아도 다음 페이즈는 정해진 체력에서 시작
            float line = maxHealth * phases[phaseIndex + 1].healthBelow;
            if (currentHealth > line) return;
            currentHealth = line;
            Spell?.End(true);
            BeginPhase(phaseIndex + 1);
        }
        else if (currentHealth <= 0) Die();
    }

    private void BeginPhase(int index)
    {
        phaseIndex = index;
        Spell = null;
        StopAttack();
        StartCoroutine(PhaseTransition());
    }

    /// <summary>무적 + 탄 정리 + 번쩍임·흔들림 + 몸체 맥동, 끝나면 새 페이즈 공격 시작</summary>
    private IEnumerator PhaseTransition()
    {
        invulnerable = true;
        PhaseChanged?.Invoke(phaseIndex);
        if (phaseIndex == phases.Length - 1)
        {
            BGMManager.Instance?.PlayBGM(BGMType.BossFinal);
            Narrator.Say("boss_final", interrupt: true);
        }
        ScoreKeeper.AddBonus(phaseScore, transform.position);
        DropPhaseItem();

        EnemyBulletController2D.ConvertAll();
        ScoreGem.Burst(transform.position, 12);
        Vector3 center = transform.position;
        ScreenFlash.Flash(new Color(1f, 0.45f, 0.35f), 0.4f, 0.4f);
        CameraShake.Add(0.5f);
        Effects.Shockwave(center, 9f, new Color(1f, 0.5f, 0.4f, 0.9f), 0.5f);
        Effects.Glow(center, 6f, new Color(1f, 0.7f, 0.6f), 0.3f);
        for (int i = 0; i < 3; i++)
            SpawnExplosion(center + (Vector3)(Random.insideUnitCircle * 1.6f) + Vector3.back * 0.1f, Random.Range(0.12f, 0.2f));
        if (deathSound != null) BGMManager.Instance?.PlaySFX(deathSound, 0.6f);

        float t = 0f;
        while (t < phaseTransitionTime)
        {
            t += Time.deltaTime;
            float k = t / phaseTransitionTime;
            // 크게 부풀었다가 원래대로, 빨갛게 깜빡임
            transform.localScale = baseScale * (1f + 0.08f * Mathf.Sin(k * Mathf.PI) * (1f + 0.4f * Mathf.Sin(t * 30f)));
            if (hitFlash != null && Mathf.Repeat(t, 0.16f) < 0.02f) hitFlash.Flash(0.6f);
            yield return null;
        }
        transform.localScale = baseScale;

        invulnerable = false;
        if (IsAlive) BeginSpell(0.3f);
    }

    /// <summary>페이즈를 넘긴 상으로 아이템을 떨어뜨림. 하트 차례인데 하트가 가득하면 총 강화로 바꿈</summary>
    private void DropPhaseItem()
    {
        if (phaseDrops == null || phaseIndex > phaseDrops.Length) return;
        GameObject drop = phaseDrops[phaseIndex - 1];
        if (drop == null) return;
        bool heart = drop.TryGetComponent(out SpecialItem item) && item.type == SpecialItem.ItemType.Heart;
        PlayerHealth health = PlayerHealth.Current;
        if (heart && (health == null || !health.CanGainHeart)) drop = phaseDrops[0];
        Instantiate(drop, Playfield.FromNormalized(0.5f, 0.6f), Quaternion.identity);
    }

    private void Die()
    {
        currentHealth = 0;
        Spell?.End(true);
        Spell = null;
        ScoreKeeper.AddKill(scoreValue, transform.position);
        StopAllCoroutines();
        attackRoutine = null;
        transform.localScale = baseScale;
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
    public float GetHealthPercent() => maxHealth <= 0 ? 0f : currentHealth / maxHealth;
}
