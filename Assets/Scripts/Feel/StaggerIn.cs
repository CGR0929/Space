using System.Collections;
using UnityEngine;

/// <summary>
/// UI 요소들을 차례로 미끄러지며 나타나게 한다 (메인 메뉴 버튼 등).
/// </summary>
public class StaggerIn : MonoBehaviour
{
    public RectTransform[] items;
    [Tooltip("첫 요소가 나타나기 전 대기 (초)")]
    public float delay = 0.2f;
    [Tooltip("요소 사이 간격 (초)")]
    public float stagger = 0.08f;
    public float duration = 0.45f;
    [Tooltip("시작 위치 (원래 위치 기준)")]
    public Vector2 offset = new Vector2(0f, -50f);

    private IEnumerator Start()
    {
        if (items == null || items.Length == 0) yield break;

        var groups = new CanvasGroup[items.Length];
        var basePositions = new Vector2[items.Length];
        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] == null) continue;
            groups[i] = items[i].GetComponent<CanvasGroup>();
            if (groups[i] == null) groups[i] = items[i].gameObject.AddComponent<CanvasGroup>();
            groups[i].alpha = 0f;
            basePositions[i] = items[i].anchoredPosition;
            items[i].anchoredPosition = basePositions[i] + offset;
        }

        yield return new WaitForSecondsRealtime(delay);

        for (int i = 0; i < items.Length; i++)
        {
            if (items[i] == null) continue;
            StartCoroutine(Animate(items[i], groups[i], basePositions[i]));
            yield return new WaitForSecondsRealtime(stagger);
        }

        yield return new WaitForSecondsRealtime(duration);
        yield return null;
        ScreenLayout.Settle(this);
    }

    private IEnumerator Animate(RectTransform item, CanvasGroup group, Vector2 basePosition)
    {
        yield return Tween.Run(duration, t =>
        {
            float e = Ease.OutCubic(t);
            item.anchoredPosition = basePosition + offset * (1f - e);
            group.alpha = e;
        }, unscaled: true);
    }
}
