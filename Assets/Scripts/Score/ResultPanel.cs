using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 클리어·게임 오버 화면의 결과: 점수가 0부터 굴러 올라가고, 최고 기록이면 NEW RECORD가 깜빡인다.
/// 화면이 켜질 때 최고 점수를 저장한다. 무한 모드의 점수는 온라인 순위표에도 올리고, 순위를 받으면 최고 점수 옆에 보여 준다.
/// 스토리를 클리어하면 등급이 왜 그렇게 나왔는지 GradePanel이 한 줄씩 보여 준 뒤 등급을 찍는다.
/// </summary>
public class ResultPanel : MonoBehaviour
{
    public TMP_Text scoreText;
    [Tooltip("최고 점수 줄")]
    public TMP_Text bestText;
    [Tooltip("플레이 시간·최대 콤보·남은 하트 줄 (없어도 됨)")]
    public TMP_Text detailText;
    public TMP_Text recordText;
    [Tooltip("클리어 등급 S~D (없어도 됨)")]
    public TMP_Text rankText;
    public CanvasGroup rankGroup;
    [Tooltip("등급을 매긴 이유 (없어도 됨)")]
    public GradePanel gradePanel;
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
        RewardBanner.Show(RunReward.Grant(ClearUIManager.IsShowing));

        counted = false;
        scoreText.SetText("0");
        bestText.text = $"BEST  {best}";
        RankingService.SubmitRun((result, board) =>
        {
            if (this == null) return;
            // 순위표에 못 올라간 까닭: 시작할 때 연결이 없었거나, 서버가 정상 플레이로 보지 않음
            string refused = result == RankingService.Result.NoTicket ? "OFFLINE  NOT RANKED" : result == RankingService.Result.Refused ? "NOT RANKED" : null;
            if (refused != null) bestText.text = $"BEST  {best}      <color=#8C93A8>{refused}</color>";
            if (result != RankingService.Result.Ok || !board.HasMe) return;
            bestText.text = $"BEST  {best}      <color=#FFD35A>RANKING  {board.me.place} / {board.total}</color>";
        });
        if (detailText != null)
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            var parts = new List<string>();
            if (Endless.Active) parts.Add($"<color=#C294FF>WAVE  {Endless.Wave}</color>");
            parts.Add($"<color=#FFD35A>TIME  {PlayTime.Text(PlayTime.Seconds)}</color>");
            parts.Add($"MAX COMBO  {ScoreKeeper.MaxCombo}");
            parts.Add($"GRAZE  {ScoreKeeper.Graze}");
            if (!Endless.Active || ScoreKeeper.SpellsFaced > 0) parts.Add($"SPELL  {ScoreKeeper.SpellsCaptured}/{ScoreKeeper.SpellsFaced}");
            if (!Endless.Active) parts.Add($"LIFE  {(player != null ? player.Hearts : 0)}");
            // 자리가 넓은 곳(PC의 무한 모드 결과)만 한 줄, 나머지는 두 개씩 두 줄. 줄은 여기서만 나눔
            const string gap = "     ";
            detailText.textWrappingMode = TextWrappingModes.NoWrap;
            detailText.text = Endless.Active && !Playfield.IsPortrait
                ? string.Join(gap, parts)
                : string.Join(gap, parts.GetRange(0, 2)) + "\n" + string.Join(gap, parts.GetRange(2, parts.Count - 2));
        }
        if (rankGroup != null)
        {
            rankGroup.alpha = 0f;
            GradeReport grade = ScoreKeeper.Grade;
            rankText.text = grade.Letter;
            rankText.color = GradeReport.ColorOf(grade.Index);
            if (gradePanel != null) gradePanel.Fill(grade);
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
        if (gradePanel != null) yield return gradePanel.Reveal();
        if (rankGroup != null)
        {
            BGMManager.Instance?.PlaySFX(ProceduralSfx.SpellBonus, 0.6f);
            yield return Tween.Run(0.3f, t =>
            {
                rankGroup.alpha = t;
                rankGroup.transform.localScale = Vector3.one * Mathf.LerpUnclamped(2.4f, 1f, Ease.OutBack(t));
            }, unscaled: true);
        }
        if (gradePanel != null) yield return gradePanel.RevealAdvice();
        if (!record) yield break;

        BGMManager.Instance?.PlaySFX(ProceduralSfx.HeartUp, 0.6f);
        yield return Tween.Run(0.35f, t => recordText.rectTransform.localScale = Vector3.one * Ease.OutBack(t), unscaled: true);
        while (Narrator.IsSpeaking) yield return null;
        Narrator.Say("record");
    }

    private void Update()
    {
        if (record && counted) recordText.alpha = 0.7f + 0.3f * Mathf.Sin(Time.unscaledTime * 6f);
    }
}
