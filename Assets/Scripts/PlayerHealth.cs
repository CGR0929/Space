using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 플레이어 목숨(하트). 탄에 맞으면 피해량과 상관없이 하트가 하나 줄고 잠깐 무적이 된다.
/// 하트가 모두 없어지면 폭발 후 게임 오버. 하트 수는 난이도별로 정해져 있고(Difficulty) 그보다 늘어나지 않는다.
/// 하트 아이템은 잃은 하트를 하나 되찾게 해 주며, 새 라운드는 하트를 모두 채우고 시작한다.
/// 필살기가 준비된 채로 맞으면 눌러야 할 버튼이 기체 옆에 뜨고, 그 짧은 순간(lastChanceTime) 안에 쓰면 하트를 잃지 않는다.
/// (에디터에서만: K키로 즉시 사망 테스트)
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("피격 무적")]
    [Tooltip("맞은 뒤 무적 시간 (초). 이 동안 기체가 깜빡이고 탄은 그대로 지나간다")]
    public float invincibleTime = 2f;
    [Tooltip("맞은 뒤 필살기로 하트를 지킬 수 있는 시간 (초). 필살기가 준비돼 있을 때만")]
    public float lastChanceTime = 0.3f;
    [Tooltip("필살기가 끝난 뒤에도 이어지는 무적 시간 (초)")]
    public float afterLaserShield = 0.6f;

    [Tooltip("익스텐드 때 하트도 필살기도 가득하면 대신 받는 점수")]
    public int extendScore = 1000;

    [Header("폭발 이펙트")]
    public GameObject explosionEffectPrefab;

    [Header("게임 오버 매니저")]
    public GameOverManager gameOverManager;

    [Header("사운드")]
    [SerializeField] private AudioClip explosionClip;

    /// <summary>하트를 잃을 때마다 호출 (피격 연출용)</summary>
    public event System.Action<int> Damaged;
    /// <summary>하트 수가 바뀔 때 호출 (이전, 현재)</summary>
    public event System.Action<int, int> HeartsChanged;

    public bool IsAlive => Count > 0;
    public int Hearts => Count;
    /// <summary>난이도별 최대 하트 수 (쉬움 4 / 보통 3 / 어려움 2)</summary>
    public int MaxHearts => Difficulty.Settings.hearts;
    /// <summary>하트를 잃은 상태인지 (하트 아이템은 이때만 나온다)</summary>
    public bool CanGainHeart => IsAlive && Count < MaxHearts;
    /// <summary>지금까지 되찾은 하트 수</summary>
    public int Healed { get; private set; }
    /// <summary>앞으로 남은 무적 시간 (초)</summary>
    public float ShieldLeft => Mathf.Max(invincibleUntil, shieldUntil) - Time.time;
    /// <summary>무적 시간의 남은 비율 (1 → 0, 깜빡임 연출용)</summary>
    public float InvincibleRatio => SafeTime > 0f ? Mathf.Clamp01((invincibleUntil - Time.time) / SafeTime) : 0f;
    /// <summary>격납고의 장갑 강화와 기체를 반영한 무적 시간</summary>
    private float SafeTime => Hangar.SafeTime(invincibleTime);

    /// <summary>피격 직후이거나, 라운드 클리어·보스 처치 뒤 연출 중이라 피해를 받지 않는지</summary>
    public bool IsInvulnerable => IsHitPending || Time.time < invincibleUntil || Time.time < shieldUntil ||
                                  (shooting != null && shooting.IsLaserFiring) ||
                                  GameManager.IsStageCleared || BossGameManager.IsBossDefeated;

    /// <summary>맞았지만 아직 필살기로 되돌릴 수 있는 순간인지</summary>
    public bool IsHitPending => pendingUntil > 0f;

    /// <summary>탄에 맞는 원의 반지름 (월드 단위)</summary>
    public float HitRadius { get; private set; }

    // 하트 수는 섞어서 들고, 같은 수를 그냥도 적어 둔다. 메모리에서 찾아 고치면 그쪽을 건드리게 되어 들킨다
    private SafeInt hearts;
    private int plainHearts;
    private int Count
    {
        get => hearts.Value;
        set => hearts.Value = plainHearts = value;
    }
    /// <summary>하트 수를 밖에서 고치지 않았는지</summary>
    public bool Untouched => plainHearts == hearts.Value;

    private float invincibleUntil;
    private float shieldUntil;
    private float pendingUntil;
    private PlayerShooting shooting;

    /// <summary>지금 조종 중인 기체 (쓰러졌으면 null)</summary>
    public static PlayerHealth Current { get; private set; }

    private void Awake()
    {
        Count = MaxHearts;
        shooting = GetComponent<PlayerShooting>();
        ShipLoadout.Apply(gameObject);
        HitRadius = TryGetComponent(out CircleCollider2D circle) ? circle.radius * transform.lossyScale.x : 0.1f;
    }

    private void OnEnable()
    {
        Current = this;
        ScoreKeeper.Extended += OnExtend;
    }

    private void OnDisable()
    {
        if (Current == this) Current = null;
        ScoreKeeper.Extended -= OnExtend;
    }

    /// <summary>익스텐드: 하트를 하나 되찾음. 하트가 가득하면 필살기를, 그것도 있으면 점수를 받음</summary>
    private void OnExtend()
    {
        if (!IsAlive) return;
        string gift = "LIFE +1";
        if (!GainHeart())
        {
            if (shooting != null && !shooting.IsSpecialReady)
            {
                if (TryGetComponent(out PlayerSpecialEnergy energy)) energy.GainEnergy();
                else shooting.EnableSpecialAttack();
                gift = "LASER READY";
            }
            else
            {
                ScoreKeeper.AddBonus(extendScore);
                gift = $"FULL LIFE  +{extendScore}";
            }
        }
        SpellHud.Message("EXTEND!", gift, new Color(1f, 0.6f, 0.75f));
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Extend, 0.6f);
    }

    private void Start()
    {
        if (gameOverManager == null) gameOverManager = FindAnyObjectByType<GameOverManager>();
    }

    private void Update()
    {
#if UNITY_EDITOR
        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
        {
            Kill();
            return;
        }
#endif
        bool firing = shooting != null && shooting.IsLaserFiring;
        if (firing) shieldUntil = Time.time + afterLaserShield;
        if (!IsHitPending) return;

        if (firing || GameManager.IsStageCleared || BossGameManager.IsBossDefeated)
        {
            pendingUntil = 0f;
            if (!firing) return;
            Effects.Glow(transform.position, 3f, new Color(0.6f, 0.95f, 1f), 0.35f);
            SpellHud.Message("SAVED!", "LAST CHANCE LASER", new Color(0.6f, 0.95f, 1f));
        }
        else if (Time.time >= pendingUntil)
        {
            pendingUntil = 0f;
            LoseHeart();
        }
    }

    /// <summary>탄에 맞음: 피해량과 상관없이 하트 하나를 잃는다 (필살기가 있으면 아주 잠깐 되돌릴 기회를 줌)</summary>
    public void TakeDamage(float damage)
    {
        if (!IsAlive || IsInvulnerable) return;

        // 무한 모드의 보호막이 대신 맞아 줌
        if (Arsenal.AbsorbHit() || ShipLoadout.AbsorbHit())
        {
            invincibleUntil = Time.time + SafeTime * 0.5f;
            return;
        }

        if (lastChanceTime > 0f && shooting != null && shooting.IsSpecialReady)
        {
            pendingUntil = Time.time + lastChanceTime;
            LastChancePrompt.Show(this);
            BGMManager.Instance?.PlaySFX(ProceduralSfx.LastChance, 0.5f);
            return;
        }
        LoseHeart();
    }

    private void LoseHeart()
    {
        SetHearts(Count - 1);
        ScoreKeeper.OnPlayerHit();
        Damaged?.Invoke(1);

        if (Count <= 0)
        {
            Die();
            return;
        }

        invincibleUntil = Time.time + SafeTime;
        // 촘촘한 탄막 속에서 연달아 맞지 않도록 화면의 탄을 지워 숨 돌릴 틈을 줌
        EnemyBulletController2D.DespawnAll(withEffect: true);
        PlayHitEffects();
        if (Count == 1) Narrator.Say("danger", interrupt: true, cooldown: 12f);
    }

    /// <summary>잠깐 동안 피해를 받지 않게 함 (카드를 고르고 돌아온 직후)</summary>
    public void Protect(float seconds) => shieldUntil = Mathf.Max(shieldUntil, Time.time + seconds);

    /// <summary>하트 아이템: 잃은 하트를 하나 되찾음 (최대치를 넘지 않음)</summary>
    public bool GainHeart()
    {
        if (!CanGainHeart) return false;
        SetHearts(Count + 1);
        Healed++;
        return true;
    }

    /// <summary>남은 하트와 상관없이 즉시 사망 (테스트용)</summary>
    public void Kill()
    {
        if (!IsAlive) return;
        pendingUntil = 0f;
        SetHearts(0);
        Die();
    }

    private void SetHearts(int value)
    {
        int previous = Count;
        Count = Mathf.Clamp(value, 0, MaxHearts);
        HeartsChanged?.Invoke(previous, Count);
    }

    private void PlayHitEffects()
    {
        Vector3 position = transform.position;
        Effects.Sparks(position, 0.8f);
        Effects.Shockwave(position, 2.6f, new Color(1f, 0.45f, 0.4f, 0.9f), 0.35f);
        ScreenFlash.Flash(new Color(1f, 0.2f, 0.2f), 0.28f, 0.3f);
        CameraShake.Add(0.4f);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Hurt, 0.7f);
    }

    private void Die()
    {
        Vector3 position = transform.position;
        if (explosionEffectPrefab != null)
            Pool.Spawn(explosionEffectPrefab, position, Quaternion.identity);
        Effects.Sparks(position, 1.5f);
        Effects.Shockwave(position, 3.5f, new Color(0.5f, 0.85f, 1f, 0.9f), 0.45f);
        ScreenFlash.Flash(new Color(1f, 0.25f, 0.2f), 0.35f, 0.4f);
        CameraShake.Add(0.6f);
        if (explosionClip != null)
            BGMManager.Instance?.PlaySFX(explosionClip);

        gameObject.SetActive(false);

        if (gameOverManager != null) gameOverManager.ShowGameOver();
        else GameLog.Warn("PlayerHealth: GameOverManager가 연결되어 있지 않습니다.");
    }
}
