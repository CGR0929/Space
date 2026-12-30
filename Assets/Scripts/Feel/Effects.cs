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

    /// <summary>싸우는 중에 새로 만드느라 멈칫하지 않도록 효과를 미리 준비 (라운드가 시작될 때)</summary>
    public static void Prewarm()
    {
        Pool.Prewarm(Load(ref sparks, "Sparks"), 5);
        Pool.Prewarm(Load(ref impact, "Impact"), 16);
        Pool.Prewarm(Load(ref pickup, "Pickup"), 2);
        Pool.Prewarm(Load(ref shockwave, "Shockwave"), 5);
        Pool.Prewarm(Load(ref glow, "Glow"), 5);
        // 화면에 한꺼번에 나오는 만큼 미리 만들어 둠 (모자라면 싸우는 중에 새로 만드느라 멈칫함)
        ScorePopup.Prewarm(10);
        ScoreGem.Prewarm(48);
        LastChancePrompt.Prewarm();
        ProceduralSfx.Prewarm();

#if UNITY_WEBGL && !UNITY_EDITOR
        // 브라우저는 셰이더를 처음 쓰는 순간에 준비하느라 멈칫한다 (예: 첫 필살기). 화면이 어두울 때 미리 준비
        if (shadersReady) return;
        shadersReady = true;
        float began = Time.realtimeSinceStartup;
        Shader.WarmupAllShaders();
        Debug.Log($"[Effects] shaders ready in {(Time.realtimeSinceStartup - began) * 1000f:F0} ms");
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private static bool shadersReady;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        sparks = impact = pickup = shockwave = glow = null;
    }
}
