using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 플레이 화면 위에 잠깐 떠오르는 큰 글자 (ROUND 1, ROUND CLEAR). 게임을 멈추거나 화면을 가리지 않는다.
/// 얇은 띠가 펼쳐지며 글자가 자리를 잡고, 끝나면 띠가 닫히며 사라진다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class RoundBanner : MonoBehaviour
{
    [Tooltip("글자 뒤의 어두운 띠 (위아래 선 포함)")]
    public RectTransform band;
    public Image[] lines;
    public Image title;
    [Tooltip("글자 아래의 작은 글 (클리어 보너스). 없으면 표시하지 않음")]
    public TMP_Text subtitle;

    public float enterTime = 0.35f;
    public float exitTime = 0.3f;

    [Tooltip("글자가 차지할 수 있는 최대 폭 (플레이 영역 대비)")]
    public float maxWidth = 0.84f;

    private CanvasGroup group;

    public IEnumerator Play(Sprite sprite, Color lineColor, float holdTime, string text = null)
    {
        if (subtitle != null)
        {
            subtitle.text = text ?? "";
            subtitle.alpha = 0f;
        }
        if (group == null) group = GetComponent<CanvasGroup>();
        title.sprite = sprite;
        title.SetNativeSize();
        float width = ((RectTransform)transform).rect.width * maxWidth;
        float size = width > 0f ? Mathf.Min(1f, width / title.rectTransform.rect.width) : 1f;
        foreach (Image line in lines) line.color = lineColor;

        group.alpha = 0f;
        group.blocksRaycasts = false;
        gameObject.SetActive(true);

        yield return Tween.Run(enterTime, t =>
        {
            float e = Ease.OutCubic(t);
            group.alpha = e;
            band.localScale = new Vector3(Mathf.Lerp(0.2f, 1f, e), e, 1f);
            title.rectTransform.localScale = Vector3.one * (size * Mathf.LerpUnclamped(1.6f, 1f, Ease.OutBack(t)));
        });

        // 머무는 동안에도 아주 천천히 다가와 멈춘 느낌이 들지 않게
        yield return Tween.Run(holdTime, t =>
        {
            title.rectTransform.localScale = Vector3.one * (size * Mathf.Lerp(1f, 1.04f, t));
            if (subtitle != null) subtitle.alpha = Mathf.Clamp01(t * holdTime / 0.25f);
        });

        yield return Tween.Run(exitTime, t =>
        {
            float e = Ease.InCubic(t);
            group.alpha = 1f - e;
            band.localScale = new Vector3(1f, 1f - e, 1f);
            title.rectTransform.localScale = new Vector3(1.04f + 0.25f * e, 1.04f - 0.4f * e, 1f) * size;
        });

        gameObject.SetActive(false);
    }
}
