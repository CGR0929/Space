using UnityEngine;

/// <summary>
/// 탄막 발사 도우미: 방향 계산과 총알 꺼내기를 한 곳에서.
/// 각도는 오른쪽 = 0도, 반시계 방향 (아래 = -90도).
/// </summary>
public static class BulletPatterns
{
    public const float Down = -90f;

    /// <summary>탄이 나오는 자리가 기체와 이보다 가까우면 쏘지 않음 (피할 수 없는 탄을 막음, 월드 단위)</summary>
    public const float SafeDistance = 1.1f;
    /// <summary>기체를 향한 탄은 나온 뒤 적어도 이만큼은 지나야 닿음 (보고 피할 수 있는 시간, 초)</summary>
    public const float SafeTime = 0.42f;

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

    /// <summary>난이도에 맞춘 탄 수</summary>
    public static int Scale(int count) => count <= 1 ? count : Difficulty.Scale(count, Difficulty.Settings.bulletCount);

    /// <summary>
    /// 난이도에 맞춘 조준탄 수. 가운데 탄이 플레이어를 향하도록 홀수를 유지하며 2발씩 조절.
    /// 조금만 줄이는 난이도(NORMAL)에서는 7발부터 줄인다
    /// </summary>
    public static int ScaleOdd(int count)
    {
        float multiplier = Difficulty.Settings.bulletCount;
        if (count <= 1 || Mathf.Approximately(multiplier, 1f)) return count;
        if (multiplier > 1f) return count + 2;
        return multiplier < 0.8f || count >= 7 ? Mathf.Max(1, count - 2) : count;
    }

    /// <summary>탄이 이만큼 떠 있으면 일반 적은 쏘지 않고 쉼 (피할 틈이 남고, 폰에서도 끊기지 않게)</summary>
    private const int CrowdedBullets = 260;
    public static bool Crowded => EnemyBulletController2D.ActiveCount >= CrowdedBullets;

    /// <summary>기체 코앞이라 쏘면 안 되는 자리인지. 빠른 탄일수록(speed는 난이도 배율을 곱하기 전) 더 멀리서부터 쏘지 않음</summary>
    public static bool TooClose(Vector2 position, float speed = 0f)
    {
        PlayerHealth player = PlayerHealth.Current;
        if (player == null) return false;
        float safe = Mathf.Max(SafeDistance, speed * Difficulty.Settings.bulletSpeed * SafeTime + 0.35f);
        return ((Vector2)player.transform.position - position).sqrMagnitude < safe * safe;
    }

    /// <summary>그 방향으로 쏘면 기체에 너무 빨리 닿는지 (다른 쪽으로 나가는 탄은 코앞에서도 괜찮음)</summary>
    private static bool TooSudden(Vector2 position, float degrees, float speed) =>
        TooClose(position) || TooClose(position, speed) && Mathf.Abs(Mathf.DeltaAngle(degrees, AngleTo(position, PlayerHealth.Current.transform.position))) < 40f;

    /// <summary>총알 하나 발사 (기체 코앞이면 쏘지 않고 null)</summary>
    public static EnemyBulletController2D Fire(GameObject prefab, Vector2 position, float degrees, float speed)
    {
        if (prefab == null || TooSudden(position, degrees, speed)) return null;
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

    /// <summary>offset 각도부터 count발을 360도로 고르게. curve = 날아가며 휘는 정도 (도/초)</summary>
    public static void Ring(GameObject prefab, Vector2 position, int count, float offset, float speed, float curve = 0f)
    {
        float step = 360f / Mathf.Max(1, count);
        for (int i = 0; i < count; i++)
        {
            EnemyBulletController2D bullet = Fire(prefab, position, offset + step * i, speed);
            if (bullet != null && curve != 0f) bullet.SetCurve(curve);
        }
    }

    /// <summary>화면 위에서 가로 한 줄로 내려오는 탄의 벽. gapX 주변(반폭 gapHalf)만 비워 둠</summary>
    public static void Curtain(GameObject prefab, int count, float gapX, float gapHalf, float speed)
    {
        float left = Playfield.Left + 0.2f, right = Playfield.Right - 0.2f;
        for (int i = 0; i < count; i++)
        {
            float x = Mathf.Lerp(left, right, i / (float)(count - 1));
            if (Mathf.Abs(x - gapX) < gapHalf) continue;
            Fire(prefab, new Vector2(x, Playfield.Top + 0.4f), Down, speed);
        }
    }
}
