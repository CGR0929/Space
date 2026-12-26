using UnityEngine;

/// <summary>
/// 자주 쓰는 연출 효과를 한 줄로 부르는 모음 (Resources/FX의 프리팹을 풀에서 꺼내 씀).
/// </summary>
public static class Effects
{
    private static GameObject sparks, impact, pickup, shockwave, glow;

    private static GameObject Load(ref GameObject cache, string name)
    {
        if (cache == null) cache = Resources.Load<GameObject>("FX/" + name);
        return cache;
    }

    /// <summary>폭발 불꽃 (적 처치·보스 폭발)</summary>
    public static void Sparks(Vector3 position, float scale = 1f)
    {
        Spawn(Load(ref sparks, "Sparks"), position, scale, null);
    }

    /// <summary>총알이 맞은 자리의 작은 불꽃</summary>
    public static void Impact(Vector3 position, Color? color = null)
    {
        Spawn(Load(ref impact, "Impact"), position, 1f, color);
    }

    /// <summary>아이템 획득 반짝임</summary>
    public static void Pickup(Vector3 position, Color color)
    {
        Spawn(Load(ref pickup, "Pickup"), position, 1f, color);
        Shockwave(position, 2.2f, color, 0.35f);
    }

    /// <summary>퍼져 나가는 고리</summary>
    public static void Shockwave(Vector3 position, float size, Color color, float duration = 0.4f)
    {
        GameObject prefab = Load(ref shockwave, "Shockwave");
        if (prefab == null) return;
        GameObject go = Pool.Spawn(prefab, position, Quaternion.identity);
        if (go != null && go.TryGetComponent(out ShockwaveEffect ring)) ring.Play(size, color, duration);
    }

    /// <summary>순간적으로 번쩍이는 빛</summary>
    public static void Glow(Vector3 position, float size, Color color, float duration = 0.15f)
    {
        GameObject prefab = Load(ref glow, "Glow");
        if (prefab == null) return;
        GameObject go = Pool.Spawn(prefab, position, Quaternion.identity);
        if (go != null && go.TryGetComponent(out ShockwaveEffect flash)) flash.Play(size, color, duration);
    }

    private static void Spawn(GameObject prefab, Vector3 position, float scale, Color? color)
    {
        if (prefab == null) return;
        GameObject go = Pool.Spawn(prefab, position, Quaternion.identity);
        if (go != null && go.TryGetComponent(out PooledEffect fx)) fx.Play(scale, color);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        sparks = impact = pickup = shockwave = glow = null;
    }
}
