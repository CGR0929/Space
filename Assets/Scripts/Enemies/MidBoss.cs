using UnityEngine;

/// <summary>
/// 중간 보스: 라운드의 마지막에 혼자 나와 스펠카드 하나로 싸운다.
/// 체력을 다 깎으면 화면의 탄이 점수 조각으로 바뀌고 아이템을 떨어뜨린다. 제한 시간이 지나면 위로 달아난다(보너스 없음).
/// </summary>
public class MidBoss : Enemy, ILaserResistant
{
    [Header("스펠카드")]
    public string spellName = "SPELL";
    public float timeLimit = 25f;
    public int captureBonus = 2000;
    [Tooltip("패턴의 bullet 번호가 가리키는 총알들")]
    public GameObject[] bullets;
    public BossPattern[] patterns;

    [Header("움직임")]
    [Tooltip("머무는 높이 (플레이 영역 비율)")]
    public float hoverHeight = 0.79f;
    public float swayWidth = 2f;
    public float swaySpeed = 0.8f;

    /// <summary>제한 시간이 지나 달아난 중간 보스의 수 (무한 모드의 보상 판정용)</summary>
    public static int Escapes { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Escapes = 0;

    private enum State { Enter, Fight, Leave }

    private State state;
    private SpellCard spell;
    private PatternRunner runner;
    private Coroutine attackRoutine;
    private float time;
    private Vector2 home;

    public override bool IsEntering => state == State.Enter;
    protected override bool Shielded => state != State.Fight;
    protected override bool CanFreeze => false;
    protected override float AcidShare => 0.15f;
    public override float FinishShare => 0.35f;
    protected override int RevengeShots => 0;
    public bool TakesLaser => IsAlive && !Shielded;
    public float HealthRatio => Mathf.Clamp01(CurrentHealth / maxHealth);

    protected override void Start()
    {
        base.Start();
        home = Playfield.FromNormalized(0.5f, hoverHeight);
        SetPosition(new Vector2(home.x, Playfield.Top + 2f));
        runner = new PatternRunner(bullets, () => MuzzlePosition);
        runner.Prewarm(40);
        EnemyMarker.Follow(transform);
    }

    protected override void Tick()
    {
        Vector2 position = transform.position;
        time += Time.deltaTime;
        switch (state)
        {
            case State.Enter:
                position = Vector2.MoveTowards(position, home, 4.2f * Time.deltaTime);
                SetPosition(position);
                if ((position - home).sqrMagnitude > 0.0001f) return;
                state = State.Fight;
                time = 0f;
                spell = SpellCard.Begin(spellName, timeLimit, captureBonus, () => HealthRatio);
                attackRoutine = StartCoroutine(runner.Loop(patterns, 1f, 0.7f));
                break;

            case State.Fight:
                float sway = Mathf.Clamp01(time / 1.5f);
                SetPosition(home + new Vector2(Mathf.Sin(time * swaySpeed) * swayWidth * sway, Mathf.Sin(time * 1.9f) * 0.14f));
                if (!spell.Tick(Time.deltaTime)) return;
                spell.End(false);
                EnemyBulletController2D.DespawnAll(withEffect: true);
                if (attackRoutine != null) StopCoroutine(attackRoutine);
                state = State.Leave;
                time = 0f;
                Escapes++;
                break;

            case State.Leave:
                SetPosition(position + Vector2.up * (time * 9f * Time.deltaTime));
                if (position.y > Playfield.Top + 2f) Retreat();
                break;
        }
    }

    protected override void Die()
    {
        spell?.End(true);
        EnemyBulletController2D.ConvertAll();
        ScreenFlash.Flash(new Color(1f, 0.8f, 0.6f), 0.35f, 0.3f);
        Effects.Shockwave(transform.position, 7f, new Color(1f, 0.7f, 0.4f, 0.9f), 0.5f);
        base.Die();
    }

    // 덩치가 커서 부딪혀도 끄떡없음
    protected override void OnRammed() { }
}
