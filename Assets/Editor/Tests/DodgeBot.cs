using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보스 탄막 난이도를 숫자로 비교하기 위한 자동 회피 봇.
/// 사람처럼 0.2초마다 한 번씩 8방향(또는 정지)을 골라 움직이며, 앞으로 0.8초 동안 탄과 가장 덜 부딪히는 쪽을 택한다.
/// </summary>
public static class DodgeBot
{
    const float DecisionInterval = 0.2f;
    const float LookAhead = 0.8f;
    const float StepTime = 0.05f;
    const float Margin = 0.22f;   // 이만큼은 여유를 두고 피하려 함

    struct Threat { public Vector2 p, v, axis; public float half, radius; }

    static readonly List<Threat> threats = new List<Threat>();
    static Vector2 move;
    static float nextDecision;
    static int lastFrame;

    public static void Reset() { move = Vector2.zero; nextDecision = 0f; }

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
            for (int i = 0; i < 9; i++)
            {
                Vector2 dir = i == 8 ? Vector2.zero : new Vector2(Mathf.Cos(i * Mathf.PI / 4f), Mathf.Sin(i * Mathf.PI / 4f));
                float cost = Cost(position, dir * player.moveSpeed, radius, player.edgePadding);
                if (cost < best) { best = cost; move = dir * player.moveSpeed; }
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
        Vector2 home = Playfield.FromNormalized(0.5f, 0.2f);
        return cost + (end - home).magnitude * 0.6f;
    }
}
