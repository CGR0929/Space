using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보스 탄막 난이도를 숫자로 비교하기 위한 자동 회피 봇.
/// 사람처럼 0.2초마다 한 번씩 8방향(보통·저속) 또는 정지를 골라 움직이며, 앞으로 0.8초 동안 탄과 가장 덜 부딪히는 쪽을 택한다.
/// </summary>
public static class DodgeBot
{
    const float DecisionInterval = 0.2f;
    const float LookAhead = 0.8f;
    const float StepTime = 0.05f;
    const float Margin = 0.22f;   // 이만큼은 여유를 두고 피하려 함

    /// <summary>돌아가려는 자리 (비워두면 아래쪽 가운데). 전체 플레이 봇은 적 아래나 아이템을 가리킴</summary>
    public static Vector2? Goal;
    static readonly Dictionary<Enemy, Vector3> lastPositions = new Dictionary<Enemy, Vector3>();
    static float lastCollect;

    struct Threat { public Vector2 p, v, axis; public float half, radius; }

    static readonly List<Threat> threats = new List<Threat>();
    static Vector2 move;
    static float nextDecision;
    static int lastFrame;

    public static void Reset() { move = Vector2.zero; nextDecision = 0f; Goal = null; lastPositions.Clear(); }

    /// <summary>한 프레임 움직임 (같은 프레임에 여러 번 불러도 한 번만)</summary>
    public static void Tick(PlayerController player)
    {
        if (player == null || lastFrame == Time.frameCount) return;
        lastFrame = Time.frameCount;

        Vector2 position = player.transform.position;
        if (Time.time >= nextDecision)
        {
            nextDecision = Time.time + DecisionInterval;
            Collect();
            float radius = player.GetComponent<Collider2D>().bounds.extents.x;
            float best = float.MaxValue;
            for (int i = 0; i < 17; i++)
            {
                Vector2 dir = i == 16 ? Vector2.zero : new Vector2(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f));
                float speed = player.moveSpeed * (i < 8 ? 1f : player.focusMultiplier);
                float cost = Cost(position, dir * speed, radius, player.edgePadding);
                if (cost < best) { best = cost; move = dir * speed; }
            }
        }

        position = Playfield.Clamp(position + move * Time.deltaTime, player.edgePadding);
        player.transform.position = new Vector3(position.x, position.y, player.transform.position.z);
    }

    static void Collect()
    {
        threats.Clear();
        foreach (EnemyBulletController2D b in Object.FindObjectsByType<EnemyBulletController2D>())
        {
            Vector2 axis = -b.transform.right;
            Vector2 size = b.GetComponent<SpriteRenderer>().sprite.bounds.size * (Vector2)b.transform.lossyScale;
            var circle = b.GetComponent<CircleCollider2D>();
            float radius = circle != null ? circle.bounds.extents.x : size.y * 0.45f;
            threats.Add(new Threat
            {
                p = b.transform.position, v = axis * b.CurrentSpeed, axis = axis, radius = radius,
                half = circle != null ? 0f : Mathf.Max(0f, size.x * 0.5f - radius),
            });
        }
        // 부딪히면 아픈 적: 최근 움직임대로 계속 온다고 보고, 돌진 조준선은 긴 막대로 봄
        float dt = Mathf.Max(0.001f, Time.time - lastCollect);
        lastCollect = Time.time;
        foreach (Enemy e in Object.FindObjectsByType<Enemy>())
        {
            if (e.contactRadius <= 0f) continue;
            Vector2 now = e.transform.position;
            Vector2 v = lastPositions.TryGetValue(e, out Vector3 before) && dt < 0.5f ? (now - (Vector2)before) / dt : Vector2.zero;
            if (v.magnitude > 20f) v = Vector2.zero;
            lastPositions[e] = now;
            bool aiming = e is ChargerEnemy c && c.aimLine.enabled;
            Vector2 axis = -e.transform.right;
            threats.Add(new Threat { p = aiming ? now + axis * 7f : now, v = aiming ? Vector2.zero : v, axis = axis, half = aiming ? 7f : 0f, radius = e.contactRadius - 0.1f });
        }
    }

    static float Cost(Vector2 start, Vector2 velocity, float radius, Vector2 padding)
    {
        float cost = 0f;
        for (float t = StepTime; t <= LookAhead; t += StepTime)
        {
            // 정한 방향으로 결정 간격만큼 움직인 뒤 멈춘다고 가정
            Vector2 p = Playfield.Clamp(start + velocity * Mathf.Min(t, DecisionInterval), padding);
            foreach (Threat b in threats)
            {
                Vector2 d = p - (b.p + b.v * t);
                float along = Mathf.Clamp(Vector2.Dot(d, b.axis), -b.half, b.half);
                float clearance = (d - b.axis * along).magnitude - b.radius - radius;
                if (clearance < 0f) cost += 100f / (t + 0.1f);
                else if (clearance < Margin) cost += 8f * (Margin - clearance) / (t + 0.1f);
            }
        }
        // 아래쪽 가운데로 돌아가려는 성향
        Vector2 end = Playfield.Clamp(start + velocity * DecisionInterval, padding);
        Vector2 home = Goal ?? Playfield.FromNormalized(0.5f, 0.2f);
        return cost + (end - home).magnitude * 0.6f;
    }
}
