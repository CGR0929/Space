using System.Collections;
using UnityEngine;

/// <summary>
/// 패널이 켜질 때 살짝 커지며(또는 작아지며) 나타나는 연출. 일시정지 중에도 동작한다.
/// </summary>
public class PanelPop : MonoBehaviour
{
    [Tooltip("투명도도 함께 서서히 (다른 스크립트가 투명도를 다루는 패널은 끄기)")]
    public bool fadeAlpha = true;
    [Tooltip("시작 크기 비율 (1보다 크면 위에서 내려앉는 느낌)")]
    public float fromScale = 0.92f;
    public float duration = 0.22f;

    private CanvasGroup group;
    private Vector3 baseScale;
    private bool initialized;

    private void Awake()
    {
        baseScale = transform.localScale;
        if (fadeAlpha)
        {
            group = GetComponent<CanvasGroup>();
            if (group == null) group = gameObject.AddComponent<CanvasGroup>();
        }
        initialized = true;
    }

    private void OnEnable()
    {
        if (!initialized) return;
        StopAllCoroutines();
        StartCoroutine(Pop());
    }

    private void OnDisable()
    {
        transform.localScale = baseScale;
        if (group != null) group.alpha = 1f;
    }

    private IEnumerator Pop()
    {
        yield return Tween.Run(duration, t =>
        {
            float e = fromScale < 1f ? Ease.OutBack(t) : Ease.OutCubic(t);
            transform.localScale = baseScale * Mathf.LerpUnclamped(fromScale, 1f, e);
            if (group != null) group.alpha = Ease.OutCubic(t);
        }, unscaled: true);
    }
}
