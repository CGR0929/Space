using UnityEngine;

/// <summary>
/// 무한 모드: 난이도를 고르지 않고 끝없이 이어지는 웨이브를 버티며 점수를 겨룬다 (순위표에는 이 기록만 올라간다).
/// 난이도는 웨이브마다 조금씩 오른다. 1웨이브는 쉬움, 7웨이브쯤 보통, 17웨이브쯤 어려움과 비슷하고 그 뒤로도 계속 올라간다.
/// 탄은 어려움보다 조금만 더 빨라지고, 대신 적이 많아지고 단단해지며 정예(6웨이브부터)와 되갚는 탄(10웨이브부터)이 섞인다.
/// </summary>
public static class Endless
{
    public const string SceneName = "Endless";
    /// <summary>이 웨이브마다 중간 보스가 나오고, 잡으면 무기를 고른다</summary>
    public const int BossEvery = 5;

    /// <summary>난이도가 보통·어려움과 같아지는 웨이브</summary>
    private const float NormalWave = 7f, HardWave = 17f;
    /// <summary>어려움을 넘어선 뒤 한 웨이브마다 더해지는 정도 (보통→어려움 차이를 1로 봄)</summary>
    private const float BeyondStep = 0.12f;
    /// <summary>정예가 나오기 시작하는 웨이브와, 쓰러지는 적이 탄을 되갚기 시작하는 웨이브, 보스가 둘씩 나오기 시작하는 웨이브</summary>
    public const int EliteWave = 6, RevengeWave = 10, TwinBossWave = 20;

    /// <summary>기록의 시즌. 점수를 서로 견줄 수 없을 만큼 규칙이 바뀌면 올려서 순위표와 최고 기록을 새로 시작함 (2: 능력 카드와 보조 무기, 3: 강해진 적과 새 능력)</summary>
    public const string Season = "3";
    public static readonly int SeasonNumber = int.Parse(Season);

    private const string WaveKey = "BestWave_Endless" + Season;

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
        Abilities.BeginRun();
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

    /// <summary>
    /// 적의 체력 배율. 카드로 얻는 능력이 곱해지며 강해지므로 갈수록 가파르게 올라간다.
    /// (봇으로 재서 맞춘 값: 반쯤 빗나가고 카드를 아무거나 골라도 한 웨이브가 20초 안팎)
    /// </summary>
    public static float HealthAt(int wave)
    {
        float w = wave - 1;
        return (0.75f + 0.09f * w + 0.0095f * w * w + 0.00022f * w * w * w) * SurgeAt(wave);
    }

    /// <summary>
    /// 능력이 다 자란 뒤(22웨이브쯤)부터 웨이브마다 4.5%씩 곱해지는 체력. 계속 쌓이는 카드가 끝없이 앞질러 나가면
    /// 그 뒤로는 웨이브가 올라가도 어려워지지 않으므로, 언젠가는 반드시 밀리게 한다.
    /// </summary>
    public static float SurgeAt(int wave) => wave <= SurgeWave ? 1f : Mathf.Pow(1.045f, Mathf.Min(wave - SurgeWave, 160));
    private const int SurgeWave = 22;

    /// <summary>그 웨이브의 정예 수</summary>
    public static int ElitesAt(int wave) => wave < EliteWave ? 0 : Mathf.Min(9, 1 + (wave - EliteWave) / 3);
    /// <summary>쓰러진 적이 되갚는 탄 수: 보통 적은 플레이어를 향해, 정예는 사방으로</summary>
    public static int Revenge => Wave < RevengeWave ? 0 : Wave < 18 ? 1 : Wave < 30 ? 3 : 5;
    public static int EliteRevenge => Mathf.Min(20, 8 + Wave / 4);
    /// <summary>이만큼 남았을 때 다음 웨이브가 미리 옴 (화면이 비어 있는 시간을 줄임)</summary>
    public static int OverlapAt(int wave) => Mathf.Min(6, wave / 3);

    /// <summary>웨이브를 바꾸고 난이도를 다시 계산 (이미 나온 적과 탄은 그대로)</summary>
    public static void SetWave(int wave)
    {
        Wave = Mathf.Max(1, wave);
        if (Active) Career.Raise(CareerStat.BestWave, Wave);
        float heat = Heat(Wave);
        DifficultySettings easy = Difficulty.For(DifficultyLevel.Easy), normal = Difficulty.For(DifficultyLevel.Normal), hard = Difficulty.For(DifficultyLevel.Hard);
        float Mix(float a, float b, float c) => heat <= 1f ? Mathf.Lerp(a, b, heat) : b + (c - b) * (heat - 1f);

        DifficultySettings s = Settings;
        s.hearts = 3;
        s.heartChance = Mathf.Lerp(0.35f, 0.15f, (Wave - 5f) / 20f);
        s.bulletSpeed = Mathf.Min(1.12f, Mix(easy.bulletSpeed, normal.bulletSpeed, hard.bulletSpeed));
        // 처음 네 웨이브는 몸을 풀 수 있게 덜 쏨 (1웨이브 35% 느리게 → 5웨이브부터 그대로)
        float warmUp = 1f + 0.35f * Mathf.Clamp01((5f - Wave) / 4f);
        s.fireInterval = Mathf.Max(0.6f, Mix(easy.fireInterval, normal.fireInterval, hard.fireInterval)) * warmUp;
        s.bulletCount = Mathf.Min(1.8f, Mix(easy.bulletCount, normal.bulletCount, hard.bulletCount));
        s.enemyMove = Mathf.Min(1.7f, Mix(easy.enemyMove, normal.enemyMove, hard.enemyMove));
        s.spawnInterval = Mathf.Max(0.5f, Mix(easy.spawnInterval, normal.spawnInterval, hard.spawnInterval));
        s.bossPause = Mathf.Max(0.7f, Mix(easy.bossPause, normal.bossPause, hard.bossPause));
        s.bossHealth = 1f;
        s.enemyHealth = HealthAt(Wave);
        s.itemInterval = Mathf.Lerp(0.8f, 1.15f, (Wave - 5f) / 20f);
        s.coinsForSpecial = Mathf.Min(45, 25 + Wave);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Active = false;
        Wave = 1;
    }
}
