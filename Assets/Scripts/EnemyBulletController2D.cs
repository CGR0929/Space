using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적·보스 총알. 기본은 발사 방향(transform의 -right)으로 날아가고,
/// Launch()로 방향과 속도를 직접 정할 수도 있다 (보스 탄막). 오브젝트 풀로 재사용된다.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class EnemyBulletController2D : MonoBehaviour
{
    [Header("총알 속도 및 데미지")]
    public float speed = 10f;
    [Tooltip("최대 생존 시간 (초). 화면 밖으로 나가면 그 전에 회수됨")]
    public float lifetime = 5f;
    public int damage = 1;

    // 화면에 있는 적 총알 목록 (보스 처치·페이즈 전환 때 한 번에 지우기 위함)
    private static readonly List<EnemyBulletController2D> activeBullets = new List<EnemyBulletController2D>();

    public static int ActiveCount => activeBullets.Count;

    private Vector2 velocity;
    public float CurrentSpeed => velocity.magnitude;
    private float despawnTime;

    // 물결탄: 진행 방향의 수직으로 흔들림
    private Vector2 basePosition;
    private Vector2 waveAxis;
    private float waveAmplitude;
    private float waveFrequency;
    private float wavePhase;
    private float age;
    private float curve;       // 날아가며 휘는 각도 (도/초)
    private float curveLeft;   // 앞으로 더 휠 시간
    private bool grazed;

    private Vector3 baseScale;

    private const float CurveTime = 1.4f;
    // 나타날 때 크게 번졌다가 제 크기로 줄어드는 시간 (어디서 탄이 나오는지 눈에 띄게)
    private const float AppearTime = 0.12f;
    private const float AppearScale = 1.9f;
    /// <summary>탄이 이 거리(기체 중심 기준, 월드) 안을 스치면 점수</summary>
    public const float GrazeDistance = 0.62f;

    private void Awake() => baseScale = transform.localScale;

    private void OnEnable()
    {
        activeBullets.Add(this);
        transform.localScale = baseScale * AppearScale;
        velocity = -transform.right * (speed * Difficulty.Settings.bulletSpeed);
        despawnTime = Time.time + lifetime;
        basePosition = transform.position;
        waveAmplitude = 0f;
        age = 0f;
        curve = 0f;
        grazed = false;
    }

    private void OnDisable()
    {
        activeBullets.Remove(this);
    }

    /// <summary>방향과 속도를 지정해 발사 (난이도 배율이 곱해짐. 총알 그림도 진행 방향을 향하도록 회전)</summary>
    public void Launch(Vector2 direction, float launchSpeed)
    {
        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
        velocity = direction * (launchSpeed * Difficulty.Settings.bulletSpeed);
        basePosition = transform.position;

        PointTo(direction);
    }

    /// <summary>총알 그림은 왼쪽(-right)이 앞쪽</summary>
    private void PointTo(Vector2 direction)
    {
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 180f;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }

    /// <summary>처음 얼마 동안 휘면서 날아가게 (Launch 뒤에 호출, 도/초)</summary>
    public void SetCurve(float degreesPerSecond)
    {
        curve = degreesPerSecond;
        curveLeft = CurveTime;
    }

    /// <summary>좌우로 물결치며 날아가게 (Launch 뒤에 호출)</summary>
    public void SetWave(float amplitude, float frequency, float phase = 0f)
    {
        waveAmplitude = amplitude;
        waveFrequency = frequency;
        wavePhase = phase;
        Vector2 d = velocity.sqrMagnitude > 0.0001f ? velocity.normalized : Vector2.down;
        waveAxis = new Vector2(-d.y, d.x);
    }

    /// <summary>화면에 남은 적 총알을 모두 회수 (withEffect면 자리마다 작은 불꽃)</summary>
    public static void DespawnAll(bool withEffect = false)
    {
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (bullet == null) continue;
            if (withEffect) Effects.Impact(bullet.transform.position, new Color(1f, 0.6f, 0.5f));
            Pool.Despawn(bullet.gameObject);
        }
    }

    /// <summary>화면의 적 총알을 모두 점수 조각으로 바꿈 (필살기·스펠카드 격파)</summary>
    public static int ConvertAll()
    {
        int count = 0;
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (bullet == null) continue;
            Vector3 p = bullet.transform.position;
            if (!Playfield.IsOutside(p, 0.2f)) ScoreGem.FromBullet(p);
            Pool.Despawn(bullet.gameObject);
            count++;
        }
        return count;
    }

    /// <summary>세로 띠(가운데 x, 반폭, 아래 끝 y) 안의 적 총알을 회수 (레이저가 탄을 지움)</summary>
    public static int DespawnInStrip(float centerX, float halfWidth, float minY, float maxY = float.PositiveInfinity)
    {
        int count = 0;
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (bullet == null) continue;
            Vector3 p = bullet.transform.position;
            if (Mathf.Abs(p.x - centerX) <= halfWidth && p.y >= minY && p.y <= maxY)
            {
                ScoreGem.FromBullet(p);
                Pool.Despawn(bullet.gameObject);
                count++;
            }
        }
        return count;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (age < AppearTime)
            transform.localScale = baseScale * Mathf.Lerp(AppearScale, 1f, Ease.OutQuad(Mathf.Clamp01((age + dt) / AppearTime)));
        age += dt;
        if (curve != 0f)
        {
            velocity = Quaternion.Euler(0f, 0f, curve * dt) * velocity;
            PointTo(velocity);
            curveLeft -= dt;
            if (curveLeft <= 0f) curve = 0f;
        }
        basePosition += velocity * dt;
        Vector2 p = basePosition;
        if (waveAmplitude > 0f)
            p += waveAxis * (Mathf.Sin((age * waveFrequency) * Mathf.PI * 2f + wavePhase) * waveAmplitude);
        transform.position = new Vector3(p.x, p.y, transform.position.z);

        if (!grazed) CheckGraze(p);
        if (Time.time >= despawnTime || Playfield.IsOutside(transform.position, 1.5f))
            Pool.Despawn(gameObject);
    }

    /// <summary>아슬아슬하게 스쳐 지나가면 점수 (탄 하나에 한 번)</summary>
    private void CheckGraze(Vector2 position)
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null || player.IsInvulnerable) return;
        Vector2 center = player.transform.position;
        if ((position - center).sqrMagnitude > GrazeDistance * GrazeDistance) return;
        grazed = true;
        ScoreKeeper.AddGraze(Vector2.Lerp(position, center, 0.4f));
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;

        if (other.TryGetComponent(out PlayerHealth player))
        {
            // 무적 중에는 탄이 그대로 지나감
            if (player.IsInvulnerable) return;
            player.TakeDamage(damage);
        }

        Pool.Despawn(gameObject);
    }
}
