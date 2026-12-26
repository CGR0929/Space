using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 보스 체력바: 보스 등장이 끝나면 서서히 나타나고, 체력을 실시간으로 반영한다.
/// 깎인 부분은 밝은 잔상(trail)으로 잠깐 남았다가 따라 줄어든다.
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

    private float lastValue = 1f;
    private float lastChangeTime;

    private void Start()
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        canvasGroup.alpha = 0f;

        if (boss == null) boss = FindAnyObjectByType<Boss>();
        if (boss == null) GameLog.Warn("BossHealthBar: 씬에서 Boss를 찾지 못했습니다.");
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

        canvasGroup.alpha = Mathf.MoveTowards(canvasGroup.alpha, 1f, fadeSpeed * Time.deltaTime);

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
