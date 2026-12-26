using UnityEngine;

/// <summary>
/// 탄막 발사 도우미: 방향 계산과 총알 꺼내기를 한 곳에서.
/// 각도는 오른쪽 = 0도, 반시계 방향 (아래 = -90도).
/// </summary>
public static class BulletPatterns
{
    public const float Down = -90f;

    public static Vector2 Direction(float degrees)
    {
        float r = degrees * Mathf.Deg2Rad;
        return new Vector2(Mathf.Cos(r), Mathf.Sin(r));
    }

    public static float AngleTo(Vector2 from, Vector2 to)
    {
        Vector2 d = to - from;
        if (d.sqrMagnitude < 0.0001f) return Down;
        return Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
    }

    /// <summary>총알 하나 발사</summary>
    public static EnemyBulletController2D Fire(GameObject prefab, Vector2 position, float degrees, float speed)
    {
        if (prefab == null) return null;
        GameObject go = Pool.Spawn(prefab, position, Quaternion.identity);
        if (go == null || !go.TryGetComponent(out EnemyBulletController2D bullet)) return null;
        bullet.Launch(Direction(degrees), speed);
        return bullet;
    }

    /// <summary>center 각도를 중심으로 count발을 spread 각도 안에 고르게</summary>
    public static void Spread(GameObject prefab, Vector2 position, float center, int count, float spread, float speed)
    {
        if (count <= 1)
        {
            Fire(prefab, position, center, speed);
            return;
        }
        float start = center - spread * 0.5f;
        float step = spread / (count - 1);
        for (int i = 0; i < count; i++)
            Fire(prefab, position, start + step * i, speed);
    }

    /// <summary>offset 각도부터 count발을 360도로 고르게</summary>
    public static void Ring(GameObject prefab, Vector2 position, int count, float offset, float speed)
    {
        float step = 360f / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
            Fire(prefab, position, offset + step * i, speed);
    }
}
