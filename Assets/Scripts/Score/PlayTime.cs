using UnityEngine;

/// <summary>
/// 이번 게임에서 실제로 싸운 시간. 일시정지·카드 고르기·연출·라운드를 깬 뒤에는 흐르지 않고, 다시 시작해도 이어서 센다.
/// 점수가 같으면 시간이 짧은 쪽이 더 좋은 기록이다 (최고 기록과 순위표 모두).
/// </summary>
public static class PlayTime
{
    private static double elapsed;

    /// <summary>지금까지 싸운 시간 (초, 끝수는 버림)</summary>
    public static int Seconds => (int)elapsed;
    /// <summary>지금까지 싸운 시간 (1/1000초)</summary>
    public static int Milliseconds => (int)(elapsed * 1000);

    public static void Begin() => elapsed = 0;

    /// <summary>시간 흐르기 (ScoreHud가 매 프레임 호출)</summary>
    public static void Tick(float deltaTime)
    {
        GameManager game = GameManager.instance;
        if (GameFlow.InCutscene || GameManager.IsStageCleared || game == null || game.Player == null || !game.Player.IsAlive) return;
        elapsed += deltaTime;
    }

    /// <summary>"02:31", 한 시간이 넘으면 "1:02:31"</summary>
    public static string Text(int seconds) => seconds < 3600
        ? $"{seconds / 60:00}:{seconds % 60:00}"
        : $"{seconds / 3600}:{seconds / 60 % 60:00}:{seconds % 60:00}";

    // ───────────── 최고 기록의 시간 ─────────────

    /// <summary>그 최고 점수를 냈을 때의 시간 (0이면 시간을 재기 전의 기록)</summary>
    public static int BestFor(string scoreKey) => PlayerPrefs.GetInt(scoreKey + "_Time", 0);
    public static void SaveBest(string scoreKey) => PlayerPrefs.SetInt(scoreKey + "_Time", Mathf.Max(1, Seconds));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => elapsed = 0;
}
