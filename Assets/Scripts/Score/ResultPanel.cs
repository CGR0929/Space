using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 클리어·게임 오버 화면의 결과: 점수가 0부터 굴러 올라가고, 최고 기록이면 NEW RECORD가 깜빡인다.
/// 화면이 켜질 때 최고 점수를 저장하고 온라인 순위표에도 올린다. 순위를 받으면 최고 점수 옆에 보여 준다.
/// </summary>
public class ResultPanel : MonoBehaviour
{
    public TMP_Text scoreText;
    [Tooltip("최고 점수 줄")]
    public TMP_Text bestText;
    [Tooltip("최대 콤보·남은 하트 줄 (없어도 됨)")]
    public TMP_Text detailText;
    public TMP_Text recordText;
    [Tooltip("클리어 등급 S~D (없어도 됨)")]
    public TMP_Text rankText;
    public CanvasGroup rankGroup;
    public float countTime = 1.1f;
    [Tooltip("숫자가 올라가기 시작할 때까지 (초)")]
    public float startDelay = 0.5f;

    private bool record;
    private bool counted;

    private void OnEnable()
    {
        record = ScoreKeeper.IsNewRecord;
        int best = ScoreKeeper.Best;
        ScoreKeeper.SaveBest();

        counted = false;
        scoreText.SetText("0");
        bestText.text = $"BEST  {best}";
        // 클리어 화면에만 등급이 있음
        RankingService.SubmitRun(cleared: rankGroup != null, (result, board) =>
        {
            if (this == null || result != RankingService.Result.Ok || !board.HasMe) return;
            bestText.text = $"BEST  {best}      <color=#FFD35A>RANKING  {board.me.place} / {board.total}</color>";
        });
        if (detailText != null)
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            detailText.text = $"<nobr>MAX COMBO  {ScoreKeeper.MaxCombo}</nobr>     <nobr>GRAZE  {ScoreKeeper.Graze}</nobr>     " +
                              $"<nobr>SPELL  {ScoreKeeper.SpellsCaptured}/{ScoreKeeper.SpellsFaced}</nobr>     <nobr>LIFE  {(player != null ? player.Hearts : 0)}</nobr>";
        }
        if (rankGroup != null)
        {
            rankGroup.alpha = 0f;
            rankText.text = ScoreKeeper.Rank;
            rankText.color = RankColor(ScoreKeeper.Rank);
        }
        recordText.alpha = 0f;
        StartCoroutine(Count());
    }

    /// <summary>RANKING 버튼: 온라인 순위표 열기</summary>
    public void OpenRanking() => RankingScreen.Open();

    private IEnumerator Count()
    {
        yield return new WaitForSecondsRealtime(startDelay);
        int target = ScoreKeeper.Score;
        yield return Tween.Run(countTime, t => scoreText.SetText("{0:0}", Mathf.Round(target * Ease.OutCubic(t))), unscaled: true);
        scoreText.SetText("{0}", target);
        counted = true;
        if (rankGroup != null)
        {
            BGMManager.Instance?.PlaySFX(ProceduralSfx.SpellBonus, 0.6f);
            yield return Tween.Run(0.3f, t =>
            {
                rankGroup.alpha = t;
                rankGroup.transform.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, Ease.OutBack(t));
            }, unscaled: true);
        }
        if (!record) yield break;

        BGMManager.Instance?.PlaySFX(ProceduralSfx.HeartUp, 0.6f);
        yield return Tween.Run(0.35f, t => recordText.rectTransform.localScale = Vector3.one * Ease.OutBack(t), unscaled: true);
        while (Narrator.IsSpeaking) yield return null;
        Narrator.Say("record");
    }

    private static Color RankColor(string rank) => rank switch
    {
        "S" => new Color(1f, 0.85f, 0.3f),
        "A" => new Color(1f, 0.5f, 0.35f),
        "B" => new Color(0.45f, 0.85f, 1f),
        "C" => new Color(0.55f, 0.95f, 0.6f),
        _ => new Color(0.7f, 0.74f, 0.85f),
    };

    private void Update()
    {
        if (record && counted) recordText.alpha = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f);
    }
}
