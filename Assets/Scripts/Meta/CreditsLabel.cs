using TMPro;
using UnityEngine;

/// <summary>지금 가진 크레딧을 보여 주는 글 (메인 메뉴, 격납고). 바뀌면 숫자가 굴러 올라간다</summary>
[RequireComponent(typeof(TMP_Text))]
public class CreditsLabel : MonoBehaviour
{
    private TMP_Text label;
    private float shown;

    private void Awake() => label = GetComponent<TMP_Text>();

    private void OnEnable()
    {
        shown = Career.Credits;
        Write();
    }

    private void Update()
    {
        int target = Career.Credits;
        if (Mathf.Approximately(shown, target)) return;
        shown = Mathf.MoveTowards(shown, target, Mathf.Max(40f, Mathf.Abs(target - shown) * 4f) * Time.unscaledDeltaTime);
        Write();
    }

    private void Write() => label.SetText("{0}", Mathf.RoundToInt(shown));
}
