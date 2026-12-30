using UnityEngine;

/// <summary>
/// 코인과 점수 조각.
///   코인     : 적이 터지면 흩어져 떨어진다. 먹으면 점수와 함께 필살기 게이지가 찬다. 높은 곳에서 먹을수록 점수가 크다.
///   점수 조각: 지워진 탄이 바뀐 것. 바로 기체로 빨려 오고 점수만 준다 (필살기로 탄을 지워 필살기를 다시 채울 수는 없음).
/// 기체가 회수선(ItemLine)보다 위로 올라가면 화면의 코인과 아이템이 모두 모인다.
/// (Resources/FX/Gem, 풀에서 재사용)
/// </summary>
public class ScoreGem : MonoBehaviour
{
    [Tooltip("떨어지는 최고 속도와 가속도 (월드 단위/초)")]
    public float fallSpeed = 2.1f;
    public float gravity = 6f;
    [Tooltip("이 거리 안에 들어오면 기체로 빨려 옴")]
    public float magnetRange = 1.5f;
    public float homingSpeed = 15f;
    [Tooltip("먹는 거리")]
    public float reach = 0.4f;
    [Tooltip("맨 아래에서 먹을 때 ~ 회수선 위에서 먹을 때의 점수")]
    public int lowValue = 30;
    public int highValue = 100;
    [Tooltip("탄이 바뀐 조각의 점수")]
    public int bulletValue = 20;

    [Header("그림")]
    public SpriteRenderer picture;
    public Sprite coinSprite;
    public Sprite shardSprite;
    [Tooltip("코인이 도는 속도 (초당 바퀴)")]
    public float spin = 1.5f;

    /// <summary>화면에 떠 있는 코인과 조각 수</summary>
    public static int ActiveCount { get; private set; }
    /// <summary>그중 코인 수</summary>
    public static int CoinCount { get; private set; }

    // 한꺼번에 너무 많이 나오지 않게
    private const int MaxActive = 140;

    private static GameObject prefab;
    private static float nextSound;

    private Vector2 velocity;
    private float speed;
    private float wait;
    private bool homing;
    private bool fromBullet;
    private float turn;

    /// <summary>적이 터진 자리에서 흩어지는 코인</summary>
    public static void Burst(Vector3 position, int count)
    {
        for (int i = 0; i < count; i++)
        {
            ScoreGem gem = Spawn(position, coin: true);
            if (gem == null) return;
            gem.velocity = Random.insideUnitCircle * 2.2f + Vector2.up * 2.4f;
        }
    }

    /// <summary>지워진 탄이 바뀐 조각 (잠깐 멈췄다가 기체로 날아감)</summary>
    public static void FromBullet(Vector3 position)
    {
        ScoreGem gem = Spawn(position, coin: false);
        if (gem == null) return;
        gem.velocity = Random.insideUnitCircle * 0.8f;
        gem.homing = true;
        gem.wait = Random.Range(0.18f, 0.42f);
    }

    private static GameObject Prefab => prefab != null ? prefab : prefab = Resources.Load<GameObject>("FX/Gem");

    /// <summary>싸우는 중에 새로 만드느라 멈칫하지 않도록 미리 만들어 둠</summary>
    public static void Prewarm(int count) => Pool.Prewarm(Prefab, count);

    private static ScoreGem Spawn(Vector3 position, bool coin)
    {
        // 코인은 필살기를 채우므로 조각이 화면에 가득해도 나오게
        if ((coin ? CoinCount : ActiveCount) >= MaxActive) return null;
        if (Prefab == null) return null;
        GameObject go = Pool.Spawn(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
        if (go == null || !go.TryGetComponent(out ScoreGem gem)) return null;
        gem.Dress(coin);
        return gem;
    }

    private void Dress(bool coin)
    {
        fromBullet = !coin;
        if (coin) CoinCount++;
        if (picture != null) picture.sprite = coin ? coinSprite : shardSprite;
        turn = Random.value;
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;
    }

    private void OnEnable()
    {
        ActiveCount++;
        homing = false;
        fromBullet = true;      // Dress가 정할 때까지 코인으로 세지 않음
        speed = wait = 0f;
        velocity = Vector2.zero;
    }

    private void OnDisable()
    {
        ActiveCount--;
        if (!fromBullet) CoinCount--;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        PlayerHealth player = PlayerHealth.Current;
        Vector2 position = transform.position;

        if (player != null && !homing && (ItemLine.Collecting || Near(player, position, magnetRange * Abilities.MagnetReach))) homing = true;

        if (wait > 0f || !homing || player == null)
        {
            wait -= dt;
            velocity.x *= Mathf.Exp(-2.5f * dt);
            velocity.y = Mathf.Max(velocity.y - (fromBullet && player != null ? 0f : gravity * dt), -fallSpeed);
            position += velocity * dt;
        }
        else
        {
            speed = Mathf.MoveTowards(speed, homingSpeed, homingSpeed * 3f * dt);
            position = Vector2.MoveTowards(position, player.transform.position, speed * dt);
            if (Near(player, position, reach))
            {
                Collect(player.transform.position.y);
                return;
            }
        }

        transform.position = position;
        if (fromBullet) transform.Rotate(0f, 0f, 200f * dt);
        else
        {
            // 옆으로 도는 금화: 가로로 조금 납작해졌다 펴짐 (너무 가늘어지면 총알처럼 보임)
            turn += spin * dt;
            transform.localScale = new Vector3(Mathf.Lerp(0.62f, 1f, Mathf.Abs(Mathf.Cos(turn * Mathf.PI))), 1f, 1f);
        }
        if (position.y < Playfield.Bottom - 0.5f) Pool.Despawn(gameObject);
    }

    private static bool Near(PlayerHealth player, Vector2 position, float range) =>
        ((Vector2)player.transform.position - position).sqrMagnitude < range * range;

    private void Collect(float height)
    {
        int value = bulletValue;
        if (!fromBullet)
        {
            float k = Mathf.InverseLerp(Playfield.Bottom, ItemLine.Height, height);
            value = Mathf.RoundToInt(Mathf.Lerp(lowValue, highValue, k) / 10f) * 10;
        }
        ScoreKeeper.AddGem(value, coin: !fromBullet);
        if (!fromBullet && PlayerSpecialEnergy.Current != null) PlayerSpecialEnergy.Current.AddCoin();
        if (Time.unscaledTime >= nextSound)
        {
            nextSound = Time.unscaledTime + 0.05f;
            BGMManager.Instance?.PlaySFX(ProceduralSfx.Gem, 0.16f);
        }
        Pool.Despawn(gameObject);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        prefab = null;
        ActiveCount = CoinCount = 0;
        nextSound = 0f;
    }
}
