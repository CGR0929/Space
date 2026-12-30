using TMPro;
using UnityEngine;

/// <summary>게임 중 플레이 시간 표시 (플레이 화면 오른쪽 아래)</summary>
[RequireComponent(typeof(TMP_Text))]
public class PlayTimeLabel : MonoBehaviour
{
    private TMP_Text label;
    private int shown = -1;

    private void Awake() => label = GetComponent<TMP_Text>();

    private void Update()
    {
        // 글자를 새로 만드는 일은 무거워서 초가 바뀔 때만
        if (shown == PlayTime.Seconds) return;
        shown = PlayTime.Seconds;
        label.text = "TIME " + PlayTime.Text(shown);
    }
}
