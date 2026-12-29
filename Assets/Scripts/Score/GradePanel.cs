using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 클리어 화면의 등급 설명: 어디서 몇 점이 깎이고 더해져 이 등급이 됐는지 한 줄씩 보여 주고,
/// 다음 등급까지 모자란 점수와 가장 크게 깎인 이유에 맞는 도움말을 붙인다.
/// </summary>
public class GradePanel : MonoBehaviour
{
    [Tooltip("줄: 기본 점수, 맞은 횟수, 놓친 스펠, 다시 시작, 스친 탄, 합계")]
    public CanvasGroup[] rows;
    [Tooltip("계산식 (줄과 같은 순서, 기본 점수와 합계는 비움)")]
    public TMP_Text[] counts;
    [Tooltip("점수 (줄과 같은 순서)")]
    public TMP_Text[] points;
    [Tooltip("등급표 S 90 · A 74 · B 56 · C 38 · D")]
    public TMP_Text[] ladder;
    public Image ladderMark;
    [Tooltip("다음 등급까지 모자란 점수 (S면 숨김)")]
    public CanvasGroup nextGroup;
    public TMP_Text nextText;
    public Image tip;
    [Tooltip("도움말: 맞은 횟수, 놓친 스펠, 다시 시작이 가장 큰 감점일 때와 감점이 거의 없을 때")]
    public Sprite tipHits, tipSpells, tipRetries, tipPerfect;

    private static readonly Color Loss = new Color(1f, 0.45f, 0.42f), Gain = new Color(0.5f, 0.95f, 0.6f), None = new Color(0.55f, 0.62f, 0.76f);
    private static readonly Color Dim = new Color(0.42f, 0.48f, 0.62f);

    /// <summary>지금 보여 주는 내용 (테스트용)</summary>
    public GradeReport Shown { get; private set; }

    /// <summary>내용을 채우고 모두 숨겨 둠 (Reveal로 차례차례 나타남)</summary>
    public void Fill(GradeReport r)
    {
        Shown = r;
        points[0].SetText("{0}", GradeReport.Base);
        Row(1, r.hits, GradeReport.HitCost, r.HitLoss);
        Row(2, r.missedSpells, GradeReport.SpellCost, r.SpellLoss);
        Row(3, r.retries, GradeReport.RetryCost, r.RetryLoss);
        counts[4].text = $"{r.graze} / {GradeReport.GrazePerPoint}";
        points[4].text = r.GrazeGain > 0 ? "+" + r.GrazeGain : "0";
        points[4].color = r.GrazeGain > 0 ? Gain : None;
        points[5].SetText("{0}", r.Total);
        points[5].color = GradeReport.ColorOf(r.Index);

        for (int i = 0; i < ladder.Length; i++)
        {
            bool mine = i == r.Index;
            ladder[i].text = i == ladder.Length - 1 ? GradeReport.Letters[i] : $"{GradeReport.Letters[i]} {GradeReport.Lines[i]}";
            ladder[i].color = mine ? GradeReport.ColorOf(i) : Dim;
            if (mine) ladderMark.rectTransform.SetParent(ladder[i].rectTransform, false);
        }
        ladderMark.color = new Color(1f, 1f, 1f, 0.14f);

        nextGroup.gameObject.SetActive(r.Index > 0);
        if (r.Index > 0)
        {
            nextText.text = $"{GradeReport.Letters[r.Index - 1]}   +{r.ToNext}";
            nextText.color = GradeReport.ColorOf(r.Index - 1);
        }

        tip.sprite = r.Index == 0 ? tipPerfect
            : r.HitLoss >= r.SpellLoss && r.HitLoss >= r.RetryLoss ? tipHits
            : r.RetryLoss >= r.SpellLoss ? tipRetries : tipSpells;
        tip.SetNativeSize();

        foreach (CanvasGroup row in rows) row.alpha = 0f;
        nextGroup.alpha = 0f;
        SetTip(0f);
    }

    private void Row(int row, int count, int cost, int loss)
    {
        counts[row].text = $"{count} x {cost}";
        points[row].text = loss > 0 ? "-" + loss : "0";
        points[row].color = loss > 0 ? Loss : None;
    }

    private void SetTip(float alpha)
    {
        Color c = tip.color;
        c.a = alpha;
        tip.color = c;
    }

    /// <summary>한 줄씩 나타남 (합계는 조금 뜸을 들임)</summary>
    public IEnumerator Reveal()
    {
        for (int i = 0; i < rows.Length; i++)
        {
            CanvasGroup row = rows[i];
            if (i == rows.Length - 1) yield return new WaitForSecondsRealtime(0.15f);
            BGMManager.Instance?.PlaySFX(ProceduralSfx.Graze, 0.3f);
            yield return Tween.Run(0.14f, t => row.alpha = t, unscaled: true);
        }
    }

    /// <summary>등급이 찍힌 뒤: 다음 등급과 도움말</summary>
    public IEnumerator RevealAdvice() => Tween.Run(0.3f, t =>
    {
        nextGroup.alpha = t;
        SetTip(t);
    }, unscaled: true);
}
