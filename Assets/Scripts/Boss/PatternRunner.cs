using System;
using System.Collections;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 탄막 설정(BossPattern)을 실제로 쏘는 실행기. 보스와 중간 보스가 함께 쓴다.
/// </summary>
public class PatternRunner
{
    private readonly GameObject[] bullets;
    private readonly Transform[] firePoints;
    private readonly Func<Vector2> muzzle;
    private float spiralAngle;

    /// <param name="bullets">패턴의 bullet 번호가 가리키는 총알 프리팹들</param>
    /// <param name="muzzle">탄이 나가는 위치 (쏠 때마다 다시 읽음)</param>
    /// <param name="firePoints">정면 사격(Volley) 위치 (없어도 됨)</param>
    public PatternRunner(GameObject[] bullets, Func<Vector2> muzzle, Transform[] firePoints = null)
    {
        this.bullets = bullets;
        this.muzzle = muzzle;
        this.firePoints = firePoints;
    }

    /// <summary>총알을 미리 만들어 둠 (처음 쏠 때 끊기지 않게)</summary>
    public void Prewarm(int count)
    {
        if (bullets == null) return;
        foreach (GameObject prefab in bullets)
            if (prefab != null) Pool.Prewarm(prefab, count);
    }

    /// <summary>patterns를 차례로 끝없이 반복 (멈추려면 코루틴을 중단)</summary>
    public IEnumerator Loop(BossPattern[] patterns, float speedMultiplier, float delay)
    {
        if (delay > 0f) yield return new WaitForSeconds(delay);
        if (patterns == null || patterns.Length == 0) yield break;
        while (true)
        {
            foreach (BossPattern pattern in patterns)
            {
                yield return Run(pattern, speedMultiplier);
                yield return new WaitForSeconds(pattern.delayAfter * Difficulty.Settings.bossPause * Ease);
            }
        }
    }

    private Vector2 PlayerPosition
    {
        get
        {
            PlayerHealth player = PlayerHealth.Current;
            return player != null ? (Vector2)player.transform.position : muzzle() + Vector2.down * 10f;
        }
    }

    /// <summary>쏘는 간격과 쉬는 시간에 곱하는 값 (클수록 느긋함)</summary>
    public float Ease { get; set; } = 1f;

    /// <summary>패턴 하나를 repeat번 쏨</summary>
    public IEnumerator Run(BossPattern p, float speedMultiplier)
    {
        GameObject prefab = bullets != null && p.bullet >= 0 && p.bullet < bullets.Length ? bullets[p.bullet] : null;
        if (prefab == null) yield break;

        float speed = p.speed * speedMultiplier;
        float ringOffset = Random.Range(0f, 360f);
        int count = ScaledCount(p);
        // 나선은 팔 개수 대신 연사 간격으로 촘촘함을 조절
        bool spiral = p.type == BossPatternType.Spiral || p.type == BossPatternType.Flower;
        float interval = (spiral ? p.interval / Difficulty.Settings.bulletCount : p.interval) * Ease;
        GameObject second = p.secondBullet >= 0 && p.secondBullet < bullets.Length ? bullets[p.secondBullet] : prefab;
        float gapX = PlayerPosition.x;

        for (int r = 0; r < Mathf.Max(1, p.repeat); r++)
        {
            Vector2 origin = muzzle();
            switch (p.type)
            {
                case BossPatternType.Aimed:
                    BulletPatterns.Spread(prefab, origin, BulletPatterns.AngleTo(origin, PlayerPosition), count, p.spread, speed);
                    break;

                case BossPatternType.Fan:
                    BulletPatterns.Spread(prefab, origin, BulletPatterns.Down, count, p.spread, speed);
                    break;

                case BossPatternType.Ring:
                    BulletPatterns.Ring(prefab, origin, count, ringOffset + p.rotateStep * r, speed, r % 2 == 0 ? p.curve : -p.curve);
                    break;

                case BossPatternType.Spiral:
                    BulletPatterns.Ring(prefab, origin, p.count, spiralAngle, speed);
                    spiralAngle += p.rotateStep;
                    break;

                case BossPatternType.Flower:
                    BulletPatterns.Ring(prefab, origin, p.count, spiralAngle, speed, p.curve);
                    BulletPatterns.Ring(second, origin, p.count, -spiralAngle, speed, -p.curve);
                    spiralAngle += p.rotateStep;
                    break;

                case BossPatternType.Layers:
                    for (int layer = 0; layer < 3; layer++)
                        BulletPatterns.Ring(layer % 2 == 0 ? prefab : second, origin, count,
                            ringOffset + p.rotateStep * r + 180f / count * layer, speed * (1f - 0.18f * layer));
                    break;

                case BossPatternType.Curtain:
                    // 빈틈은 앞 줄에서 따라갈 수 있을 만큼만 옮겨 감
                    gapX = Mathf.Clamp(gapX + Random.Range(-2.2f, 2.2f), Playfield.Left + 1.2f, Playfield.Right - 1.2f);
                    BulletPatterns.Curtain(prefab, count, gapX, 1.05f, speed);
                    break;

                case BossPatternType.Sine:
                    FireSine(prefab, origin, p, count, speed, r);
                    break;

                case BossPatternType.Volley:
                    if (firePoints != null)
                        foreach (Transform point in firePoints)
                            if (point != null) BulletPatterns.Fire(prefab, point.position, BulletPatterns.Down, speed);
                    break;
            }

            if (r < p.repeat - 1) yield return new WaitForSeconds(interval);
        }
    }

    /// <summary>난이도에 맞춘 탄 수. 조준탄은 가운데 탄이 플레이어를 향하도록 홀수를 유지</summary>
    private static int ScaledCount(BossPattern p)
    {
        switch (p.type)
        {
            case BossPatternType.Spiral:
            case BossPatternType.Flower: return p.count;
            case BossPatternType.Aimed: return BulletPatterns.ScaleOdd(p.count);
            case BossPatternType.Curtain: return Mathf.Max(12, BulletPatterns.Scale(p.count));
            default: return BulletPatterns.Scale(p.count);
        }
    }

    private static void FireSine(GameObject prefab, Vector2 origin, BossPattern p, int count, float speed, int round)
    {
        count = Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            float k = count > 1 ? i / (float)(count - 1) - 0.5f : 0f;
            EnemyBulletController2D bullet = BulletPatterns.Fire(prefab, origin, BulletPatterns.Down + p.spread * k, speed);
            // 이웃한 탄끼리 반대로 흔들려 그물처럼 보이게
            if (bullet != null) bullet.SetWave(p.waveAmplitude, p.waveFrequency, (i + round) % 2 == 0 ? 0f : Mathf.PI);
        }
    }
}
