using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 플레이어 목숨(하트). 탄에 맞으면 피해량과 상관없이 하트가 하나 줄고 잠깐 무적이 된다.
/// 하트가 모두 없어지면 폭발 후 게임 오버. 시작 하트 수는 난이도에 따라 다르고(Difficulty),
/// 하트 아이템으로 늘린 만큼은 다음 라운드로 이어진다.
/// (에디터에서만: K키로 즉시 사망 테스트)
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("피격 무적")]
    [Tooltip("맞은 뒤 무적 시간 (초). 이 동안 기체가 깜빡이고 탄은 그대로 지나간다")]
    public float invincibleTime = 2f;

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

    public bool IsAlive => hearts > 0;
    public int Hearts => hearts;
    /// <summary>표시할 칸 수: 시작 하트 수와 지금까지 가진 최대 하트 수 중 큰 쪽</summary>
    public int HeartSlots { get; private set; }
    public int MaxHearts => Difficulty.Settings.maxHearts;
    public bool CanGainHeart => IsAlive && hearts < MaxHearts;
    /// <summary>무적 시간의 남은 비율 (1 → 0, 깜빡임 연출용)</summary>
    public float InvincibleRatio => invincibleTime > 0f ? Mathf.Clamp01((invincibleUntil - Time.time) / invincibleTime) : 0f;

    /// <summary>피격 직후이거나, 라운드 클리어·보스 처치 뒤 연출 중이라 피해를 받지 않는지</summary>
    public bool IsInvulnerable => Time.time < invincibleUntil || GameManager.IsStageCleared || BossGameManager.IsBossDefeated;

    // 라운드를 넘어갈 때 가지고 가는 하트 수 (0이면 없음)
    private static int carriedHearts;

    private int hearts;
    private float invincibleUntil;

    private void Awake()
    {
        // 하트가 적게 남았어도 새 라운드는 시작 하트 수부터, 더 모았으면 모은 만큼 이어서
        hearts = Mathf.Max(Difficulty.Settings.hearts, carriedHearts);
        carriedHearts = 0;
        HeartSlots = hearts;
    }

    private void Start()
    {
        if (gameOverManager == null) gameOverManager = FindAnyObjectByType<GameOverManager>();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => carriedHearts = 0;

    /// <summary>다음 라운드로 하트를 이어 감 (라운드 클리어 때 GameManager가 호출)</summary>
    public void CarryToNextStage() => carriedHearts = hearts;

#if UNITY_EDITOR
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            Kill();
    }
#endif

    /// <summary>탄에 맞음: 피해량과 상관없이 하트 하나를 잃는다</summary>
    public void TakeDamage(int damage)
    {
        if (!IsAlive || IsInvulnerable) return;

        SetHearts(hearts - 1);
        ScoreKeeper.OnPlayerHit();
        Damaged?.Invoke(1);

        if (hearts <= 0)
        {
            Die();
            return;
        }

        invincibleUntil = Time.time + invincibleTime;
        PlayHitEffects();
        if (hearts == 1) Narrator.Say("danger", interrupt: true, cooldown: 12f);
    }

    /// <summary>하트 아이템: 하나 늘어남 (난이도별 최대치까지)</summary>
    public bool GainHeart()
    {
        if (!CanGainHeart) return false;
        SetHearts(hearts + 1);
        return true;
    }

    /// <summary>남은 하트와 상관없이 즉시 사망 (테스트용)</summary>
    public void Kill()
    {
        if (!IsAlive) return;
        SetHearts(0);
        Die();
    }

    private void SetHearts(int value)
    {
        int previous = hearts;
        hearts = Mathf.Max(0, value);
        HeartSlots = Mathf.Max(HeartSlots, hearts);
        HeartsChanged?.Invoke(previous, hearts);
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
