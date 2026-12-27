using TMPro;
using UnityEngine;

/// <summary>게임 화면 왼쪽 패널에 현재 난이도를 보여준다.</summary>
[RequireComponent(typeof(TMP_Text))]
public class DifficultyLabel : MonoBehaviour
{
    private void Start()
    {
        TMP_Text label = GetComponent<TMP_Text>();
        label.text = Difficulty.Label;
        label.color = Difficulty.LabelColor;
    }
}
