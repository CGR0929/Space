using UnityEngine;

/// <summary>
/// 점수와 연속 처치(콤보). 라운드가 바뀌어도 이어지고, 다시 시작(Retry)하면 그 라운드를 시작할 때의 점수로 돌아간다.
/// 최고 점수는 난이도별로, 무한 모드는 따로 저장한다. 점수가 같으면 플레이 시간(PlayTime)이 짧은 쪽이 새 기록이다.
///   콤보: 적을 잡을 때마다 +1, 일정 시간 안에 다음 적을 못 잡거나 맞으면 0
///   배율: 콤보 5 → ×2, 12 → ×3, 25 → ×4
///   익스텐드: 정해진 점수를 넘을 때마다 하트를 하나 되찾음 (PlayerHealth가 처리)
///   등급: 맞은 횟수·놓친 스펠카드·다시 시작한 횟수·스친 탄으로 클리어 화면에서 S~D (GradeReport)
/// </summary>
public static class ScoreKeeper
{
    /// <summary>콤보가 이어지는 시간 (초). 화면에 적이 없을 때는 줄지 않는다</summary>
    public const float ComboTime = 3f;

    private static readonly int[] comboSteps = { 5, 12, 25 };

    public static int Score
    {
        get => score.Value;
        private set => score.Value = plainScore = value;
    }
    // 점수는 섞어서 들고, 같은 수를 그냥도 적어 둔다. 메모리에서 찾아 고치면 그쪽을 건드리게 되어 들킨다
    private static SafeInt score;
    private static int plainScore;
    /// <summary>점수를 밖에서 고치지 않았는지</summary>
    public static bool Untouched => plainScore == score.Value;

    public static int Combo { get; private set; }
    public static int MaxCombo { get; private set; }
    /// <summary>이번 라운드에서 맞은 횟수 (무피격 보너스 판정용)</summary>
    public static int StageHits { get; private set; }

    /// <summary>이번 라운드에서 필살기를 쓴 횟수</summary>
    public static int StageSpecials { get; private set; }

    /// <summary>이번 게임에서 맞은 횟수, 다시 시작한 횟수, 보너스까지 받은 스펠카드와 전체 스펠카드 수</summary>
    public static int Hits { get; private set; }
    public static int Retries { get; private set; }
    public static int SpellsCaptured { get; private set; }
    public static int SpellsFaced { get; private set; }

    /// <summary>이 점수를 넘을 때마다 익스텐드</summary>
    public static readonly int[] ExtendScores = { 20000, 50000, 100000 };
    /// <summary>그 뒤로는 이만큼 더 얻을 때마다. 무한 모드는 뒤로 갈수록 점수가 빨리 올라서 훨씬 띄엄띄엄</summary>
    private static int ExtendEvery => Endless.Active ? 250000 : 100000;
    /// <summary>익스텐드 점수에 닿을 때 호출</summary>
    public static event System.Action Extended;

    /// <summary>이번 게임에서 탄을 아슬아슬하게 스친 횟수</summary>
    public static int Graze { get; private set; }
    public const int GrazeScore = 10;
    /// <summary>이번 게임에서 먹은 코인과 점수 조각 수</summary>
    public static int Gems { get; private set; }
    /// <summary>그중 코인 수</summary>
    public static int Coins { get; private set; }

    /// <summary>점수가 바뀔 때 호출</summary>
    public static event System.Action Changed;
    /// <summary>콤보가 바뀔 때 호출 (이전, 현재)</summary>
    public static event System.Action<int, int> ComboChanged;

    private static float comboLeft;
    private static int checkpointScore, checkpointMaxCombo, checkpointGraze, checkpointHits, checkpointCaptured, checkpointFaced;
    private static int stageStartGraze;
    private static float nextGrazeSound;
    private static int savedBest = -1, savedBestTime;
    private static string savedBestKey;

    public static int Multiplier => MultiplierFor(Combo);
    /// <summary>콤보가 끊기기까지 남은 비율 (1 → 0)</summary>
    public static float ComboRatio => Combo > 0 ? Mathf.Clamp01(comboLeft / ComboTime) : 0f;

    /// <summary>현재 난이도(또는 무한 모드)의 최고 점수 (지금 넘어섰으면 지금 점수)</summary>
    public static int Best => Endless.Active && FairPlay.Flagged ? SavedBest : Mathf.Max(SavedBest, Score);
    /// <summary>저장된 최고 점수를 넘었거나, 같은 점수를 더 빨리 냈는지 (첫 기록은 제외하지 않음)</summary>
    public static bool IsNewRecord => !Practice.Active && Score > 0 && (Score > SavedBest || Score == SavedBest && PlayTime.Seconds < savedBestTime)
        && !(Endless.Active && FairPlay.Flagged);

    /// <summary>이번 라운드에서 스친 횟수</summary>
    public static int StageGraze => Graze - stageStartGraze;

    /// <summary>클리어 등급과 그 이유</summary>
    public static GradeReport Grade => new GradeReport(Difficulty.Current, Hits, SpellsFaced - SpellsCaptured, Retries, Graze);

    public static int MultiplierFor(int combo)
    {
        int m = 1;
        foreach (int step in comboSteps)
            if (combo >= step) m++;
        return m;
    }

    private const string EndlessKey = "BestScore_Endless" + Endless.Season;
    private static string BestKey(DifficultyLevel level) => "BestScore_" + level;
    private static string CurrentKey => Endless.Active ? EndlessKey : BestKey(Difficulty.Current);

    public static int BestFor(DifficultyLevel level) => PlayerPrefs.GetInt(BestKey(level), 0);
    public static int BestEndless => PlayerPrefs.GetInt(EndlessKey, 0);
    /// <summary>무한 모드의 최고 점수를 냈을 때의 플레이 시간 (초, 모르면 0)</summary>
    public static int BestEndlessTime => PlayTime.BestFor(EndlessKey);

    private static int SavedBest
    {
        get
        {
            if (savedBest < 0 || savedBestKey != CurrentKey)
            {
                savedBestKey = CurrentKey;
                savedBest = PlayerPrefs.GetInt(savedBestKey, 0);
                savedBestTime = PlayTime.BestFor(savedBestKey);
            }
            return savedBest;
        }
    }

    // ───────────── 진행 ─────────────
    /// <summary>새 게임: 모두 0부터</summary>
    public static void BeginRun()
    {
        Score = MaxCombo = Graze = Gems = Coins = Hits = Retries = SpellsCaptured = SpellsFaced = 0;
        savedBest = -1;
        PlayTime.Begin();
        RunReward.Begin();
        BeginStage();
    }

    /// <summary>라운드를 시작할 때의 점수를 기억 (Retry하면 여기로 돌아옴)</summary>
    private static void SaveCheckpoint()
    {
        checkpointScore = Score;
        checkpointMaxCombo = MaxCombo;
        checkpointGraze = Graze;
        checkpointHits = Hits;
        checkpointCaptured = SpellsCaptured;
        checkpointFaced = SpellsFaced;
    }

    /// <summary>다시 시작: 라운드를 시작할 때의 점수로</summary>
    public static void RestoreCheckpoint()
    {
        Score = checkpointScore;
        MaxCombo = checkpointMaxCombo;
        Graze = checkpointGraze;
        Hits = checkpointHits;
        SpellsCaptured = checkpointCaptured;
        SpellsFaced = checkpointFaced;
        Retries++;
        savedBest = -1;
        BeginStage(keepCombo: false);
    }

    /// <summary>라운드 시작 (콤보는 이어짐)</summary>
    public static void BeginStage(bool keepCombo = true)
    {
        StageHits = StageSpecials = 0;
        stageStartGraze = Graze;
        if (!keepCombo) SetCombo(0);
        SaveCheckpoint();   // 앞 라운드를 깬 뒤 날아와 먹은 점수 조각까지 포함됨
        Changed?.Invoke();
    }

    /// <summary>최고 점수를 넘었으면 저장 (게임 오버·클리어·메뉴로 나갈 때)</summary>
    public static void SaveBest()
    {
        if (!IsNewRecord) return;
        PlayerPrefs.SetInt(CurrentKey, Score);
        PlayTime.SaveBest(CurrentKey);
        if (Endless.Active) Endless.SaveBestWave();
        PlayerPrefs.Save();
        // savedBest는 그대로 둠: 결과 화면이 "새 기록"을 표시할 수 있도록 다음 게임을 시작할 때 다시 읽는다
    }

    // ───────────── 점수 ─────────────
    /// <summary>적 처치: 콤보 +1, 배율을 곱한 점수를 더하고 그 자리에 숫자를 띄움</summary>
    public static int AddKill(int value, Vector3 position)
    {
        SetCombo(Combo + 1);
        Career.Add(CareerStat.Kills);
        int gained = value * Multiplier;
        Add(gained);
        ScorePopup.Show(position, gained, Multiplier);
        return gained;
    }

    /// <summary>배율 없이 더하는 보너스 (라운드 클리어, 넘친 아이템 등)</summary>
    public static void AddBonus(int value, Vector3? position = null)
    {
        Add(value);
        if (position.HasValue) ScorePopup.Show(position.Value, value, 1);
    }

    /// <summary>코인이나 점수 조각을 먹음 (팝업 없이 점수만)</summary>
    public static void AddGem(int value, bool coin = false)
    {
        Gems++;
        if (coin)
        {
            Coins++;
            Career.Add(CareerStat.Coins);
        }
        Add(value);
    }

    /// <summary>탄 스치기: 배율을 곱한 작은 점수와 함께 콤보 시간을 다시 채움</summary>
    public static void AddGraze(Vector3 position)
    {
        Graze++;
        Career.Add(CareerStat.Graze);
        KeepCombo();
        Add(GrazeScore * Multiplier);
        Effects.Impact(position, new Color(0.75f, 0.95f, 1f));
        if (Time.unscaledTime < nextGrazeSound) return;
        nextGrazeSound = Time.unscaledTime + 0.06f;
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Graze, 0.22f);
    }

    /// <summary>스펠카드 하나가 끝남 (bonus가 0이면 캡처 실패)</summary>
    public static void AddSpell(int bonus)
    {
        SpellsFaced++;
        if (bonus <= 0) return;
        SpellsCaptured++;
        Career.Add(CareerStat.Spells);
        Add(bonus);
    }

    /// <summary>필살기를 씀 (스펠카드·라운드 보너스 판정용)</summary>
    public static void OnSpecialUsed() => StageSpecials++;

    private static void Add(int value)
    {
        int before = Score;
        int after = Score += value;
        Changed?.Invoke();
        foreach (int line in ExtendScores)
            if (before < line && after >= line) Extended?.Invoke();
        int every = ExtendEvery;
        if (after / every > before / every && after >= 200000) Extended?.Invoke();
    }

    /// <summary>플레이어가 맞음: 콤보가 끊김</summary>
    public static void OnPlayerHit()
    {
        StageHits++;
        Hits++;
        SetCombo(0);
    }

    /// <summary>보스를 맞히는 동안에는 콤보가 끊기지 않게 시간을 다시 채움</summary>
    public static void KeepCombo()
    {
        if (Combo > 0) comboLeft = ComboTime;
    }

    /// <summary>콤보 시간 흐르기 (ScoreHud가 매 프레임 호출)</summary>
    public static void Tick(float deltaTime)
    {
        if (Combo == 0 || Enemy.AliveCount == 0) return;
        comboLeft -= deltaTime;
        if (comboLeft <= 0f) SetCombo(0);
    }

    private static void SetCombo(int value)
    {
        int previous = Combo;
        Combo = value;
        MaxCombo = Mathf.Max(MaxCombo, value);
        Career.Raise(CareerStat.BestCombo, value);
        comboLeft = ComboTime;
        if (previous != value) ComboChanged?.Invoke(previous, value);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Score = Combo = MaxCombo = StageHits = Graze = Gems = Coins = checkpointScore = checkpointMaxCombo = checkpointGraze = 0;
        nextGrazeSound = 0f;
        savedBest = -1;
        StageSpecials = Hits = Retries = SpellsCaptured = SpellsFaced = stageStartGraze = 0;
        checkpointHits = checkpointCaptured = checkpointFaced = 0;
        Extended = null;
        Changed = null;
        ComboChanged = null;
    }
}
