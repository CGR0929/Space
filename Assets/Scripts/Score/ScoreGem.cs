using UnityEngine;

/// <summary>
/// 점수 조각. 적이 터지면 흩어져 떨어지고, 지워진 탄은 조각으로 바뀌어 바로 기체로 빨려 온다.
/// 높은 곳에서 먹을수록 점수가 크고, 기체가 회수선(ItemLine)보다 위로 올라가면 화면의 조각과 아이템이 모두 모인다.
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

    /// <summary>화면에 떠 있는 조각 수</summary>
    public static int ActiveCount { get; private set; }

    // 한꺼번에 너무 많이 나오지 않게
    private const int MaxActive = 140;

    private static GameObject prefab;
    private static float nextSound;

    private Vector2 velocity;
    private float speed;
    private float wait;
    private bool homing;
    private bool fromBullet;

    /// <summary>적이 터진 자리에서 흩어지는 조각</summary>
    public static void Burst(Vector3 position, int count)
    {
        for (int i = 0; i < count; i++)
        {
            ScoreGem gem = Spawn(position);
            if (gem == null) return;
            gem.velocity = Random.insideUnitCircle * 2.2f + Vector2.up * 2.4f;
        }
    }

    /// <summary>지워진 탄이 바뀐 조각 (잠깐 멈췄다가 기체로 날아감)</summary>
    public static void FromBullet(Vector3 position)
    {
        ScoreGem gem = Spawn(position);
        if (gem == null) return;
        gem.velocity = Random.insideUnitCircle * 0.8f;
        gem.fromBullet = true;
        gem.homing = true;
        gem.wait = Random.Range(0.18f, 0.42f);
    }

    private static ScoreGem Spawn(Vector3 position)
    {
        if (ActiveCount >= MaxActive) return null;
        if (prefab == null) prefab = Resources.Load<GameObject>("FX/Gem");
        if (prefab == null) return null;
        GameObject go = Pool.Spawn(prefab, new Vector3(position.x, position.y, 0f), Quaternion.identity);
        return go != null ? go.GetComponent<ScoreGem>() : null;
    }

    private void OnEnable()
    {
        ActiveCount++;
        homing = fromBullet = false;
        speed = wait = 0f;
        velocity = Vector2.zero;
    }

    private void OnDisable() => ActiveCount--;

    private void Update()
    {
        float dt = Time.deltaTime;
        PlayerHealth player = PlayerHealth.Current;
        Vector2 position = transform.position;

        if (player != null && !homing && (ItemLine.Collecting || Near(player, position, magnetRange))) homing = true;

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
        transform.Rotate(0f, 0f, 200f * dt);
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
        ScoreKeeper.AddGem(value);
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
        ActiveCount = 0;
        nextSound = 0f;
    }
}
