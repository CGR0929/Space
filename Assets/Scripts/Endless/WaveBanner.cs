using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 웨이브가 바뀔 때 플레이 화면 위쪽에 잠깐 뜨는 "WAVE 12". 게임을 멈추지 않으며, 보스 웨이브는 붉게 보인다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class WaveBanner : MonoBehaviour
{
    public RectTransform content;
    public Image word;
    [Tooltip("숫자 자리 (왼쪽부터)")]
    public Image[] digits;
    [Tooltip("0~9 그림")]
    public Sprite[] numbers;
    [Tooltip("보스 웨이브의 글자와 숫자")]
    public Sprite wordSprite, bossWordSprite;
    public Sprite[] bossNumbers;
    [Tooltip("글자 둘레의 번지는 빛 때문에 겹쳐 놓는 폭")]
    public float overlap = 52f;
    [Tooltip("WAVE와 숫자 사이의 간격")]
    public float gap = 36f;
    public float holdTime = 0.85f;
    [Tooltip("세로 화면에서의 크기 배율")]
    public float portraitScale = 1.35f;

    private CanvasGroup group;
    private float alpha;

    private void Awake()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 0f;
        content.gameObject.SetActive(false);
    }

    public void Show(int wave, bool boss)
    {
        Sprite[] set = boss ? bossNumbers : numbers;
        word.sprite = boss ? bossWordSprite : wordSprite;
        word.SetNativeSize();

        string text = wave.ToString();
        float total = word.rectTransform.sizeDelta.x + gap - overlap;
        for (int i = 0; i < digits.Length; i++)
        {
            bool used = i < text.Length;
            digits[i].gameObject.SetActive(used);
            if (!used) continue;
            digits[i].sprite = set[text[i] - '0'];
            digits[i].SetNativeSize();
            total += digits[i].rectTransform.sizeDelta.x - (i > 0 ? overlap : 0f);
        }

        // 왼쪽부터 붙여 놓고 전체를 가운데로
        float x = -total * 0.5f;
        Put(word, ref x);
        x += gap - overlap;
        for (int i = 0; i < digits.Length && i < text.Length; i++)
        {
            Put(digits[i], ref x);
            x -= overlap;
        }

        StopAllCoroutines();
        StartCoroutine(Play());
    }

    private static void Put(Image image, ref float x)
    {
        float width = image.rectTransform.sizeDelta.x;
        image.rectTransform.anchoredPosition = new Vector2(x + width * 0.5f, 0f);
        x += width;
    }

    // 멈춘 동안에는 일시정지 메뉴의 글자와 겹치지 않게 숨김
    private void LateUpdate() => group.alpha = PauseManager.IsPaused ? 0f : alpha;

    private IEnumerator Play()
    {
        content.gameObject.SetActive(true);
        float size = Playfield.IsPortrait ? portraitScale : 1f;
        yield return Tween.Run(0.28f, t =>
        {
            alpha = Ease.OutCubic(t);
            content.localScale = Vector3.one * (size * Mathf.LerpUnclamped(1.7f, 1f, Ease.OutBack(t)));
        });
        yield return new WaitForSeconds(holdTime);
        yield return Tween.Run(0.3f, t =>
        {
            alpha = 1f - Ease.InCubic(t);
            content.localScale = new Vector3(1f + 0.3f * t, 1f - 0.5f * t, 1f) * size;
        });
        content.gameObject.SetActive(false);
    }
}
