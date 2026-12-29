using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 왼쪽 패널의 하트(목숨) 줄. 잃은 하트는 터지듯 커졌다가 빈 하트가 되고, 얻은 하트는 튀어나오며 채워진다.
/// 하트가 하나만 남으면 두근거린다.
/// </summary>
public class HeartBar : MonoBehaviour
{
    [Tooltip("하트 이미지들 (왼쪽부터, 최대 하트 수 이상)")]
    public Image[] hearts;
    public Sprite fullSprite;
    public Sprite emptySprite;
    [Tooltip("하트 사이 간격 (캔버스 단위)")]
    public float spacing = 66f;

    private PlayerHealth player;
    private Coroutine[] punches;
    private float time;

    private void Start()
    {
        punches = new Coroutine[hearts.Length];
        player = FindAnyObjectByType<PlayerHealth>();
        if (player == null) return;

        player.HeartsChanged += OnHeartsChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        if (player != null) player.HeartsChanged -= OnHeartsChanged;
    }

    /// <summary>칸 수에 맞춰 가운데 정렬하고 채움 상태를 그린다</summary>
    private void Refresh()
    {
        int slots = Mathf.Min(player.MaxHearts, hearts.Length);
        for (int i = 0; i < hearts.Length; i++)
        {
            hearts[i].gameObject.SetActive(i < slots);
            hearts[i].sprite = i < player.Hearts ? fullSprite : emptySprite;
            hearts[i].rectTransform.anchoredPosition = new Vector2((i - (slots - 1) * 0.5f) * spacing, 0f);
        }
    }

    private void OnHeartsChanged(int previous, int current)
    {
        Refresh();
        for (int i = Mathf.Min(previous, current); i < Mathf.Max(previous, current) && i < hearts.Length; i++)
        {
            if (punches[i] != null) StopCoroutine(punches[i]);
            punches[i] = StartCoroutine(Punch(i, gained: current > previous));
        }
    }

    private IEnumerator Punch(int index, bool gained)
    {
        Image heart = hearts[index];
        yield return Tween.Run(gained ? 0.45f : 0.4f, t =>
        {
            heart.rectTransform.localScale = Vector3.one * (gained ? Ease.OutBack(t) : Mathf.Lerp(1.7f, 1f, Ease.OutCubic(t)));
            heart.color = gained ? Color.white : Color.Lerp(new Color(1f, 0.35f, 0.35f), Color.white, t);
        }, unscaled: true);
        punches[index] = null;
    }

    private void Update()
    {
        if (player == null || hearts.Length == 0) return;

        // 마지막 하트: 두근두근
        time += Time.deltaTime;
        if (punches[0] == null)
        {
            float scale = player.Hearts == 1 ? 1f + Mathf.Pow(Mathf.Abs(Mathf.Sin(time * 4.2f)), 6f) * 0.22f : 1f;
            RectTransform heart = hearts[0].rectTransform;
            if (heart.localScale.x != scale) heart.localScale = Vector3.one * scale;
        }
    }
}
