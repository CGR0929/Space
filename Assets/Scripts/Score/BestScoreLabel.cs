using TMPro;
using UnityEngine;

/// <summary>난이도 카드 아래의 최고 점수 (기록이 없으면 비워 둠)</summary>
[RequireComponent(typeof(TMP_Text))]
public class BestScoreLabel : MonoBehaviour
{
    public DifficultyLevel level;

    private void OnEnable()
    {
        int best = ScoreKeeper.BestFor(level);
        TMP_Text label = GetComponent<TMP_Text>();
        if (best > 0) label.SetText("BEST  {0}", best);
        else label.text = "";
    }
}
