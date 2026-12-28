using UnityEngine;

/// <summary>
/// 스펠카드 하나의 진행: 이름, 제한 시간, 보너스. 맞지 않고 필살기도 쓰지 않은 채 깨면(캡처) 보너스를 받는다.
/// 보너스는 시간이 갈수록 줄어들고, 화면 표시는 SpellHud가 맡는다.
/// </summary>
public class SpellCard
{
    /// <summary>지금 진행 중인 스펠카드 (없으면 null)</summary>
    public static SpellCard Current { get; private set; }

    public readonly string name;
    public readonly float timeLimit;
    public float TimeLeft { get; private set; }

    private readonly int maxBonus;
    private readonly int hits, specials;
    private bool ended;

    private SpellCard(string name, float timeLimit, int maxBonus)
    {
        this.name = name;
        this.timeLimit = TimeLeft = Mathf.Max(1f, timeLimit);
        this.maxBonus = maxBonus;
        hits = ScoreKeeper.StageHits;
        specials = ScoreKeeper.StageSpecials;
    }

    /// <summary>맞았거나 필살기를 써서 보너스가 사라졌는지</summary>
    public bool Failed => ScoreKeeper.StageHits != hits || ScoreKeeper.StageSpecials != specials;

    /// <summary>지금 깨면 받을 보너스 (처음 값의 1/3까지 줄어듦)</summary>
    public int Bonus => Failed ? 0 : Mathf.RoundToInt(maxBonus * Mathf.Lerp(1f / 3f, 1f, TimeLeft / timeLimit) / 10f) * 10;

    /// <summary>시작: 화면에 이름과 남은 시간을 띄움. health를 넘기면 체력 막대도 함께 보여줌</summary>
    public static SpellCard Begin(string name, float timeLimit, int maxBonus, System.Func<float> health = null)
    {
        Current = new SpellCard(name, timeLimit, maxBonus);
        SpellHud.Show(Current, health);
        BGMManager.Instance?.PlaySFX(ProceduralSfx.SpellStart, 0.5f);
        return Current;
    }

    /// <summary>시간이 흐름. 제한 시간이 다 되면 true</summary>
    public bool Tick(float deltaTime)
    {
        if (ended) return false;
        TimeLeft = Mathf.Max(0f, TimeLeft - deltaTime);
        return TimeLeft <= 0f;
    }

    /// <summary>끝: broken이면 깬 것(캡처면 보너스), 아니면 시간 초과</summary>
    public void End(bool broken)
    {
        if (ended) return;
        ended = true;
        int bonus = broken ? Bonus : 0;
        SpellHud.Hide(this, broken, bonus);
        ScoreKeeper.AddSpell(bonus);
        if (Current == this) Current = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;
}
