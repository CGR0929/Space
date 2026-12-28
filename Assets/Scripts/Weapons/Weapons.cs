using System.Collections.Generic;
using UnityEngine;

/// <summary>무기 종류 (PlayerShooting의 총알 프리팹, 선택 카드 그림과 같은 순서)</summary>
public enum WeaponType { Vulcan, Gatling, Cannon, Spread, Homing, Lance }

/// <summary>총알이 나가는 모양</summary>
public enum FirePattern
{
    /// <summary>나란히 여러 줄</summary>
    Parallel,
    /// <summary>양쪽 총구에서 번갈아, 조금씩 흩어지며</summary>
    Alternate,
    /// <summary>부채꼴</summary>
    Fan,
    /// <summary>양옆으로 튀어나와 적을 따라감</summary>
    Missiles,
}

/// <summary>무기 하나의 성능. 배열은 강화 단계(1~3)별 값</summary>
public class WeaponSpec
{
    public WeaponType type;
    public string label;
    public FirePattern pattern;
    /// <summary>발사 간격 (초)</summary>
    public float[] interval;
    /// <summary>한 발의 피해</summary>
    public float[] damage;
    /// <summary>한 번에 나가는 총알 수</summary>
    public int[] shots;
    /// <summary>벌어지는 각도 (도): 부채꼴은 전체 폭, 나머지는 총알 하나당</summary>
    public float[] spread;
    /// <summary>나란히 나가는 줄 사이의 거리 (월드 단위)</summary>
    public float spacing = 0.26f;
    /// <summary>맞은 자리의 폭발 반경 (월드 단위, 0이면 없음)</summary>
    public float[] splash = { 0f, 0f, 0f };
    /// <summary>쏠 때의 화면 흔들림</summary>
    public float shake;
    /// <summary>발사음 음량과, 몇 번 쏠 때마다 소리를 낼지</summary>
    public float volume = 0.45f;
    public int soundEvery = 1;
    /// <summary>총구 섬광·HUD 이름의 색</summary>
    public Color color;
}

/// <summary>
/// 무기 목록. 스테이지를 깰 때마다 새 무기를 고를 수 있고(WeaponSelect), 저마다 공격력과 연사 속도의 장단점이 다르다.
/// </summary>
public static class Weapons
{
    public const int LevelCount = 3;

    private static readonly WeaponSpec[] table =
    {
        // 기본: 공격력도 속도도 보통
        new WeaponSpec
        {
            type = WeaponType.Vulcan, label = "VULCAN", pattern = FirePattern.Parallel,
            interval = new[] { 0.16f, 0.16f, 0.16f }, damage = new[] { 0.5f, 0.45f, 0.42f }, shots = new[] { 2, 3, 4 },
            spread = new[] { 0f, 1.5f, 2f }, volume = 0.38f, color = new Color(1f, 0.72f, 0.25f),
        },
        // 약하지만 매우 빠름
        new WeaponSpec
        {
            type = WeaponType.Gatling, label = "GATLING", pattern = FirePattern.Alternate,
            interval = new[] { 0.045f, 0.04f, 0.04f }, damage = new[] { 0.32f, 0.37f, 0.24f }, shots = new[] { 1, 1, 2 },
            spread = new[] { 2.2f, 2.4f, 2.8f }, volume = 0.2f, soundEvery = 2, color = new Color(1f, 0.95f, 0.45f),
        },
        // 느리지만 한 방이 강하고 폭발함
        new WeaponSpec
        {
            type = WeaponType.Cannon, label = "CANNON", pattern = FirePattern.Parallel,
            interval = new[] { 0.8f, 0.78f, 0.74f }, damage = new[] { 6f, 8f, 10f }, shots = new[] { 1, 1, 1 },
            spread = new[] { 0f, 0f, 0f }, splash = new[] { 1.1f, 1.35f, 1.6f }, shake = 0.1f, volume = 0.55f,
            color = new Color(1f, 0.45f, 0.2f),
        },
        // 넓게 퍼짐. 가까울수록 많이 맞음
        new WeaponSpec
        {
            type = WeaponType.Spread, label = "SPREAD", pattern = FirePattern.Fan,
            interval = new[] { 0.32f, 0.32f, 0.32f }, damage = new[] { 0.8f, 0.8f, 0.85f }, shots = new[] { 5, 7, 9 },
            spread = new[] { 42f, 54f, 64f }, volume = 0.4f, color = new Color(0.45f, 1f, 0.6f),
        },
        // 적을 따라감. 대신 약함
        new WeaponSpec
        {
            type = WeaponType.Homing, label = "HOMING", pattern = FirePattern.Missiles,
            interval = new[] { 0.36f, 0.34f, 0.34f }, damage = new[] { 0.95f, 1.2f, 0.85f }, shots = new[] { 2, 2, 4 },
            spread = new[] { 38f, 38f, 30f }, volume = 0.3f, color = new Color(1f, 0.55f, 0.85f),
        },
        // 적을 꿰뚫고 지나감
        new WeaponSpec
        {
            type = WeaponType.Lance, label = "LANCE", pattern = FirePattern.Parallel,
            interval = new[] { 0.42f, 0.4f, 0.38f }, damage = new[] { 2.3f, 3f, 1.9f }, shots = new[] { 1, 1, 2 },
            spread = new[] { 0f, 0f, 0f }, spacing = 0.5f, volume = 0.4f, color = new Color(0.45f, 0.9f, 1f),
        },
    };

    public static int Count => table.Length;
    public static WeaponSpec Get(WeaponType type) => table[(int)type];

    // 이번 게임에서 이미 카드로 나왔거나 써 본 무기 (아직 못 본 무기를 먼저 보여주기 위함)
    private static readonly HashSet<WeaponType> seen = new HashSet<WeaponType>();

    /// <summary>새 게임: 처음 보는 무기부터 다시</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void BeginRun() => seen.Clear();

    /// <summary>선택 카드로 보여줄 무기들. 지금 무기는 빼고, 아직 안 나온 무기를 먼저 섞어서 고른다</summary>
    public static List<WeaponType> Offer(WeaponType current, int count)
    {
        seen.Add(current);
        var fresh = new List<WeaponType>();
        var rest = new List<WeaponType>();
        foreach (WeaponSpec spec in table)
        {
            if (spec.type == current) continue;
            (seen.Contains(spec.type) ? rest : fresh).Add(spec.type);
        }
        Shuffle(fresh);
        Shuffle(rest);
        fresh.AddRange(rest);
        if (fresh.Count > count) fresh.RemoveRange(count, fresh.Count - count);
        foreach (WeaponType type in fresh) seen.Add(type);
        return fresh;
    }

    private static void Shuffle(List<WeaponType> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}
