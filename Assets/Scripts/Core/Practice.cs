using UnityEngine;

/// <summary>
/// 연습 모드: 메뉴에서 라운드 하나를 골라 그것만 플레이하고 메뉴로 돌아온다. 최고 점수는 저장하지 않는다.
/// 뒤쪽 라운드는 실제 게임에서 그때쯤 갖추게 되는 등급의 무기를 고르고 시작한다.
/// </summary>
public static class Practice
{
    private static readonly string[] scenes = { "Stage1", "Stage2", "Stage3", "BossStage" };

    public static bool Active { get; private set; }
    /// <summary>시작할 때 무기를 골라야 하는지 (다시 시작하면 처음 고른 무기를 그대로 씀)</summary>
    public static bool ChooseWeapon { get; set; }

    /// <summary>연습 시작 준비. round = 1~4 (4는 보스). 불러올 씬 이름을 돌려준다</summary>
    public static string Begin(int round)
    {
        round = Mathf.Clamp(round, 1, scenes.Length);
        Active = true;
        ChooseWeapon = round > 1;
        PlayerShooting.BeginRun(mark: Mathf.Max(1, round - 1), level: round > 1 ? 2 : 1);
        return scenes[round - 1];
    }

    public static void End() => Active = ChooseWeapon = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => End();
}
