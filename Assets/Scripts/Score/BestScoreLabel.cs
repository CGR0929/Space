using TMPro;
using UnityEngine;

/// <summary>난이도 카드·무한 모드 카드 아래의 최고 점수 (기록이 없으면 비워 둠)</summary>
[RequireComponent(typeof(TMP_Text))]
public class BestScoreLabel : MonoBehaviour
{
    public DifficultyLevel level;
    [Tooltip("난이도 대신 무한 모드의 최고 점수와 웨이브")]
    public bool endless;

    private void OnEnable()
    {
        int best = endless ? ScoreKeeper.BestEndless : ScoreKeeper.BestFor(level);
        TMP_Text label = GetComponent<TMP_Text>();
        if (best > 0 && endless) label.SetText("BEST  {0}     WAVE  {1}", best, Endless.BestWave);
        else if (best > 0) label.SetText("BEST  {0}", best);
        else label.text = "";
    }
}
