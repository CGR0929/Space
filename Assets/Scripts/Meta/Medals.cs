using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>도전 과제 하나</summary>
public class MedalSpec
{
    public string label;
    /// <summary>어떻게 하면 받는지</summary>
    public string how;
    public int goal;
    /// <summary>받는 크레딧</summary>
    public int reward;
    public Func<int> progress;
    /// <summary>쌓이는 기록이 아니라 한 번에 이루는 것 (진행 숫자를 보여 주지 않음)</summary>
    public bool once;

    /// <summary>메달 색: 0 동, 1 은, 2 금</summary>
    public int Tier => reward >= 400 ? 2 : reward >= 150 ? 1 : 0;
}

/// <summary>
/// 도전 과제(메달): 누적 기록이 목표에 닿으면 열리고 크레딧을 준다. 격납고의 MEDALS 화면에서 진행도를 본다.
/// 열린 메달은 쌓아 두었다가 알림(RewardBanner)이 하나씩 보여 준다.
/// </summary>
public static class Medals
{
    public const string Key = "Career_Medals";

    private static readonly MedalSpec[] table =
    {
        Medal("FIRST FLIGHT", "FINISH A RUN", 1, 50, () => Career.Get(CareerStat.Runs)),
        Medal("ROOKIE", "CLEAR THE STORY", 1, 100, () => Career.Get(CareerStat.BestClear)),
        Medal("ACE", "CLEAR THE STORY ON NORMAL", 2, 250, () => Career.Get(CareerStat.BestClear), once: true),
        Medal("LEGEND", "CLEAR THE STORY ON HARD", 3, 500, () => Career.Get(CareerStat.BestClear), once: true),
        Medal("PERFECT", "CLEAR THE STORY WITH RANK S", 1, 400, () => Career.Get(CareerStat.PerfectClears)),
        Medal("UNTOUCHED", "CLEAR A ROUND WITHOUT A HIT", 1, 100, () => Career.Get(CareerStat.CleanRounds)),
        Medal("SURVIVOR", "REACH WAVE 5 IN ENDLESS", 5, 50, () => Career.Get(CareerStat.BestWave)),
        Medal("VETERAN", "REACH WAVE 10 IN ENDLESS", 10, 150, () => Career.Get(CareerStat.BestWave)),
        Medal("ELITE", "REACH WAVE 20 IN ENDLESS", 20, 400, () => Career.Get(CareerStat.BestWave)),
        Medal("IMMORTAL", "REACH WAVE 30 IN ENDLESS", 30, 800, () => Career.Get(CareerStat.BestWave)),
        Medal("HUNTER", "DESTROY 500 ENEMIES", 500, 100, () => Career.Get(CareerStat.Kills)),
        Medal("DESTROYER", "DESTROY 5000 ENEMIES", 5000, 500, () => Career.Get(CareerStat.Kills)),
        Medal("COLLECTOR", "COLLECT 2000 COINS", 2000, 200, () => Career.Get(CareerStat.Coins)),
        Medal("DAREDEVIL", "GRAZE 1000 BULLETS", 1000, 200, () => Career.Get(CareerStat.Graze)),
        Medal("COMBO KING", "REACH A 50 COMBO", 50, 150, () => Career.Get(CareerStat.BestCombo)),
        Medal("SPELL BREAKER", "CAPTURE 10 SPELL CARDS", 10, 150, () => Career.Get(CareerStat.Spells)),
        Medal("EVOLUTION", "EVOLVE A WEAPON IN ENDLESS", 1, 100, () => Career.Get(CareerStat.Evolutions)),
        Medal("ARSENAL", "EVOLVE 4 WEAPONS IN ONE RUN", 4, 400, () => Career.Get(CareerStat.BestEvolved)),
        Medal("ENGINEER", "MAX OUT AN UPGRADE", 1, 200, () => Hangar.MaxedUpgrades),
        Medal("FLEET", "OWN EVERY SHIP", Hangar.ShipCount, 500, () => Hangar.OwnedShips),
    };

    private static MedalSpec Medal(string label, string how, int goal, int reward, Func<int> progress, bool once = false) =>
        new MedalSpec { label = label, how = how, goal = goal, reward = reward, progress = progress, once = once };

    public static int Count => table.Length;
    public static MedalSpec Get(int index) => table[index];

    private static int unlocked = -1;
    private static readonly Queue<MedalSpec> fresh = new Queue<MedalSpec>();

    /// <summary>메달이 열릴 때 호출</summary>
    public static event Action<MedalSpec> Unlocked;

    private static int Mask
    {
        get
        {
            if (unlocked >= 0) return unlocked;
            unlocked = MetaStore.GetInt(Key, 0) & ((1 << table.Length) - 1);
            // 저장 파일을 고친 흔적이 있으면, 이미 이룬 메달은 보상 없이 열린 것으로 해서 다시 받지 못하게 함
            if (Career.Tampered)
            {
                for (int i = 0; i < table.Length; i++)
                    if (table[i].progress() >= table[i].goal) unlocked |= 1 << i;
                MetaStore.SetInt(Key, unlocked);
                Career.Save();
            }
            return unlocked;
        }
    }

    public static bool IsUnlocked(int index) => (Mask & 1 << index) != 0;

    public static int UnlockedCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < table.Length; i++)
                if (IsUnlocked(i)) n++;
            return n;
        }
    }

    /// <summary>지금까지의 진행 (목표를 넘지 않음)</summary>
    public static int ProgressOf(int index) => IsUnlocked(index) ? table[index].goal : table[index].once ? 0 : Mathf.Clamp(table[index].progress(), 0, table[index].goal);

    /// <summary>목표에 닿은 메달을 열고 크레딧을 줌. 하나라도 열렸으면 true</summary>
    public static bool Check()
    {
        bool any = false;
        for (int i = 0; i < table.Length; i++)
        {
            if (IsUnlocked(i) || table[i].progress() < table[i].goal) continue;
            unlocked = Mask | 1 << i;
            Career.AddCredits(table[i].reward);
            fresh.Enqueue(table[i]);
            Unlocked?.Invoke(table[i]);
            any = true;
        }
        if (!any) return false;
        MetaStore.SetInt(Key, unlocked);
        Career.Save();
        MetaStore.Save();
        return true;
    }

    /// <summary>아직 알리지 않은 메달을 하나 꺼냄 (없으면 null)</summary>
    public static MedalSpec NextFresh() => fresh.Count > 0 ? fresh.Dequeue() : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        unlocked = -1;
        fresh.Clear();
        Unlocked = null;
    }
}
