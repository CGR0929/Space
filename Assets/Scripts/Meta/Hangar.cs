using UnityEngine;

/// <summary>크레딧으로 사는 영구 강화 (그림 순서와 같음)</summary>
public enum UpgradeId { Firepower, Armor, Magnet, Charge, Supply, Salvage }

/// <summary>고를 수 있는 기체</summary>
public enum ShipId { Vanguard, Striker, Guardian, Phantom }

/// <summary>
/// 격납고: 판이 끝날 때마다 받는 크레딧으로 기체를 영구히 강화하고 새 기체를 산다. 스토리와 무한 모드에 모두 적용된다.
///   강화 (각 5단계) : 화력, 장갑(맞은 뒤 무적 시간), 자석, 충전(필살기에 필요한 코인), 보급(아이템이 나오는 정도), 수거(받는 크레딧)
///   기체           : 저마다 좋은 점과 나쁜 점이 하나씩 있다. 산 기체 가운데 하나를 골라 탄다.
/// </summary>
public static class Hangar
{
    public const int MaxLevel = 5;
    public const int UpgradeCount = 6, ShipCount = 4;

    private static readonly int[] upgradeCosts = { 100, 200, 350, 550, 800 };
    private static readonly int[] shipCosts = { 0, 600, 1500, 3000 };
    private static readonly string[] upgradeNames = { "FIREPOWER", "ARMOR", "MAGNET", "CHARGE", "SUPPLY", "SALVAGE" };
    private static readonly string[] shipNames = { "VANGUARD", "STRIKER", "GUARDIAN", "PHANTOM" };

    // 한 단계마다 좋아지는 정도
    private const float FirepowerStep = 0.02f, ArmorStep = 0.1f, MagnetStep = 0.12f, ChargeStep = 0.04f, SupplyStep = 0.04f, SalvageStep = 0.1f;
    // 기체의 좋은 점과 나쁜 점
    private const float StrikerRate = 1.1f, StrikerCost = 1.5f;

    /// <summary>가디언의 방어막이 다시 차는 시간 (초)</summary>
    public const float BarrierTime = 40f;

    private const string LevelKey = "Hangar_Level", OwnedKey = "Hangar_Ships", ShipKey = "Hangar_Ship", SealKey = "Hangar_Seal";

    private static readonly int[] levels = new int[UpgradeCount];
    private static int owned = 1;
    private static ShipId ship;
    private static bool loaded;

    /// <summary>강화를 사거나 기체를 바꿀 때 호출</summary>
    public static event System.Action Changed;

    // ───────────── 강화 ─────────────

    public static string NameOf(UpgradeId id) => upgradeNames[(int)id];

    public static int LevelOf(UpgradeId id)
    {
        Load();
        return levels[(int)id];
    }

    /// <summary>다음 단계의 값 (끝까지 올렸으면 -1)</summary>
    public static int CostOf(UpgradeId id) => LevelOf(id) >= MaxLevel ? -1 : upgradeCosts[LevelOf(id)];

    public static bool Buy(UpgradeId id)
    {
        int cost = CostOf(id);
        if (cost < 0 || !Career.Spend(cost)) return false;
        levels[(int)id]++;
        MetaStore.SetInt(LevelKey + (int)id, levels[(int)id]);
        MetaStore.SetInt(SealKey, Seal());
        MetaStore.Save();
        Changed?.Invoke();
        Medals.Check();
        return true;
    }

    /// <summary>끝까지 올린 강화의 수</summary>
    public static int MaxedUpgrades
    {
        get
        {
            Load();
            int n = 0;
            foreach (int level in levels)
                if (level >= MaxLevel) n++;
            return n;
        }
    }

    /// <summary>그 단계에서의 효과를 적은 글: "+6%"</summary>
    public static string ValueText(UpgradeId id, int level) => id switch
    {
        UpgradeId.Firepower => $"+{FirepowerStep * level * 100f:F0}%",
        UpgradeId.Armor => $"+{ArmorStep * level:0.0}s",
        UpgradeId.Magnet => $"+{MagnetStep * level * 100f:F0}%",
        // 작은 글씨에서는 빼기 표시가 잘 안 보여서, 남는 비용을 그대로 적음
        UpgradeId.Charge => $"{(1f - ChargeStep * level) * 100f:F0}%",
        UpgradeId.Supply => $"+{SupplyStep * level * 100f:F0}%",
        _ => $"+{SalvageStep * level * 100f:F0}%",
    };

    /// <summary>무엇이 좋아지는지 (좁은 폰 화면용 짧은 말)</summary>
    public static string ShortEffectOf(UpgradeId id) => id switch
    {
        UpgradeId.Firepower => "DMG",
        UpgradeId.Armor => "SAFE",
        UpgradeId.Magnet => "RANGE",
        UpgradeId.Charge => "COST",
        UpgradeId.Supply => "DROPS",
        _ => "CREDITS",
    };

    /// <summary>무엇이 좋아지는지</summary>
    public static string EffectOf(UpgradeId id) => id switch
    {
        UpgradeId.Firepower => "DAMAGE",
        UpgradeId.Armor => "SAFE TIME",
        UpgradeId.Magnet => "PICKUP RANGE",
        UpgradeId.Charge => "LASER COST",
        UpgradeId.Supply => "ITEM DROPS",
        _ => "CREDITS",
    };

    // ───────────── 기체 ─────────────

    public static string NameOf(ShipId id) => shipNames[(int)id];
    public static int CostOf(ShipId id) => shipCosts[(int)id];

    public static bool Owns(ShipId id)
    {
        Load();
        return (owned & 1 << (int)id) != 0;
    }

    public static int OwnedShips
    {
        get
        {
            int n = 0;
            for (int i = 0; i < ShipCount; i++)
                if (Owns((ShipId)i)) n++;
            return n;
        }
    }

    /// <summary>지금 타는 기체</summary>
    public static ShipId Ship
    {
        get
        {
            Load();
            return ship;
        }
    }

    public static bool BuyShip(ShipId id)
    {
        if (Owns(id) || !Career.Spend(CostOf(id))) return false;
        owned |= 1 << (int)id;
        MetaStore.SetInt(OwnedKey, owned);
        MetaStore.SetInt(SealKey, Seal());
        Select(id);
        Medals.Check();
        return true;
    }

    public static void Select(ShipId id)
    {
        if (!Owns(id)) return;
        ship = id;
        MetaStore.SetInt(ShipKey, (int)id);
        MetaStore.Save();
        Changed?.Invoke();
    }

    /// <summary>좋은 점과 나쁜 점</summary>
    public static string GoodOf(ShipId id) => id switch
    {
        ShipId.Striker => $"FIRE RATE +{(StrikerRate - 1f) * 100f:F0}%",
        ShipId.Guardian => $"BARRIER BLOCKS A HIT EVERY {BarrierTime:F0}s",
        ShipId.Phantom => "HITBOX -25%   GRAZE RANGE +30%",
        _ => "BALANCED FIGHTER",
    };

    public static string BadOf(ShipId id) => id switch
    {
        ShipId.Striker => $"LASER COSTS {(StrikerCost - 1f) * 100f:F0}% MORE COINS",
        ShipId.Guardian => "DAMAGE -10%",
        ShipId.Phantom => "SAFE TIME AFTER A HIT -20%",
        _ => "NO WEAKNESS",
    };

    // ───────────── 게임에 주는 효과 ─────────────

    /// <summary>모든 무기의 피해 배율</summary>
    public static float Damage => (1f + FirepowerStep * LevelOf(UpgradeId.Firepower)) * (Ship == ShipId.Guardian ? 0.9f : 1f);
    /// <summary>주무기와 보조 무기의 공격 속도 배율</summary>
    public static float FireRate => Ship == ShipId.Striker ? StrikerRate : 1f;
    /// <summary>코인과 아이템을 끌어당기는 거리의 배율</summary>
    public static float Magnet => 1f + MagnetStep * LevelOf(UpgradeId.Magnet);
    /// <summary>필살기 하나에 필요한 코인 수의 배율</summary>
    public static float ChargeCost => (1f - ChargeStep * LevelOf(UpgradeId.Charge)) * (Ship == ShipId.Striker ? StrikerCost : 1f);
    /// <summary>아이템이 나오는 정도 (하트 확률에 곱하고, 나오는 간격을 나눔)</summary>
    public static float Supply => 1f + SupplyStep * LevelOf(UpgradeId.Supply);
    /// <summary>판이 끝날 때 받는 크레딧의 배율</summary>
    public static float Salvage => 1f + SalvageStep * LevelOf(UpgradeId.Salvage);
    /// <summary>맞은 뒤 무적 시간 (기본 시간을 넣으면 강화와 기체를 반영한 시간)</summary>
    public static float SafeTime(float basic) => (basic + ArmorStep * LevelOf(UpgradeId.Armor)) * (Ship == ShipId.Phantom ? 0.8f : 1f);
    /// <summary>가장 길 수 있는 무적 시간 (정상 플레이 확인용)</summary>
    public static float LongestSafeTime(float basic) => basic + ArmorStep * MaxLevel;
    /// <summary>탄에 맞는 원의 배율</summary>
    public static float Hitbox => Ship == ShipId.Phantom ? 0.75f : 1f;
    /// <summary>탄이 스치는 거리의 배율</summary>
    public static float GrazeReach => Ship == ShipId.Phantom ? 1.3f : 1f;
    /// <summary>한 번 막아 주는 방어막이 있는 기체인지</summary>
    public static bool HasBarrier => Ship == ShipId.Guardian;

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        for (int i = 0; i < UpgradeCount; i++) levels[i] = Mathf.Clamp(MetaStore.GetInt(LevelKey + i, 0), 0, MaxLevel);
        owned = (MetaStore.GetInt(OwnedKey, 1) | 1) & ((1 << ShipCount) - 1);
        // 저장된 숫자만 고쳐서 얻은 강화와 기체는 인정하지 않음
        if (Seal() != MetaStore.GetInt(SealKey, EmptySeal))
        {
            System.Array.Clear(levels, 0, UpgradeCount);
            owned = 1;
        }
        ship = (ShipId)Mathf.Clamp(MetaStore.GetInt(ShipKey, 0), 0, ShipCount - 1);
        if ((owned & 1 << (int)ship) == 0) ship = ShipId.Vanguard;
    }

    /// <summary>아무것도 사지 않았을 때의 확인값</summary>
    private static readonly int EmptySeal = SealOf(new int[UpgradeCount], 1);

    private static int Seal() => SealOf(levels, owned);

    private static int SealOf(int[] level, int ships)
    {
        unchecked
        {
            int h = 0x51ED270B;
            for (int i = 0; i < UpgradeCount; i++) h = (h ^ (level[i] + 1 + i * 7)) * 16777619;
            return ((h ^ ships) * 16777619) ^ 0x02F6E2B1;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = false;
        System.Array.Clear(levels, 0, UpgradeCount);
        owned = 1;
        ship = ShipId.Vanguard;
        Changed = null;
    }
}
