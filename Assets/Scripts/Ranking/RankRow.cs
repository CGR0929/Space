using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>순위표의 한 줄: 순위, 아이디, 도달한 웨이브, 플레이 시간, 점수</summary>
[RequireComponent(typeof(CanvasGroup))]
public class RankRow : MonoBehaviour
{
    public Image back;
    public TMP_Text placeText;
    public TMP_Text idText;
    public TMP_Text detailText;
    public TMP_Text timeText;
    public TMP_Text scoreText;

    private static readonly Color Gold = new Color(1f, 0.83f, 0.3f), Silver = new Color(0.82f, 0.88f, 0.96f), Bronze = new Color(0.95f, 0.6f, 0.35f);
    private static readonly Color Plain = new Color(0.72f, 0.78f, 0.9f), Mine = new Color(0.45f, 0.95f, 1f);
    private static readonly Color PlainBack = new Color(0.3f, 0.45f, 0.8f, 0.1f), MineBack = new Color(0.2f, 0.75f, 0.95f, 0.28f);

    private CanvasGroup group;

    private void Awake() => group = GetComponent<CanvasGroup>();

    public void Clear()
    {
        StopAllCoroutines();
        group.alpha = 0f;
    }

    public void Show(RankingService.Entry entry, bool me, float delay)
    {
        placeText.SetText("{0}", entry.place);
        idText.text = entry.id;
        detailText.text = entry.wave > 0 ? "WAVE " + entry.wave : "";
        timeText.text = entry.time > 0 ? PlayTime.Text(entry.time) : "";
        // 플레이 시간을 재기 전 시즌이면 웨이브를 가운데에
        detailText.rectTransform.anchorMin = new Vector2(detailText.rectTransform.anchorMin.x, entry.time > 0 ? 0.5f : 0.05f);
        scoreText.SetText("{0}", entry.score);

        Color medal = entry.place == 1 ? Gold : entry.place == 2 ? Silver : entry.place == 3 ? Bronze : Plain;
        placeText.color = medal;
        idText.color = me ? Mine : medal;
        scoreText.color = me ? Mine : Color.white;
        detailText.color = me ? Mine : new Color(0.72f, 0.6f, 0.95f);
        timeText.color = me ? Mine : new Color(0.62f, 0.8f, 0.95f);
        back.color = me ? MineBack : PlainBack;

        StopAllCoroutines();
        StartCoroutine(Appear(delay));
    }

    private IEnumerator Appear(float delay)
    {
        yield return new WaitForSecondsRealtime(delay);
        yield return Tween.Run(0.18f, t => group.alpha = t, unscaled: true);
    }
}
