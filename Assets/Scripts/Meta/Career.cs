using UnityEngine;

/// <summary>여러 판에 걸쳐 쌓이는 기록 (도전 과제가 이것을 본다)</summary>
public enum CareerStat
{
    /// <summary>끝까지 한 판 수</summary>
    Runs,
    Kills,
    Coins,
    Graze,
    /// <summary>보너스까지 받은 스펠카드</summary>
    Spells,
    BestCombo,
    /// <summary>무한 모드에서 도달한 가장 높은 웨이브 (시즌과 상관없이)</summary>
    BestWave,
    /// <summary>스토리를 클리어한 가장 높은 난이도 + 1 (0이면 아직 없음)</summary>
    BestClear,
    /// <summary>S 등급으로 클리어한 횟수</summary>
    PerfectClears,
    /// <summary>한 번도 맞지 않고 넘긴 라운드 수</summary>
    CleanRounds,
    /// <summary>진화시킨 보조 무기 수</summary>
    Evolutions,
    /// <summary>한 판에서 진화시킨 가장 많은 수</summary>
    BestEvolved,
}

/// <summary>
/// 판이 끝나도 남는 것: 크레딧(격납고에서 쓰는 돈)과 누적 기록.
/// 크레딧은 판에서 모은 코인과 진행 보너스로 받고(RunReward), 도전 과제를 이루면 더 받는다(Medals).
/// 값은 메모리에 들고 있다가 판이 끝나거나 무언가를 살 때 저장한다.
/// </summary>
public static class Career
{
    private const string Prefix = "Career_", CreditsKey = "Career_Credits", SealKey = "Career_Seal";
    private static readonly int StatCount = System.Enum.GetValues(typeof(CareerStat)).Length;

    private static int[] stats;
    private static int credits;
    private static bool loaded, dirty, tampered;

    /// <summary>저장된 값이 게임 밖에서 고쳐져 있었는지 (크레딧은 0이 되고, 이미 이룬 메달은 보상 없이 열림)</summary>
    public static bool Tampered
    {
        get
        {
            Load();
            return tampered;
        }
    }

    /// <summary>크레딧이나 기록이 바뀔 때 호출</summary>
    public static event System.Action Changed;

    public static int Credits
    {
        get
        {
            Load();
            return credits;
        }
    }

    public static int Get(CareerStat stat)
    {
        Load();
        return stats[(int)stat];
    }

    /// <summary>기록을 더함 (처치·코인처럼 쌓이는 것)</summary>
    public static void Add(CareerStat stat, int amount = 1)
    {
        Load();
        stats[(int)stat] += amount;
        dirty = true;
    }

    /// <summary>더 높을 때만 기록을 바꿈 (최고 웨이브·콤보)</summary>
    public static void Raise(CareerStat stat, int value)
    {
        Load();
        if (value <= stats[(int)stat]) return;
        stats[(int)stat] = value;
        dirty = true;
    }

    public static void AddCredits(int amount)
    {
        if (amount <= 0) return;
        Load();
        credits += amount;
        dirty = true;
        Changed?.Invoke();
    }

    /// <summary>크레딧이 충분하면 쓰고 true</summary>
    public static bool Spend(int amount)
    {
        Load();
        if (amount < 0 || credits < amount) return false;
        credits -= amount;
        dirty = true;
        Save();
        Changed?.Invoke();
        return true;
    }

    /// <summary>바뀐 것이 있으면 저장 (판이 끝날 때, 살 때, 메뉴로 나갈 때)</summary>
    public static void Save()
    {
        if (!loaded || !dirty) return;
        dirty = false;
        for (int i = 0; i < StatCount; i++) MetaStore.SetInt(Prefix + (CareerStat)i, stats[i]);
        MetaStore.SetInt(CreditsKey, credits);
        MetaStore.SetInt(SealKey, Seal());
        MetaStore.Save();
    }

    private static void Load()
    {
        if (loaded) return;
        loaded = true;
        stats = new int[StatCount];
        for (int i = 0; i < StatCount; i++) stats[i] = Mathf.Max(0, MetaStore.GetInt(Prefix + (CareerStat)i, 0));
        credits = Mathf.Max(0, MetaStore.GetInt(CreditsKey, 0));
        // 저장된 숫자(크레딧·기록·메달)를 게임 밖에서 고쳤으면 크레딧은 인정하지 않음
        bool empty = credits == 0 && MetaStore.GetInt(Medals.Key, 0) == 0 && System.Array.TrueForAll(stats, s => s == 0);
        if (!empty && MetaStore.GetInt(SealKey, 0) != Seal())
        {
            credits = 0;
            tampered = dirty = true;
        }
    }

    /// <summary>크레딧·누적 기록·열린 메달을 함께 묶은 확인값</summary>
    private static int Seal()
    {
        unchecked
        {
            int h = (credits * 486187739 + 0x5EED) ^ (credits << 7) ^ 0x3C6EF372;
            for (int i = 0; i < StatCount; i++) h = (h ^ (stats[i] + i * 31 + 1)) * 16777619;
            return (h ^ MetaStore.GetInt(Medals.Key, 0)) * 16777619;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        loaded = dirty = tampered = false;
        stats = null;
        credits = 0;
        Changed = null;
    }
}
