using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스 체력바: 보스 등장이 끝나면 서서히 나타나고, 체력을 실시간으로 반영한다.
/// 깎인 부분은 밝은 잔상(trail)으로 잠깐 남았다가 따라 줄어든다.
/// 보스 페이즈 경계에 눈금을 그리고, 페이즈가 바뀌면 체력바가 튄다.
/// </summary>
[RequireComponent(typeof(CanvasGroup))]
public class BossHealthBar : MonoBehaviour
{
    [Header("UI 연결")]
    [Tooltip("채워지는 이미지 (Fill Amount 방식)")]
    public Image fillImage;
    [Tooltip("깎인 체력을 잠시 보여주는 잔상 이미지 (선택)")]
    public Image trailImage;
    public CanvasGroup canvasGroup;

    [Header("잔상")]
    public float trailDelay = 0.35f;
    public float trailSpeed = 0.6f;

    [Header("보스 연결")]
    [Tooltip("비워두면 씬에서 자동으로 찾음")]
    public Boss boss;
    [Tooltip("나타나는 속도 (1 = 1초)")]
    public float fadeSpeed = 1f;

    [Header("페이즈 눈금")]
    public Color tickColor = new Color(0.08f, 0.02f, 0.04f, 0.85f);
    public float tickWidth = 4f;

    private float lastValue = 1f;
    private float lastChangeTime;

    private void Start()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        if (boss == null) boss = FindAnyObjectByType<Boss>();
        if (boss == null)
        {
            GameLog.Warn("BossHealthBar: 씬에서 Boss를 찾지 못했습니다.");
            return;
        }

        boss.PhaseChanged += OnPhaseChanged;
        CreatePhaseTicks();
    }

    private void OnDestroy()
    {
        if (boss != null) boss.PhaseChanged -= OnPhaseChanged;
    }

    /// <summary>체력바 위, 각 페이즈가 시작되는 체력 비율 자리에 세로 눈금</summary>
    private void CreatePhaseTicks()
    {
        if (fillImage == null || boss.phases == null) return;
        RectTransform fill = fillImage.rectTransform;

        // 채움 이미지와 같은 영역을 덮는 눈금 묶음
        var group = new GameObject("PhaseTicks", typeof(RectTransform)).GetComponent<RectTransform>();
        group.SetParent(fill.parent, false);
        group.SetSiblingIndex(fill.GetSiblingIndex() + 1);
        group.anchorMin = fill.anchorMin;
        group.anchorMax = fill.anchorMax;
        group.pivot = fill.pivot;
        group.offsetMin = fill.offsetMin;
        group.offsetMax = fill.offsetMax;

        for (int i = 1; i < boss.phases.Length; i++)
        {
            float x = Mathf.Clamp01(boss.phases[i].healthBelow);
            var tick = new GameObject("Tick", typeof(RectTransform), typeof(Image));
            var rt = tick.GetComponent<RectTransform>();
            rt.SetParent(group, false);
            rt.anchorMin = new Vector2(x, 0f);
            rt.anchorMax = new Vector2(x, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(tickWidth, 0f);
            rt.anchoredPosition = Vector2.zero;
            var img = tick.GetComponent<Image>();
            img.sprite = fillImage.sprite;
            img.color = tickColor;
            img.raycastTarget = false;
        }
    }

    private void OnPhaseChanged(int phase)
    {
        StopAllCoroutines();
        StartCoroutine(Tween.Run(0.45f, t =>
            transform.localScale = new Vector3(1f + 0.04f * (1f - Ease.OutCubic(t)), 1f + 0.5f * (1f - Ease.OutCubic(t)), 1f)));
    }

    private void Update()
    {
        if (boss == null || !boss.IsAlive)
        {
            canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 0f, fadeSpeed * 2f * Time.unscaledDeltaTime);
            if (canvasGroup.alpha <= 0f) gameObject.SetActive(false);
            return;
        }

        if (!boss.HasEntered()) return;

        if (canvasGroup.alpha < 1f) canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeSpeed * Time.deltaTime);

        float value = boss.GetHealthPercent();
        if (!Mathf.Approximately(value, lastValue))
        {
            lastValue = value;
            lastChangeTime = Time.time;
        }
        if (fillImage != null) fillImage.fillAmount = value;
        UpdateTrail(value);
    }

    private void UpdateTrail(float value)
    {
        if (trailImage == null) return;

        if (trailImage.fillAmount <= value)
            trailImage.fillAmount = value;
        else if (Time.time - lastChangeTime >= trailDelay)
            trailImage.fillAmount = Mathf.MoveTowards(trailImage.fillAmount, value, trailSpeed * Time.deltaTime);
    }
}
