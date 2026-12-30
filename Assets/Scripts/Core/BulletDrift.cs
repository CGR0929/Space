using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 탄의 위치를 메모리에서 읽어 대신 피해 주는 프로그램을 찾는다 (무한 모드만).
///
/// 두 탄을 늘 짝으로 흘려보낸다. 하나는 진짜 탄의 목록에 들어 있지만 그려지지 않고 맞지도 않는 탄, 하나는 목록에 없이 여기서만 셈하는 탄.
/// 둘은 똑같은 규칙으로 아무렇게나 정하므로, 화면을 보고 하는 사람은 아무리 잘 피해도 두 탄에 같은 비율로 닿는다.
/// 목록을 읽는 프로그램만 앞의 탄을 피한다. 한쪽만 계속 피한 것이 우연일 확률이 백만분의 일보다 작아지면 FairPlay에 알린다.
/// </summary>
public static class BulletDrift
{
    private struct Pair
    {
        public EnemyBulletController2D listed;
        public int life;
        public Vector2 at, velocity;
        public float reach, until;
        public bool listedTouched, otherTouched;
    }

    private const float Every = 0.16f;
    private const int Most = 16;
    // 닿았다고 보는 거리의 여유. 프로그램은 탄에서 이만큼은 떨어져 다님
    private const float Near = 0.15f;
    // 프로그램이라면 닿는 것 가운데 목록의 탄은 열에 하나(잘 피함)나 넷에 하나(덜 피함)라고 보고, 사람(둘 가운데 하나)일 때와 견줌
    private const float SharpShare = 0.1f, LooseShare = 0.25f;
    private const float Limit = 14.5f;   // e^14.5: 우연히 넘을 확률이 이백만분의 일

    private static readonly List<Pair> pairs = new List<Pair>(Most);
    private static float next, sharp, loose;
    private static Vector2 lastPosition, playerVelocity;

    /// <summary>프로그램이라는 증거의 크기 (0부터, Limit을 넘으면 걸림)</summary>
    public static float Evidence => Mathf.Max(sharp, loose);
    /// <summary>목록의 탄과 대조용 탄에 닿은 수 (시험용)</summary>
    public static int ListedTouches { get; private set; }
    public static int OtherTouches { get; private set; }

    public static void Begin()
    {
        pairs.Clear();
        next = sharp = loose = 0f;
        ListedTouches = OtherTouches = 0;
    }

    /// <summary>모든 탄이 움직인 뒤 매 프레임 (EnemyBulletRunner)</summary>
    public static void Step(float dt)
    {
        PlayerHealth player = PlayerHealth.Current;
        if (!Endless.Active || player == null || !player.IsAlive || GameManager.IsStageCleared || GameFlow.InCutscene) return;

        Vector2 me = player.transform.position;
        playerVelocity = Vector2.Lerp(playerVelocity, Vector2.ClampMagnitude((me - lastPosition) / dt, 12f), Mathf.Clamp01(dt * 8f));
        lastPosition = me;
        bool open = !player.IsInvulnerable;

        for (int i = pairs.Count - 1; i >= 0; i--)
        {
            Pair p = pairs[i];
            // 화면을 비울 때는 둘 다 함께 사라짐
            if (Time.time >= p.until || p.listed == null || p.listed.Life != p.life || !p.listed.isActiveAndEnabled)
            {
                if (p.listed != null && p.listed.Life == p.life && p.listed.isActiveAndEnabled) Pool.Despawn(p.listed.gameObject);
                pairs.RemoveAt(i);
                continue;
            }
            p.at += p.velocity * dt;
            float reach = p.reach + player.HitRadius;
            if (open && !p.listedTouched && ((Vector2)p.listed.transform.position - me).sqrMagnitude < reach * reach) { p.listedTouched = true; Count(true); }
            if (open && !p.otherTouched && (p.at - me).sqrMagnitude < reach * reach) { p.otherTouched = true; Count(false); }
            pairs[i] = p;
        }

        if (!open || Time.time < next || pairs.Count >= Most) return;
        next = Time.time + Every * Random.Range(0.7f, 1.3f);
        Aim(me, out Vector2 from, out Vector2 velocity, out float time);
        EnemyBulletController2D listed = EnemyBulletController2D.SpawnSoft(from, velocity);
        if (listed == null) return;
        // 두 탄이 똑같은 규칙과 똑같은 수명을 갖게 함
        Aim(me, out Vector2 other, out Vector2 otherVelocity, out float otherTime);
        pairs.Add(new Pair
        {
            listed = listed, life = listed.Life, at = other, velocity = otherVelocity,
            reach = listed.WorldRadius + Near, until = Time.time + Mathf.Max(time, otherTime),
        });
    }

    /// <summary>화면 위쪽 어딘가에서 지금 기체가 있는 곳이나 가고 있는 곳으로</summary>
    private static void Aim(Vector2 me, out Vector2 from, out Vector2 velocity, out float time)
    {
        from = me + BulletPatterns.Direction(Random.Range(25f, 155f)) * Random.Range(3.6f, 5.5f);
        from.x = Mathf.Clamp(from.x, Playfield.Left, Playfield.Right);
        from.y = Mathf.Min(from.y, Playfield.Top);
        float speed = Random.Range(3.4f, 5.2f);
        Vector2 target = me + playerVelocity * (Vector2.Distance(from, me) / speed * Random.value) + Random.insideUnitCircle * 0.3f;
        target = Playfield.Clamp(target, new Vector2(0.4f, 0.4f));
        velocity = (target - from).normalized * speed;
        time = Vector2.Distance(from, target) / speed + 0.35f;
    }

    private static void Count(bool listed)
    {
        if (listed) ListedTouches++;
        else OtherTouches++;
        sharp = Weigh(sharp, listed, SharpShare);
        loose = Weigh(loose, listed, LooseShare);
        if (Evidence >= Limit) FairPlay.Flag("autoplay");
    }

    private static float Weigh(float evidence, bool listed, float share) =>
        Mathf.Max(0f, evidence + Mathf.Log(2f * (listed ? share : 1f - share)));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Begin();
}
