using UnityEngine;

/// <summary>
/// 무한 모드: 난이도를 고르지 않고 끝없이 이어지는 웨이브를 버티며 점수를 겨룬다 (순위표에는 이 기록만 올라간다).
/// 난이도는 웨이브마다 조금씩 오른다. 1웨이브는 쉬움, 7웨이브쯤 보통, 16웨이브쯤 어려움과 비슷하고 그 뒤로도 계속 올라간다.
/// </summary>
public static class Endless
{
    public const string SceneName = "Endless";
    /// <summary>이 웨이브마다 중간 보스가 나오고, 잡으면 무기를 고른다</summary>
    public const int BossEvery = 5;

    /// <summary>난이도가 보통·어려움과 같아지는 웨이브</summary>
    private const float NormalWave = 7f, HardWave = 16f;
    /// <summary>어려움을 넘어선 뒤 한 웨이브마다 더해지는 정도 (보통→어려움 차이를 1로 봄)</summary>
    private const float BeyondStep = 0.08f;

    private const string WaveKey = "BestWave_Endless";

    public static bool Active { get; private set; }
    /// <summary>지금 웨이브 (1부터)</summary>
    public static int Wave { get; private set; } = 1;
    /// <summary>최고 점수를 냈을 때 도달한 웨이브</summary>
    public static int BestWave => PlayerPrefs.GetInt(WaveKey, 0);

    /// <summary>지금 웨이브의 난이도 (같은 객체의 값만 바뀜)</summary>
    public static DifficultySettings Settings { get; } = new DifficultySettings();

    public static bool IsBossWave(int wave) => wave % BossEvery == 0;

    /// <summary>처음부터 시작할 준비. 불러올 씬 이름을 돌려준다</summary>
    public static string Begin()
    {
        Active = true;
        SetWave(1);
        ScoreKeeper.BeginRun();
        PlayerShooting.BeginRun();
        return SceneName;
    }

    public static void End() => Active = false;

    public static void SaveBestWave() => PlayerPrefs.SetInt(WaveKey, Wave);

    /// <summary>어려운 정도: 0 = 쉬움, 1 = 보통, 2 = 어려움, 그 위로도 계속</summary>
    public static float Heat(int wave)
    {
        if (wave <= NormalWave) return (wave - 1) / (NormalWave - 1);
        if (wave <= HardWave) return 1f + (wave - NormalWave) / (HardWave - NormalWave);
        return 2f + (wave - HardWave) * BeyondStep;
    }

    /// <summary>웨이브를 바꾸고 난이도를 다시 계산 (이미 나온 적과 탄은 그대로)</summary>
    public static void SetWave(int wave)
    {
        Wave = Mathf.Max(1, wave);
        float heat = Heat(Wave);
        DifficultySettings easy = Difficulty.For(DifficultyLevel.Easy), normal = Difficulty.For(DifficultyLevel.Normal), hard = Difficulty.For(DifficultyLevel.Hard);
        float Mix(float a, float b, float c) => heat <= 1f ? Mathf.Lerp(a, b, heat) : b + (c - b) * (heat - 1f);

        DifficultySettings s = Settings;
        s.hearts = 3;
        s.heartChance = 0.35f;
        s.bulletSpeed = Mathf.Min(1.4f, Mix(easy.bulletSpeed, normal.bulletSpeed, hard.bulletSpeed));
        s.fireInterval = Mathf.Max(0.6f, Mix(easy.fireInterval, normal.fireInterval, hard.fireInterval));
        s.bulletCount = Mathf.Min(1.6f, Mix(easy.bulletCount, normal.bulletCount, hard.bulletCount));
        s.enemyMove = Mathf.Min(1.7f, Mix(easy.enemyMove, normal.enemyMove, hard.enemyMove));
        s.spawnInterval = Mathf.Max(0.5f, Mix(easy.spawnInterval, normal.spawnInterval, hard.spawnInterval));
        s.bossPause = Mathf.Max(0.7f, Mix(easy.bossPause, normal.bossPause, hard.bossPause));
        s.bossHealth = 1f;
        // 무기도 계속 강해지므로 적의 체력은 따로, 더 가파르게
        s.enemyHealth = 0.7f + 0.055f * (Wave - 1);
        s.itemInterval = 0.8f;
        s.coinsForSpecial = Mathf.Min(45, 25 + Wave);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = false;
        Wave = 1;
    }
}
