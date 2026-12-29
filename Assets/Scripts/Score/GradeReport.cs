using UnityEngine;

/// <summary>
/// 클리어 등급을 어떻게 매겼는지: 100점에서 시작해 맞은 횟수·놓친 스펠카드·다시 시작한 횟수만큼 깎고, 탄을 스친 만큼 더한다.
/// 클리어 화면(GradePanel)이 이 내용을 그대로 보여 준다.
/// </summary>
public readonly struct GradeReport
{
    public const int Base = 100;
    public const int HitCost = 6, SpellCost = 5, RetryCost = 12;
    /// <summary>탄을 이만큼 스칠 때마다 1점, 최대 MaxGraze점</summary>
    public const int GrazePerPoint = 40, MaxGraze = 10;

    /// <summary>등급과 필요한 점수 (높은 것부터)</summary>
    public static readonly string[] Letters = { "S", "A", "B", "C", "D" };
    public static readonly int[] Lines = { 90, 74, 56, 38, 0 };

    public readonly int hits, missedSpells, retries, graze;

    public GradeReport(int hits, int missedSpells, int retries, int graze)
    {
        this.hits = hits;
        this.missedSpells = missedSpells;
        this.retries = retries;
        this.graze = graze;
    }

    public int HitLoss => hits * HitCost;
    public int SpellLoss => missedSpells * SpellCost;
    public int RetryLoss => retries * RetryCost;
    public int GrazeGain => Mathf.Min(MaxGraze, graze / GrazePerPoint);
    public int Total => Mathf.Max(0, Base - HitLoss - SpellLoss - RetryLoss + GrazeGain);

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
    public int ToNext => Index == 0 ? 0 : Lines[Index - 1] - Total;

    public static Color ColorOf(int index) => index switch
    {
        0 => new Color(1f, 0.85f, 0.3f),
        1 => new Color(1f, 0.5f, 0.35f),
        2 => new Color(0.45f, 0.85f, 1f),
        3 => new Color(0.55f, 0.95f, 0.6f),
        _ => new Color(0.7f, 0.74f, 0.85f),
    };
}
