using UnityEngine;

/// <summary>
/// 클리어 등급을 어떻게 매겼는지: 100점에서 시작해 맞은 횟수·놓친 스펠카드·다시 시작한 횟수만큼 깎고, 탄을 스친 만큼 더한다.
/// 어려운 난이도일수록 한 번에 덜 깎는다. 클리어 화면(GradePanel)이 이 내용을 그대로 보여 준다.
/// </summary>
public readonly struct GradeReport
{
    public const int Base = 100;
    // 난이도별(쉬움, 보통, 어려움) 감점: 한 번 맞음, 스펠카드 하나를 놓침, 한 번 다시 시작함
    private static readonly int[] hitCosts = { 2, 2, 1 }, spellCosts = { 2, 2, 1 }, retryCosts = { 6, 5, 4 };
    /// <summary>탄을 이만큼 스칠 때마다 1점, 최대 MaxGraze점</summary>
    public const int GrazePerPoint = 30, MaxGraze = 10;

    /// <summary>등급과 필요한 점수 (높은 것부터)</summary>
    public static readonly string[] Letters = { "S", "A", "B", "C", "D" };
    public static readonly int[] Lines = { 90, 74, 56, 35, 0 };

    public readonly int hits, missedSpells, retries, graze;
    private readonly DifficultyLevel level;

    public GradeReport(DifficultyLevel level, int hits, int missedSpells, int retries, int graze)
    {
        this.level = level;
        this.hits = hits;
        this.missedSpells = missedSpells;
        this.retries = retries;
        this.graze = graze;
    }

    public int HitCost => hitCosts[(int)level];
    public int SpellCost => spellCosts[(int)level];
    public int RetryCost => retryCosts[(int)level];
    public int HitLoss => hits * HitCost;
    public int SpellLoss => missedSpells * SpellCost;
    public int RetryLoss => retries * RetryCost;
    public int GrazeGain => Mathf.Min(MaxGraze, graze / GrazePerPoint);
    public int Total => Mathf.Max(0, Raw);
    // 0 아래로도 내려가는 점수: 다음 등급까지 정말 모자란 만큼을 알려 줄 때
    private int Raw => Base - HitLoss - SpellLoss - RetryLoss + GrazeGain;

    /// <summary>등급의 번호 (0 = S)</summary>
    public int Index
    {
        get
        {
            int total = Total, i = 0;
            while (i < Lines.Length - 1 && total < Lines[i]) i++;
            return i;
        }
    }

    public string Letter => Letters[Index];
    /// <summary>한 등급 위까지 모자란 점수 (이미 S면 0)</summary>
    public int ToNext => Index == 0 ? 0 : Lines[Index - 1] - Raw;

    public static Color ColorOf(int index) => index switch
    {
        0 => new Color(1f, 0.85f, 0.3f),
        1 => new Color(1f, 0.5f, 0.35f),
        2 => new Color(0.45f, 0.85f, 1f),
        3 => new Color(0.55f, 0.95f, 0.6f),
        _ => new Color(0.7f, 0.74f, 0.85f),
    };
}
