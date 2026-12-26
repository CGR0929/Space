using UnityEngine;
#if UNITY_EDITOR
using UnityEngine.InputSystem;
#endif

/// <summary>
/// 플레이어 체력. 0이 되면 폭발 후 게임 오버 화면을 띄운다.
/// (에디터에서만: K키로 즉시 사망 테스트)
/// </summary>
public class PlayerHealth : MonoBehaviour, IDamageable
{
    [Header("체력")]
    public int maxHealth = 5;
    private int currentHealth;

    [Header("폭발 이펙트")]
    public GameObject explosionEffectPrefab;
    [Tooltip("(사용 안 함) 폭발 이펙트가 스스로 사라짐")]
    public float explosionLifetime = 1.5f;

    [Header("게임 오버 매니저")]
    public GameOverManager gameOverManager;

    [Header("사운드")]
    [SerializeField] private AudioClip explosionClip;

    /// <summary>피해를 입을 때마다 호출 (피격 연출용)</summary>
    public event System.Action<int> Damaged;

    public bool IsAlive => currentHealth > 0;
    public int CurrentHealth => currentHealth;

    private void Start()
    {
        currentHealth = maxHealth;
        if (gameOverManager == null) gameOverManager = FindAnyObjectByType<GameOverManager>();
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (Keyboard.current != null && Keyboard.current.kKey.wasPressedThisFrame)
            Die();
    }
#endif

    public void TakeDamage(int damage)
    {
        // 보스를 쓰러뜨린 뒤에는 피해를 받지 않음 (엔딩 연출 중 사망 방지)
        if (!IsAlive || BossGameManager.IsBossDefeated) return;

        currentHealth -= damage;
        Damaged?.Invoke(damage);

        if (currentHealth <= 0) Die();
    }

    private void Die()
    {
        currentHealth = 0;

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

    public int GetCurrentHealth() => currentHealth;
}
