using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 한 판이 끝날 때(게임 오버·클리어·메뉴로 나가기) 크레딧을 준다.
///   코인       : 그 판에서 먹은 코인만큼
///   진행 보너스 : 무한 모드는 넘긴 웨이브마다, 스토리는 넘긴 라운드마다. 스토리를 클리어하면 난이도에 따라 더
///   첫 판 보너스: 그날 처음 끝낸 판에 한 번
/// 다시 시작(Retry)으로 이어 가는 스토리는 앞에서 받은 만큼을 빼고 준다. 연습 모드와 정상 플레이가 아닌 판은 받지 못한다.
/// </summary>
public static class RunReward
{
    public const int WaveBonus = 10, RoundBonus = 40, DailyBonus = 100;
    private static readonly int[] clearBonus = { 100, 200, 300 };
    private static readonly string[] storyScenes = { "Stage1", "Stage2", "Stage3", "BossStage" };

    private const string DayKey = "Career_Day";

    /// <summary>방금 받은 크레딧의 내역</summary>
    public struct Result
    {
        public int coins, bonus, daily;
        public int Total => coins + bonus + daily;
    }

    /// <summary>마지막으로 받은 내역 (결과 화면이 보여 줌)</summary>
    public static Result Last { get; private set; }

    private static int paidCoins, paidBonus;
    private static bool counted;

    /// <summary>새 판을 시작함 (ScoreKeeper.BeginRun)</summary>
    public static void Begin()
    {
        paidCoins = paidBonus = 0;
        counted = false;
        Last = default;
    }

    /// <summary>지금까지의 몫을 크레딧으로 받음. cleared는 스토리를 끝까지 깼는지</summary>
    public static Result Grant(bool cleared = false)
    {
        Result result = default;
        if (Practice.Active || Endless.Active && FairPlay.Flagged) return Last = result;

        float salvage = Hangar.Salvage;
        int coins = ScoreKeeper.Coins, bonus = Bonus(cleared);
        result.coins = Mathf.RoundToInt(Mathf.Max(0, coins - paidCoins) * salvage);
        result.bonus = Mathf.RoundToInt(Mathf.Max(0, bonus - paidBonus) * salvage);
        paidCoins = Mathf.Max(paidCoins, coins);
        paidBonus = Mathf.Max(paidBonus, bonus);

        if (!counted)
        {
            counted = true;
            Career.Add(CareerStat.Runs);
        }
        if (result.Total > 0 && IsFirstToday()) result.daily = DailyBonus;

        Career.AddCredits(result.Total);
        Medals.Check();
        Career.Save();
        return Last = result;
    }

    private static int Bonus(bool cleared)
    {
        if (Endless.Active) return (Endless.Wave - 1) * WaveBonus;
        int round = Mathf.Max(0, System.Array.IndexOf(storyScenes, SceneManager.GetActiveScene().name));
        return cleared ? storyScenes.Length * RoundBonus + clearBonus[(int)Difficulty.Current] : round * RoundBonus;
    }

    /// <summary>오늘 처음 받는 것인지 (맞으면 오늘 날짜를 적어 둠)</summary>
    private static bool IsFirstToday()
    {
        string today = System.DateTime.Now.ToString("yyyyMMdd");
        if (MetaStore.GetString(DayKey, "") == today) return false;
        MetaStore.SetString(DayKey, today);
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Begin();
}
