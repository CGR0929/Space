using TMPro;
using UnityEngine;

/// <summary>게임 화면 왼쪽 패널에 현재 난이도를 보여준다.</summary>
[RequireComponent(typeof(TMP_Text))]
public class DifficultyLabel : MonoBehaviour
{
    [Tooltip("난이도 위의 제목 (연습 모드면 PRACTICE로 바뀜)")]
    public TMP_Text caption;

    private void Start()
    {
        TMP_Text label = GetComponent<TMP_Text>();
        label.text = Difficulty.Label;
        label.color = Difficulty.LabelColor;
        if (caption != null && Practice.Active) caption.text = "PRACTICE";
    }
}
