using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>무한 모드에서 카드로 얻는 능력. 앞의 12개는 함께 싸우는 보조 무기, 뒤의 16개는 기체 능력 (그림 순서와 같음)</summary>
public enum AbilityId
{
    Drone, Saw, Boomerang, Rocket, Meteor, Mine, Thunder, Beam, Frost, Orbit, Flak, Hole,
    Power, Rapid, Multi, Pierce, Split, Crit, Acid, Shield, Magnet, Drift, Chain, Slow, Nerve, Berserk, Repair, Finisher,
}

/// <summary>무기의 계열. 같은 계열을 모으면 그 계열의 피해가 커진다 (주무기도 셈)</summary>
public enum AbilityFamily { None, Tech, Blast, Energy }

/// <summary>카드 한 장이 하는 일</summary>
public enum AbilityCardKind
{
    /// <summary>능력을 새로 얻거나 레벨을 올림</summary>
    Level,
    /// <summary>끝까지 키운 보조 무기를 진화</summary>
    Evolve,
    /// <summary>하트 하나 회복</summary>
    Heart,
    /// <summary>필살기를 바로 채움</summary>
    Charge,
    /// <summary>모든 피해가 늘어남 (끝없이)</summary>
    Overload,
    /// <summary>모든 공격이 빨라짐 (끝없이)</summary>
    Overclock,
    /// <summary>점수</summary>
    Bounty,
}

/// <summary>능력 하나의 이름과 짝</summary>
public class AbilitySpec
{
    public AbilityId id;
    public string label;
    public AbilityFamily family;
    /// <summary>짝: 보조 무기는 진화에 필요한 능력, 능력은 진화시켜 주는 보조 무기 (짝이 없는 능력은 자기 자신)</summary>
    public AbilityId partner;
    public bool HasPartner => partner != id;
    /// <summary>진화한 뒤의 이름 (보조 무기만)</summary>
    public string evolvedLabel;
    public bool IsWeapon => family != AbilityFamily.None;
}

/// <summary>선택 카드 한 장</summary>
public readonly struct AbilityCard
{
    public readonly AbilityCardKind kind;
    public readonly AbilityId id;
    /// <summary>오르는 레벨 수 (1 파랑, 2 보라, 3 금색). 즉시 효과 카드는 세기</summary>
    public readonly int gain;

    public AbilityCard(AbilityCardKind kind, AbilityId id, int gain)
    {
        this.kind = kind;
        this.id = id;
        this.gain = gain;
    }

    public override string ToString() => kind == AbilityCardKind.Level ? $"{id} +{gain}" : kind == AbilityCardKind.Evolve ? $"{id} EVOLVE" : $"{kind} x{gain}";
}

/// <summary>
/// 무한 모드의 성장: 적을 쓰러뜨리면 경험치가 쌓이고, 레벨이 오를 때마다 카드 세 장 가운데 하나를 고른다.
///   보조 무기 4칸 : 주무기와 함께 알아서 싸운다. 같은 계열을 2·3·4개 모으면 그 계열의 피해가 커진다.
///   능력 6칸      : 공격력·공격 속도처럼 모든 무기에 걸리는 힘, 보호막 같은 생존.
///   진화          : 끝까지 키운 보조 무기의 짝이 되는 능력을 갖고 있으면 진화 카드가 나온다.
/// 스토리 모드에서는 모든 값이 1배(효과 없음)다.
/// </summary>
public static class Abilities
{
    public const int WeaponSlots = 4, PassiveSlots = 6, MaxLevel = 5;
    public const int Count = 28, WeaponCount = 12;
    /// <summary>주무기를 가리키는 번호 (피해 기록용, AbilityId 다음)</summary>
    public const int Gun = Count;

    private static readonly AbilitySpec[] table =
    {
        Weapon(AbilityId.Drone, "DRONE", AbilityFamily.Tech, AbilityId.Multi, "SQUADRON"),
        Weapon(AbilityId.Saw, "SAW BLADE", AbilityFamily.Tech, AbilityId.Pierce, "SAWSTORM"),
        Weapon(AbilityId.Boomerang, "BOOMERANG", AbilityFamily.Tech, AbilityId.Rapid, "CYCLONE"),
        Weapon(AbilityId.Rocket, "ROCKET", AbilityFamily.Blast, AbilityId.Split, "CLUSTER"),
        Weapon(AbilityId.Meteor, "METEOR", AbilityFamily.Blast, AbilityId.Power, "ARMAGEDDON"),
        Weapon(AbilityId.Mine, "MINE", AbilityFamily.Blast, AbilityId.Shield, "MINEFIELD"),
        Weapon(AbilityId.Thunder, "THUNDER", AbilityFamily.Energy, AbilityId.Crit, "TEMPEST"),
        Weapon(AbilityId.Beam, "SKY BEAM", AbilityFamily.Energy, AbilityId.Acid, "DEATH RAY"),
        Weapon(AbilityId.Frost, "FROST", AbilityFamily.Energy, AbilityId.Magnet, "ABSOLUTE 0"),
        Weapon(AbilityId.Orbit, "RING BLADE", AbilityFamily.Tech, AbilityId.Drift, "HALO"),
        Weapon(AbilityId.Flak, "FLAK", AbilityFamily.Blast, AbilityId.Chain, "INFERNO"),
        Weapon(AbilityId.Hole, "BLACK HOLE", AbilityFamily.Energy, AbilityId.Slow, "SINGULARITY"),
        Passive(AbilityId.Power, "POWER", AbilityId.Meteor),
        Passive(AbilityId.Rapid, "RAPID", AbilityId.Boomerang),
        Passive(AbilityId.Multi, "MULTI SHOT", AbilityId.Drone),
        Passive(AbilityId.Pierce, "PIERCE", AbilityId.Saw),
        Passive(AbilityId.Split, "SPLIT", AbilityId.Rocket),
        Passive(AbilityId.Crit, "CRITICAL", AbilityId.Thunder),
        Passive(AbilityId.Acid, "ACID", AbilityId.Beam),
        Passive(AbilityId.Shield, "SHIELD", AbilityId.Mine),
        Passive(AbilityId.Magnet, "MAGNET", AbilityId.Frost),
        Passive(AbilityId.Drift, "DRIFT", AbilityId.Orbit),
        Passive(AbilityId.Chain, "CHAIN BLAST", AbilityId.Flak),
        Passive(AbilityId.Slow, "SLOW FIELD", AbilityId.Hole),
        Passive(AbilityId.Nerve, "NERVE", AbilityId.Nerve),
        Passive(AbilityId.Berserk, "BERSERK", AbilityId.Berserk),
        Passive(AbilityId.Repair, "REPAIR", AbilityId.Repair),
        Passive(AbilityId.Finisher, "FINISHER", AbilityId.Finisher),
    };

    private static AbilitySpec Weapon(AbilityId id, string label, AbilityFamily family, AbilityId partner, string evolved) =>
        new AbilitySpec { id = id, label = label, family = family, partner = partner, evolvedLabel = evolved };
    private static AbilitySpec Passive(AbilityId id, string label, AbilityId partner) => new AbilitySpec { id = id, label = label, partner = partner };

    public static AbilitySpec Get(AbilityId id) => table[(int)id];

    // ───────────── 한 판 동안의 상태 ─────────────

    private static readonly int[] levels = new int[Count];
    private static readonly bool[] evolved = new bool[Count];
    private static readonly List<AbilityId> weapons = new List<AbilityId>(), passives = new List<AbilityId>();

    /// <summary>얻은 순서대로의 보조 무기와 능력</summary>
    public static IReadOnlyList<AbilityId> Weapons => weapons;
    public static IReadOnlyList<AbilityId> Passives => passives;

    /// <summary>지금 레벨 (1부터)과 다음 레벨까지 모은 경험치</summary>
    public static int Level { get; private set; } = 1;
    public static float Xp { get; private set; }
    /// <summary>아직 고르지 않은 카드 횟수</summary>
    public static int Pending { get; private set; }
    /// <summary>카드를 다시 뽑을 수 있는 횟수</summary>
    public static int Rerolls { get; private set; }

    private static float overload, overclock;

    /// <summary>무기마다 준 피해 (AbilityId 순서, 마지막은 주무기). 균형을 맞출 때 봄</summary>
    public static readonly float[] Dealt = new float[Count + 1];

    /// <summary>능력을 얻거나 키웠을 때</summary>
    public static event Action Changed;
    /// <summary>경험치가 올랐을 때</summary>
    public static event Action XpChanged;

    /// <summary>새 판: 아무 능력도 없이</summary>
    public static void BeginRun()
    {
        Array.Clear(levels, 0, levels.Length);
        Array.Clear(evolved, 0, evolved.Length);
        Array.Clear(Dealt, 0, Dealt.Length);
        weapons.Clear();
        passives.Clear();
        Level = 1;
        Xp = 0f;
        Pending = 0;
        Rerolls = 1;
        overload = overclock = 0f;
        GunFamily = AbilityFamily.None;
        Changed?.Invoke();
        XpChanged?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Changed = null;
        XpChanged = null;
        BeginRun();
    }

    /// <summary>능력의 레벨 (없으면 0). 무한 모드가 아니면 언제나 0</summary>
    public static int LevelOf(AbilityId id) => Endless.Active ? levels[(int)id] : 0;
    public static bool Has(AbilityId id) => LevelOf(id) > 0;
    public static bool IsEvolved(AbilityId id) => Endless.Active && evolved[(int)id];
    /// <summary>이번 판에서 진화시킨 보조 무기 수</summary>
    public static int EvolvedCount
    {
        get
        {
            int n = 0;
            foreach (bool e in evolved)
                if (e) n++;
            return n;
        }
    }
    /// <summary>화면에 적을 이름 (진화했으면 진화한 이름)</summary>
    public static string LabelOf(AbilityId id) => IsEvolved(id) ? Get(id).evolvedLabel : Get(id).label;

    // ───────────── 경험치 ─────────────

    /// <summary>이 레벨부터는 카드가 절반쯤만 자주 나오고, 대신 언제나 보라 이상이다 (싸움이 자꾸 끊기지 않게)</summary>
    public const int VeteranLevel = 14;

    /// <summary>다음 레벨에 필요한 경험치</summary>
    public static float Need(int level) => (11f + 6.5f * level) * (level >= VeteranLevel ? 1.9f : 1f);
    public static float XpRatio => Mathf.Clamp01(Xp / Need(Level));

    /// <summary>적을 쓰러뜨림. value는 웨이브로 단단해지기 전의 체력 (웨이브가 지나도 같은 적은 같은 경험치)</summary>
    public static void AddXp(float value)
    {
        if (!Endless.Active) return;
        Xp += value * (1f + 0.08f * LevelOf(AbilityId.Magnet));
        while (Xp >= Need(Level))
        {
            Xp -= Need(Level);
            Level++;
            Pending++;
        }
        XpChanged?.Invoke();
    }

    public static void AddReroll() => Rerolls++;

    /// <summary>다시 뽑기를 한 번 씀</summary>
    public static bool UseReroll()
    {
        if (Rerolls <= 0) return false;
        Rerolls--;
        return true;
    }

    // ───────────── 계열과 세트 ─────────────

    /// <summary>지금 주무기의 계열 (Arsenal이 무기가 바뀔 때마다 알려줌)</summary>
    public static AbilityFamily GunFamily { get; private set; }

    public static void SetGun(WeaponType type)
    {
        GunFamily = FamilyOf(type);
        Changed?.Invoke();
    }

    public static AbilityFamily FamilyOf(WeaponType type) => type switch
    {
        WeaponType.Vulcan or WeaponType.Gatling => AbilityFamily.Tech,
        WeaponType.Cannon or WeaponType.Homing => AbilityFamily.Blast,
        _ => AbilityFamily.Energy,
    };

    /// <summary>갖고 있는 그 계열의 무기 수 (주무기 포함)</summary>
    public static int FamilyCount(AbilityFamily family)
    {
        if (family == AbilityFamily.None || !Endless.Active) return 0;
        int n = GunFamily == family ? 1 : 0;
        foreach (AbilityId id in weapons) if (Get(id).family == family) n++;
        return n;
    }

    /// <summary>같은 계열을 n개 모았을 때 더해지는 피해 (0.2 = 20%)</summary>
    public static float SetBonus(int n) => n >= 4 ? 0.7f : n == 3 ? 0.45f : n == 2 ? 0.2f : 0f;

    // ───────────── 힘 (스토리 모드에서는 모두 1배) ─────────────

    /// <summary>능력이 그 레벨일 때의 값 (카드에 적는 수와 실제로 쓰는 수가 같도록 여기서만 정함)</summary>
    public static float At(AbilityId id, int level) => id switch
    {
        AbilityId.Power => 0.12f * level,           // 모든 피해
        AbilityId.Rapid => 0.1f * level,            // 모든 공격 속도
        AbilityId.Multi => 0.12f * level,           // 총알이 늘어 커지는 주무기 피해
        AbilityId.Pierce => level,                  // 총알이 더 꿰뚫는 적의 수
        AbilityId.Split => splitShare[level],       // 파편으로 나뉘는 피해의 비율
        AbilityId.Crit => critChance[level],
        AbilityId.Acid => acidRate[level],          // 맞은 적이 1초마다 잃는 체력 (최대 체력의 비율)
        AbilityId.Shield => shieldTime[level],      // 다시 차는 시간 (초)
        AbilityId.Magnet => 0.55f * level,          // 끌어당기는 거리
        AbilityId.Drift => 0.03f + 0.06f * level,   // 움직이는 동안의 공격 속도
        AbilityId.Chain => 0.12f + 0.08f * level,   // 쓰러진 적이 터지는 피해 (그 적의 최대 체력의 비율)
        AbilityId.Slow => 0.08f + 0.06f * level,    // 기체 둘레의 탄이 느려지는 비율
        AbilityId.Nerve => 0.05f + 0.09f * level,   // 탄을 스쳐 끝까지 쌓았을 때의 피해
        AbilityId.Berserk => 0.05f + 0.05f * level, // 잃은 하트 하나마다의 피해
        AbilityId.Repair => repairKills[level],     // 하트 하나를 되찾는 데 필요한 처치 수
        AbilityId.Finisher => 0.03f + 0.03f * level,// 체력이 이 비율 아래면 바로 쓰러짐
        _ => 0f,
    };

    private static float Now(AbilityId id) => Has(id) ? At(id, LevelOf(id)) : 0f;

    /// <summary>모든 무기의 피해 배율 (계열 제외)</summary>
    public static float DamagePower => Hangar.Damage * (1f + Now(AbilityId.Power)) * (1f + (Endless.Active ? overload : 0f))
        * (1f + Now(AbilityId.Nerve) * Arsenal.NerveRatio) * (1f + Now(AbilityId.Berserk) * Arsenal.LostHearts);
    /// <summary>모든 무기의 공격 속도 배율</summary>
    public static float Haste => Hangar.FireRate * (1f + Now(AbilityId.Rapid)) * (1f + (Endless.Active ? overclock : 0f)) * (Arsenal.IsMoving ? 1f + Now(AbilityId.Drift) : 1f);
    /// <summary>그 계열 무기의 피해 배율</summary>
    public static float PowerOf(AbilityFamily family) => DamagePower * (1f + SetBonus(FamilyCount(family)));

    /// <summary>총알이 더 나가는 수와, 총 피해가 늘어나는 비율</summary>
    public static int ExtraShots => (LevelOf(AbilityId.Multi) + 1) / 2;
    public static float MultiPower => 1f + Now(AbilityId.Multi);

    /// <summary>총알이 더 꿰뚫는 적의 수. 원래 꿰뚫는 총알은 대신 더 세짐</summary>
    public static int ExtraPierce => LevelOf(AbilityId.Pierce);
    public static float PiercePower(bool alreadyPierces) => 1f + (alreadyPierces ? 0.12f : 0.05f) * LevelOf(AbilityId.Pierce);

    /// <summary>총알이 맞을 때 파편으로 나뉘는 피해의 비율</summary>
    public static float SplitShare => Now(AbilityId.Split);

    public static float CritChance => Now(AbilityId.Crit);
    public const float CritPower = 2.2f;

    /// <summary>부식: 맞은 적이 1초마다 잃는 체력 (최대 체력의 비율)</summary>
    public static float AcidRate => Now(AbilityId.Acid);

    /// <summary>보호막이 다시 차는 시간 (초)</summary>
    public static float ShieldTime => Now(AbilityId.Shield);

    /// <summary>코인과 아이템을 끌어당기는 거리의 배율</summary>
    public static float MagnetReach => Hangar.Magnet * (1f + Now(AbilityId.Magnet));

    /// <summary>쓰러진 적이 터지는 피해 (그 적의 최대 체력의 비율)</summary>
    public static float ChainShare => Now(AbilityId.Chain);
    /// <summary>기체에서 이 거리 안의 탄이 느려짐 (월드 단위)과 느려지는 비율</summary>
    public const float SlowReach = 1.9f;
    public static float SlowShare => Now(AbilityId.Slow);
    /// <summary>하트 하나를 되찾는 데 필요한 처치 수 (0이면 없음)</summary>
    public static int RepairKills => Mathf.RoundToInt(Now(AbilityId.Repair));
    /// <summary>체력이 이 비율 아래로 내려간 적은 바로 쓰러짐</summary>
    public static float FinishRatio => Now(AbilityId.Finisher);

    // 레벨 0(없음)~5의 값
    private static readonly float[] splitShare = { 0f, 0.25f, 0.35f, 0.45f, 0.55f, 0.7f };
    private static readonly float[] critChance = { 0f, 0.1f, 0.18f, 0.26f, 0.34f, 0.42f };
    private static readonly float[] acidRate = { 0f, 0.03f, 0.045f, 0.06f, 0.08f, 0.1f };
    private static readonly float[] shieldTime = { 0f, 38f, 33f, 28f, 24f, 20f };
    private static readonly float[] repairKills = { 0f, 130f, 110f, 95f, 80f, 65f };

    // ───────────── 카드 뽑기 ─────────────

    /// <summary>보조 무기를 진화시킬 수 있는지: 끝까지 키웠고 짝이 되는 능력이 있음</summary>
    public static bool CanEvolve(AbilityId id) => Get(id).IsWeapon && !IsEvolved(id) && LevelOf(id) >= MaxLevel && Has(Get(id).partner);

    /// <summary>
    /// 카드 count장을 뽑는다. 진화할 수 있으면 한 장은 꼭 진화 카드다. 첫 레벨에는 보조 무기만 나온다.
    /// 갖고 있는 것, 짝이 되는 것, 계열을 채우는 것일수록 잘 나와서 조합을 노릴 수 있다.
    /// </summary>
    /// <param name="reward">보스를 잡고 받는 카드 (보라 이상)</param>
    /// <param name="hurt">하트를 잃은 상태인지</param>
    /// <param name="empty">필살기가 비었는지</param>
    public static List<AbilityCard> Offer(int count, bool reward, bool hurt, bool empty)
    {
        var cards = new List<AbilityCard>();
        var pool = new List<(AbilityCard card, float weight)>();

        foreach (AbilityId id in weapons)
            if (CanEvolve(id)) pool.Add((new AbilityCard(AbilityCardKind.Evolve, id, 1), 1f));
        if (pool.Count > 0) Draw(pool, cards);
        for (int i = 0; i < pool.Count; i++) pool[i] = (pool[i].card, 4f);

        for (int i = 0; i < Count; i++)
        {
            AbilitySpec spec = table[i];
            int level = levels[i];
            if (level >= MaxLevel) continue;
            if (level == 0 && (spec.IsWeapon ? weapons.Count >= WeaponSlots : passives.Count >= PassiveSlots)) continue;
            if (weapons.Count == 0 && !spec.IsWeapon) continue;

            float weight = level > 0 ? 1.6f : spec.IsWeapon ? 1.3f : 0.8f;
            if (level == 0 && spec.HasPartner && Has(spec.partner)) weight += 1.2f;
            if (level == 0 && spec.IsWeapon && FamilyCount(spec.family) > 0) weight += 0.4f;
            int gain = Mathf.Min(RollGain(reward), MaxLevel - level);
            if (reward && gain < 2) weight *= 0.3f;
            pool.Add((new AbilityCard(AbilityCardKind.Level, spec.id, gain), weight));
        }
        if (weapons.Count > 0)
        {
            if (hurt) pool.Add((new AbilityCard(AbilityCardKind.Heart, 0, 1), reward ? 0.4f : 1.2f));
            if (empty && !reward) pool.Add((new AbilityCard(AbilityCardKind.Charge, 0, 1), 0.5f));
        }
        while (cards.Count < count && pool.Count > 0) Draw(pool, cards);

        // 더 키울 것이 없으면 끝없이 고를 수 있는 카드로 채움
        if (cards.Count < count) cards.Add(new AbilityCard(AbilityCardKind.Overload, 0, RollGain(reward)));
        if (cards.Count < count) cards.Add(new AbilityCard(AbilityCardKind.Overclock, 0, RollGain(reward)));
        if (cards.Count < count) cards.Add(new AbilityCard(AbilityCardKind.Bounty, 0, RollGain(reward)));
        Shuffle(cards);
        return cards;
    }

    /// <summary>카드의 희귀도 = 한 번에 오르는 레벨 수. 웨이브가 오를수록 조금씩 좋은 카드가 나옴</summary>
    private static int RollGain(bool reward)
    {
        float luck = Mathf.Min(0.12f, Endless.Wave * 0.004f);
        float roll = Random.value;
        if (reward || Level > VeteranLevel) return roll < (reward ? 0.25f : 0.12f) + luck ? 3 : 2;
        return roll < 0.05f + luck * 0.5f ? 3 : roll < 0.27f + luck * 1.5f ? 2 : 1;
    }

    private static void Draw(List<(AbilityCard card, float weight)> pool, List<AbilityCard> cards)
    {
        float total = 0f;
        foreach (var p in pool) total += p.weight;
        float roll = Random.value * total;
        int index = pool.Count - 1;
        for (int i = 0; i < pool.Count; i++)
        {
            roll -= pool[i].weight;
            if (roll > 0f) continue;
            index = i;
            break;
        }
        cards.Add(pool[index].card);
        pool.RemoveAt(index);
    }

    private static void Shuffle(List<AbilityCard> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <summary>레벨업 카드 하나를 열었음</summary>
    public static void TakePending() => Pending = Mathf.Max(0, Pending - 1);

    /// <summary>즉시 효과 카드 가운데 능력 상태에 쌓이는 것과, 능력·진화 카드를 적용 (하트·필살기·점수는 Arsenal이 처리)</summary>
    public static void Apply(AbilityCard card)
    {
        switch (card.kind)
        {
            case AbilityCardKind.Level: Raise(card.id, card.gain); break;
            case AbilityCardKind.Evolve:
                evolved[(int)card.id] = true;
                Career.Add(CareerStat.Evolutions);
                Career.Raise(CareerStat.BestEvolved, EvolvedCount);
                break;
            case AbilityCardKind.Overload: overload += OverloadStep * card.gain; break;
            case AbilityCardKind.Overclock: overclock += OverclockStep * card.gain; break;
        }
        Changed?.Invoke();
    }

    public const float OverloadStep = 0.05f, OverclockStep = 0.04f;
    /// <summary>점수 카드가 주는 점수</summary>
    public static int BountyValue(int gain) => 100 * Endless.Wave * gain;

    private static void Raise(AbilityId id, int gain)
    {
        int i = (int)id;
        if (levels[i] == 0) (Get(id).IsWeapon ? weapons : passives).Add(id);
        levels[i] = Mathf.Min(MaxLevel, levels[i] + gain);
    }
}
