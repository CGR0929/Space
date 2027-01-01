using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 적·보스 총알. 기본은 발사 방향(transform의 -right)으로 날아가고,
/// Launch()로 방향과 속도를 직접 정할 수도 있다 (보스 탄막). 오브젝트 풀로 재사용된다.
///
/// 탄은 한 화면에 백 개가 넘게 나오므로 물리 충돌체를 쓰지 않는다.
/// EnemyBulletRunner가 모든 탄을 한 번에 움직이면서 기체와의 거리만 재서 맞았는지 확인한다.
/// </summary>
public class EnemyBulletController2D : MonoBehaviour
{
    [Header("총알 속도 및 데미지")]
    public float speed = 10f;
    [Tooltip("최대 생존 시간 (초). 화면 밖으로 나가면 그 전에 회수됨")]
    public float lifetime = 5f;
    public int damage = 1;

    [Header("맞는 범위 (크기 배율을 곱하기 전)")]
    [Tooltip("둥근 부분의 반지름")]
    public float hitRadius = 0.33f;
    [Tooltip("긴 탄: 가운데에서 앞뒤로 뻗은 길이 (둥근 탄은 0)")]
    public float hitHalfLength;
    [Tooltip("가운데가 그림 중심에서 앞으로 나온 거리")]
    public float hitForward;

    // 화면에 있는 적 총알 목록. 지울 때는 맨 뒤의 탄을 그 자리로 옮긴다
    private static readonly List<EnemyBulletController2D> activeBullets = new List<EnemyBulletController2D>(256);
    private int index;

    public static int ActiveCount => activeBullets.Count - softCount;

    // 그려지지 않고 맞지도 않는 탄 (BulletDrift)
    private static int softCount;
    private static GameObject likePrefab;
    private static float likeDepth;
    private bool soft;
    private Renderer[] drawn;
    public bool Soft => soft;
    /// <summary>몇 번째로 꺼내 쓰는 것인지 (풀에서 다시 나온 다른 탄과 구별)</summary>
    public int Life { get; private set; }

    private Vector2 velocity;
    private Vector2 forward;
    public float CurrentSpeed => velocity.magnitude;
    /// <summary>둥근 부분의 실제 반지름 (월드 단위)</summary>
    public float WorldRadius => hitRadius * baseScale.x;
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
    private bool touching;     // 기체와 겹쳐 있는지 (무적일 때 겹친 탄은 무적이 풀려도 그대로 지나감)

    private Transform body;
    private Vector3 baseScale;
    private float depth;

    private const float CurveTime = 1.4f;
    // 나타날 때 크게 번졌다가 제 크기로 줄어드는 시간 (어디서 탄이 나오는지 눈에 띄게)
    private const float AppearTime = 0.12f;
    private const float AppearScale = 1.9f;
    // 그려진 탄의 반지름은 맞는 범위보다 크다
    private const float DrawnSize = 1.4f;
    /// <summary>탄이 이 거리(기체 중심 기준, 월드) 안을 스치면 점수</summary>
    public const float GrazeDistance = 0.62f;

    private void Awake()
    {
        body = transform;
        baseScale = body.localScale;
    }

    private void OnEnable()
    {
        index = activeBullets.Count;
        activeBullets.Add(this);
        EnemyBulletRunner.Ensure();

        body.localScale = baseScale * AppearScale;
        forward = -body.right;
        velocity = forward * (speed * Difficulty.Settings.bulletSpeed);
        despawnTime = Time.time + lifetime;
        Vector3 p = body.position;
        basePosition = p;
        depth = p.z;
        waveAmplitude = 0f;
        age = 0f;
        curve = 0f;
        grazed = touching = false;
        Life++;
    }

    private void OnDisable()
    {
        if (soft) SetSoft(false);
        int last = activeBullets.Count - 1;
        activeBullets[index] = activeBullets[last];
        activeBullets[index].index = index;
        activeBullets.RemoveAt(last);
    }

    /// <summary>방향과 속도를 지정해 발사 (난이도 배율이 곱해짐. 총알 그림도 진행 방향을 향하도록 회전)</summary>
    public void Launch(Vector2 direction, float launchSpeed)
    {
        direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector2.down;
        velocity = direction * (launchSpeed * Difficulty.Settings.bulletSpeed);
        basePosition = body.position;

        PointTo(direction);
    }

    /// <summary>날아다니는 탄과 같은 종류로, 보이지도 맞지도 않는 탄을 하나 흘려보냄 (난이도 배율 없이 그대로의 속도)</summary>
    public static EnemyBulletController2D SpawnSoft(Vector2 position, Vector2 velocity)
    {
        // 화면에 탄이 없을 때는 마지막에 날아다니던 종류로
        if (ActiveCount > 0)
        {
            EnemyBulletController2D like = activeBullets[Random.Range(0, activeBullets.Count)];
            if (like.TryGetComponent(out PooledObject pooled) && pooled.Prefab != null) (likePrefab, likeDepth) = (pooled.Prefab, like.depth);
        }
        if (likePrefab == null) return null;
        EnemyBulletController2D bullet = Pool.Spawn(likePrefab, new Vector3(position.x, position.y, likeDepth), Quaternion.identity).GetComponent<EnemyBulletController2D>();
        bullet.SetSoft(true);
        bullet.velocity = velocity;
        bullet.PointTo(velocity);
        return bullet;
    }

    private void SetSoft(bool value)
    {
        soft = value;
        softCount += value ? 1 : -1;
        drawn ??= GetComponentsInChildren<Renderer>(true);
        foreach (Renderer r in drawn) r.enabled = !value;
    }

    /// <summary>총알 그림은 왼쪽(-right)이 앞쪽</summary>
    private void PointTo(Vector2 direction)
    {
        forward = direction.normalized;
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 180f;
        body.rotation = Quaternion.Euler(0f, 0f, angle);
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
        waveAxis = new Vector2(-forward.y, forward.x);
    }

    // ───────────── 한꺼번에 지우기 ─────────────

    /// <summary>화면에 남은 적 총알을 모두 회수 (withEffect면 자리마다 작은 불꽃)</summary>
    public static void DespawnAll(bool withEffect = false)
    {
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (withEffect && !bullet.soft) Effects.Impact(bullet.body.position, new Color(1f, 0.6f, 0.5f));
            Pool.Despawn(bullet.gameObject);
        }
    }

    /// <summary>화면의 적 총알을 모두 점수 조각으로 바꿈 (스펠카드 격파, 보스 처치)</summary>
    public static int ConvertAll()
    {
        int count = 0;
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            Vector3 p = bullet.body.position;
            bool real = !bullet.soft;
            if (real && !Playfield.IsOutside(p, 0.2f)) ScoreGem.FromBullet(p);
            Pool.Despawn(bullet.gameObject);
            if (real) count++;
        }
        return count;
    }

    /// <summary>세로 띠(가운데 x, 반폭, 아래·위 끝 y)에 닿은 적 총알만 점수 조각으로 바꿈 (필살기 레이저). 눈에 보이는 탄의 크기까지 따진다</summary>
    public static int ConvertInStrip(float centerX, float halfWidth, float minY, float maxY)
    {
        int count = 0;
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;
            EnemyBulletController2D bullet = activeBullets[i];
            if (bullet.soft) continue;
            Vector3 p = bullet.body.position;
            float size = bullet.WorldRadius * DrawnSize + Mathf.Abs(bullet.forward.x) * bullet.hitHalfLength * bullet.baseScale.x;
            if (Mathf.Abs(p.x - centerX) > halfWidth + size || p.y < minY || p.y > maxY) continue;
            ScoreGem.FromBullet(p);
            Pool.Despawn(bullet.gameObject);
            count++;
        }
        return count;
    }

    // ───────────── 움직이기 ─────────────

    /// <summary>모든 탄을 한 프레임만큼 움직이고 기체에 맞았는지 확인 (EnemyBulletRunner가 매 프레임 호출)</summary>
    public static void MoveAll(float dt)
    {
        PlayerHealth player = PlayerHealth.Current;
        bool hasPlayer = player != null;
        Vector2 center = hasPlayer ? (Vector2)player.transform.position : default;
        float radius = hasPlayer ? player.HitRadius : 0f;
        bool safe = !hasPlayer || player.IsInvulnerable;
        float now = Time.time;
        float slow = hasPlayer ? Abilities.SlowShare : 0f;
        float grazeReach = GrazeDistance * Hangar.GrazeReach;
        Rect bounds = Playfield.Bounds;
        const float margin = 1.5f;
        float left = bounds.xMin - margin, right = bounds.xMax + margin, bottom = bounds.yMin - margin, top = bounds.yMax + margin;

        // 뒤에서부터: 도중에 사라진 탄 자리에는 이미 움직인 탄이 들어온다
        for (int i = activeBullets.Count - 1; i >= 0; i--)
        {
            if (i >= activeBullets.Count) continue;   // 맞아서 화면의 탄이 모두 지워진 경우
            EnemyBulletController2D bullet = activeBullets[i];
            // SLOW FIELD: 기체 둘레에서는 탄의 시간이 느리게 감
            float step = slow > 0f && !bullet.soft && (bullet.basePosition - center).sqrMagnitude < Abilities.SlowReach * Abilities.SlowReach ? dt * (1f - slow) : dt;
            Vector2 p = bullet.Move(step);

            if (now >= bullet.despawnTime || p.x < left || p.x > right || p.y < bottom || p.y > top)
            {
                Pool.Despawn(bullet.gameObject);
                continue;
            }
            if (!hasPlayer || bullet.soft) continue;

            Vector2 toPlayer = center - p;
            float distance = toPlayer.sqrMagnitude;
            if (distance > 4f) continue;   // 멀리 있는 탄은 더 따질 필요 없음

            if (!bullet.grazed && !safe && distance <= grazeReach * grazeReach)
            {
                // 아슬아슬하게 스쳐 지나가면 점수 (탄 하나에 한 번)
                bullet.grazed = true;
                ScoreKeeper.AddGraze(Vector2.Lerp(p, center, 0.4f));
            }

            bool was = bullet.touching;
            bullet.touching = bullet.Touches(toPlayer, radius, step);
            if (!bullet.touching || was || safe) continue;

            player.TakeDamage(bullet.damage);
            FairPlay.AfterHit(player);
            Pool.Despawn(bullet.gameObject);
            safe = player.IsInvulnerable || !player.IsAlive;
        }
    }

    private Vector2 Move(float dt)
    {
        if (age < AppearTime)
            body.localScale = baseScale * Mathf.Lerp(AppearScale, 1f, Ease.OutQuad(Mathf.Clamp01((age + dt) / AppearTime)));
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
        body.position = new Vector3(p.x, p.y, depth);
        return p;
    }

    /// <summary>기체 중심이 탄의 몸통(앞뒤로 긴 캡슐)에 닿았는지. 프레임이 끊겨도 건너뛰지 않게 이번에 지나온 길도 포함</summary>
    private bool Touches(Vector2 toPlayer, float playerRadius, float dt)
    {
        float scale = baseScale.x;
        float ahead = Vector2.Dot(toPlayer, forward) - hitForward * scale;
        float half = hitHalfLength * scale;
        float back = half + velocity.magnitude * dt;
        float side = Vector2.Dot(toPlayer, new Vector2(-forward.y, forward.x));
        float along = ahead > half ? ahead - half : ahead < -back ? ahead + back : 0f;
        float reach = hitRadius * scale + playerRadius;
        return side * side + along * along <= reach * reach;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        activeBullets.Clear();
        softCount = 0;
        likePrefab = null;
    }
}
