using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 클리어·게임 오버 화면의 결과: 점수가 0부터 굴러 올라가고, 최고 기록이면 NEW RECORD가 깜빡인다.
/// 화면이 켜질 때 최고 점수도 저장한다.
/// </summary>
public class ResultPanel : MonoBehaviour
{
    public TMP_Text scoreText;
    [Tooltip("최고 점수 줄")]
    public TMP_Text bestText;
    [Tooltip("최대 콤보·남은 하트 줄 (없어도 됨)")]
    public TMP_Text detailText;
    public TMP_Text recordText;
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
        bestText.SetText("BEST  {0}", best);
        if (detailText != null)
        {
            PlayerHealth player = FindAnyObjectByType<PlayerHealth>(FindObjectsInactive.Include);
            detailText.SetText("MAX COMBO  {0}      LIFE  {1}", ScoreKeeper.MaxCombo, player != null ? player.Hearts : 0);
        }
        recordText.alpha = 0f;
        StartCoroutine(Count());
    }

    private IEnumerator Count()
    {
        yield return new WaitForSecondsRealtime(startDelay);
        int target = ScoreKeeper.Score;
        yield return Tween.Run(countTime, t => scoreText.SetText("{0:0}", Mathf.Round(target * Ease.OutCubic(t))), unscaled: true);
        scoreText.SetText("{0}", target);
        counted = true;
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
