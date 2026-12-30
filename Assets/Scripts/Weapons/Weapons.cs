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

/// <summary>
/// 무기 등급(I~IV)에서 달라지는 점. 스테이지를 깨고 같은 무기의 업그레이드 카드를 고르면 한 등급 오른다.
/// 강화 단계(캡슐 아이템, 1~3)의 성능에 곱하거나 더해진다.
/// </summary>
public class WeaponMark
{
    /// <summary>한 발의 피해 배율</summary>
    public float power = 1f;
    /// <summary>한 번에 더 나가는 총알 수</summary>
    public int shots;
    /// <summary>퍼지는 각도 배율</summary>
    public float spread = 1f;
    /// <summary>맞은 자리의 폭발 반경에 더해지는 값 (월드 단위)</summary>
    public float splash;
    /// <summary>적을 꿰뚫고 지나가는지</summary>
    public bool pierce;
    /// <summary>총알 크기 배율</summary>
    public float size = 1f;
    /// <summary>양옆 보조포: 한쪽 문 수, 벌어지는 각도(도), 본 총알 대비 피해</summary>
    public int sideShots;
    public float sideAngle = 14f;
    public float sidePower = 0.35f;
    /// <summary>폭발할 때 사방으로 튀는 파편 수</summary>
    public int fragments;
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
    /// <summary>등급 I~IV의 특징</summary>
    public WeaponMark[] marks;
    /// <summary>
    /// 무한 모드에서 최고 등급일 때의 피해 배율. 거기서는 무기를 끝까지 키워 오래 쓰므로,
    /// 다른 무기로 바꿔도 크게 약해지지 않게 무기 사이의 화력 차이를 줄인다
    /// </summary>
    public float[] endless = { 1f, 1f, 1f };
    /// <summary>총구 섬광·HUD 이름의 색</summary>
    public Color color;

    /// <summary>한 번 쏠 때 나가는 총알 수 (양옆 보조포까지)</summary>
    public int ShotsPerVolley(int level, int mark) => shots[level] + marks[mark - 1].shots + marks[mark - 1].sideShots * 2;
}

/// <summary>
/// 무기 목록. 스테이지를 깰 때마다 쓰던 무기를 한 등급 올리거나 새 무기로 바꿀 수 있고(WeaponSelect),
/// 저마다 공격력과 연사 속도의 장단점이 다르다. 최고 등급 뒤(무한 모드)에는 공격력이나 공격 속도를 계속 강화한다.
/// </summary>
public static class Weapons
{
    /// <summary>총 강화(캡슐 아이템) 단계 수</summary>
    public const int LevelCount = 3;
    /// <summary>무기 등급 수 (I~IV)</summary>
    public const int MarkCount = 4;
    /// <summary>최고 등급에서 강화 카드를 고를 때마다 더해지는 공격력 또는 공격 속도 (처음 성능의 비율)</summary>
    public const float BoostStep = 0.15f;
    /// <summary>다른 무기로 바꿀 때 이어받는 강화의 비율</summary>
    public const float BoostKept = 0.8f;

    private static readonly string[] numerals = { "I", "II", "III", "IV" };
    public static string Numeral(int mark) => numerals[Mathf.Clamp(mark, 1, MarkCount) - 1];

    private static readonly WeaponSpec[] table =
    {
        // 기본: 공격력도 속도도 보통
        new WeaponSpec
        {
            type = WeaponType.Vulcan, label = "VULCAN", pattern = FirePattern.Parallel,
            interval = new[] { 0.16f, 0.16f, 0.16f }, damage = new[] { 0.5f, 0.45f, 0.42f }, shots = new[] { 2, 3, 4 },
            spread = new[] { 0f, 1.5f, 2f }, volume = 0.38f, color = new Color(0.82f, 0.9f, 1f),
            endless = new[] { 1.55f, 1.55f, 1.7f },
            marks = new[]
            {
                new WeaponMark(),
                new WeaponMark { sideShots = 1, sideAngle = 13f, sidePower = 0.35f },
                new WeaponMark { shots = 1, power = 0.95f, sideShots = 1, sideAngle = 13f, sidePower = 0.4f },
                new WeaponMark { shots = 1, power = 1.05f, sideShots = 2, sideAngle = 11f, sidePower = 0.45f },
            },
        },
        // 약하지만 매우 빠름
        new WeaponSpec
        {
            type = WeaponType.Gatling, label = "GATLING", pattern = FirePattern.Alternate,
            interval = new[] { 0.045f, 0.04f, 0.04f }, damage = new[] { 0.32f, 0.37f, 0.24f }, shots = new[] { 1, 1, 2 },
            spread = new[] { 2.2f, 2.4f, 2.8f }, volume = 0.2f, soundEvery = 2, color = new Color(0.8f, 1f, 0.4f),
            endless = new[] { 1.1f, 1.15f, 1.35f },
            marks = new[]
            {
                new WeaponMark(),
                new WeaponMark { power = 1.2f, spread = 0.6f },
                new WeaponMark { shots = 1, power = 0.85f, spread = 0.7f },
                new WeaponMark { shots = 1, power = 0.98f, spread = 0.7f, pierce = true, size = 1.2f },
            },
        },
        // 느리지만 한 방이 강하고 폭발함
        new WeaponSpec
        {
            type = WeaponType.Cannon, label = "CANNON", pattern = FirePattern.Parallel,
            interval = new[] { 0.8f, 0.78f, 0.74f }, damage = new[] { 6f, 8f, 10f }, shots = new[] { 1, 1, 1 },
            spread = new[] { 0f, 0f, 0f }, splash = new[] { 1.1f, 1.35f, 1.6f }, shake = 0.1f, volume = 0.55f,
            color = new Color(1f, 0.45f, 0.2f),
            spacing = 0.7f,
            marks = new[]
            {
                new WeaponMark(),
                new WeaponMark { power = 1.2f, splash = 0.4f, size = 1.2f },
                new WeaponMark { shots = 1, power = 0.72f, splash = 0.4f, size = 1.1f },
                new WeaponMark { shots = 1, power = 0.8f, splash = 0.6f, size = 1.25f, fragments = 10 },
            },
        },
        // 넓게 퍼짐. 가까울수록 많이 맞음
        new WeaponSpec
        {
            type = WeaponType.Spread, label = "SPREAD", pattern = FirePattern.Fan,
            interval = new[] { 0.32f, 0.32f, 0.32f }, damage = new[] { 0.8f, 0.8f, 0.85f }, shots = new[] { 5, 7, 9 },
            spread = new[] { 42f, 54f, 64f }, volume = 0.4f, color = new Color(0.45f, 1f, 0.6f),
            marks = new[]
            {
                new WeaponMark(),
                new WeaponMark { shots = 2 },
                new WeaponMark { shots = 4, spread = 1.1f, pierce = true },
                new WeaponMark { shots = 6, power = 1.2f, spread = 1.2f, pierce = true },
            },
        },
        // 기체 앞쪽의 적을 따라감. 대신 약하고, 한자리에 가만히 있으면 따라가지 않음
        new WeaponSpec
        {
            type = WeaponType.Homing, label = "HOMING", pattern = FirePattern.Missiles,
            interval = new[] { 0.36f, 0.34f, 0.34f }, damage = new[] { 0.78f, 0.98f, 0.7f }, shots = new[] { 2, 2, 4 },
            spread = new[] { 38f, 38f, 30f }, volume = 0.3f, color = new Color(1f, 0.55f, 0.85f),
            endless = new[] { 1.35f, 1.4f, 1.6f },
            marks = new[]
            {
                new WeaponMark(),
                new WeaponMark { shots = 2, power = 0.6f, spread = 0.85f },
                new WeaponMark { shots = 2, power = 0.74f, spread = 0.85f, splash = 0.75f },
                new WeaponMark { shots = 4, power = 0.64f, spread = 0.75f, splash = 0.75f },
            },
        },
        // 적을 꿰뚫고 지나감
        new WeaponSpec
        {
            type = WeaponType.Lance, label = "LANCE", pattern = FirePattern.Parallel,
            interval = new[] { 0.42f, 0.4f, 0.38f }, damage = new[] { 2.3f, 3f, 1.9f }, shots = new[] { 1, 1, 2 },
            spread = new[] { 0f, 0f, 0f }, spacing = 0.5f, volume = 0.4f, color = new Color(0.45f, 0.9f, 1f),
            endless = new[] { 1.15f, 1.2f, 1.4f },
            marks = new[]
            {
                new WeaponMark(),
                new WeaponMark { power = 1.25f, size = 1.5f },
                new WeaponMark { shots = 1, power = 0.8f, size = 1.3f },
                new WeaponMark { shots = 1, power = 0.95f, size = 1.5f, sideShots = 1, sideAngle = 18f, sidePower = 0.7f },
            },
        },
    };

    public static int Count => table.Length;
    public static WeaponSpec Get(WeaponType type) => table[(int)type];

    // 이번 게임에서 이미 카드로 나왔거나 써 본 무기 (아직 못 본 무기를 먼저 보여주기 위함)
    private static readonly HashSet<WeaponType> seen = new HashSet<WeaponType>();

    /// <summary>새 게임: 처음 보는 무기부터 다시</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void BeginRun() => seen.Clear();

    /// <summary>무한 모드의 무기 균형 배율 (등급이 오를수록 온전히 적용)</summary>
    public static float EndlessPower(WeaponSpec spec, int mark, int level) =>
        Endless.Active ? Mathf.Lerp(1f, spec.endless[level], (mark - 1f) / (MarkCount - 1f)) : 1f;

    /// <summary>
    /// 선택 카드로 보여줄 무기들. 가운데는 언제나 지금 무기의 다음 등급이고, 나머지는 새 무기(지금과 같은 등급)다.
    /// 이미 최고 등급이면 왼쪽과 가운데는 지금 무기의 공격력·공격 속도 강화, 오른쪽만 새 무기다.
    /// 새 무기는 아직 안 나온 것부터 섞어서 고르고, 지금까지의 강화를 대부분(BoostKept) 이어받는다.
    /// </summary>
    public static List<WeaponOffer> Offer(PlayerShooting gun, int count)
    {
        WeaponType current = gun.Weapon;
        int mark = gun.Mark;
        bool best = mark >= MarkCount;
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

        var offers = new List<WeaponOffer>();
        int next = 0;
        for (int i = 0; i < count; i++)
        {
            if (best && i <= count / 2)
            {
                bool power = i < count / 2;
                offers.Add(new WeaponOffer(current, mark, power ? OfferKind.Power : OfferKind.Speed,
                    gun.PowerBoost + (power ? BoostStep : 0f), gun.SpeedBoost + (power ? 0f : BoostStep)));
                continue;
            }
            if (i == count / 2)
            {
                offers.Add(new WeaponOffer(current, mark + 1, OfferKind.Upgrade, gun.PowerBoost, gun.SpeedBoost));
                continue;
            }
            WeaponType type = fresh[next++];
            seen.Add(type);
            offers.Add(new WeaponOffer(type, mark, OfferKind.New, gun.PowerBoost * BoostKept, gun.SpeedBoost * BoostKept));
        }
        return offers;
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

/// <summary>선택 카드의 종류: 새 무기, 쓰던 무기의 다음 등급, 최고 등급 무기의 공격력·공격 속도 강화</summary>
public enum OfferKind { New, Upgrade, Power, Speed }

/// <summary>선택 카드 한 장: 어떤 무기를 몇 등급으로, 강화를 얼마나 갖고</summary>
public readonly struct WeaponOffer
{
    public readonly WeaponType type;
    /// <summary>골랐을 때의 등급 (1~4)</summary>
    public readonly int mark;
    public readonly OfferKind kind;
    /// <summary>골랐을 때의 공격력·공격 속도 강화 (0.15 = 15%)</summary>
    public readonly float power, speed;

    /// <summary>쓰던 무기를 키우는 카드인지 (아니면 새 무기)</summary>
    public bool KeepsWeapon => kind != OfferKind.New;

    public WeaponOffer(WeaponType type, int mark, OfferKind kind, float power = 0f, float speed = 0f)
    {
        this.type = type;
        this.mark = mark;
        this.kind = kind;
        this.power = power;
        this.speed = speed;
    }

    public override string ToString() => $"{type} {Weapons.Numeral(mark)} {kind} +{power:P0}/+{speed:P0}";
}
