using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 양옆 패널 HUD 연출: 적을 잡으면 숫자가 튀고, 필살기가 준비되면 아이콘이 튀어나와 맥동하며 READY 표시.
/// </summary>
public class HudFeel : MonoBehaviour
{
    [Header("남은 적")]
    public RectTransform killCount;

    [Header("필살기")]
    public RectTransform energyIcon;
    public Image energyGlow;
    public TMP_Text readyLabel;

    private PlayerSpecialEnergy energy;
    private bool ready;
    private Coroutine killPunch;
    private Coroutine iconPop;
    private float time;

    private void Start()
    {
        if (GameManager.instance != null) GameManager.instance.onEnemyKilled += OnEnemyKilled;

        energy = FindAnyObjectByType<PlayerSpecialEnergy>();
        if (energy != null) energy.EnergyChanged += OnEnergyChanged;

        ready = energy != null && energy.hasEnergy;
        if (readyLabel != null) readyLabel.alpha = ready ? 1f : 0f;
        if (energyGlow != null) SetAlpha(energyGlow, 0f);
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null) GameManager.instance.onEnemyKilled -= OnEnemyKilled;
        if (energy != null) energy.EnergyChanged -= OnEnergyChanged;
    }

    private void OnEnemyKilled()
    {
        if (killCount == null) return;
        if (killPunch != null) StopCoroutine(killPunch);
        killPunch = StartCoroutine(Tween.Run(0.3f, t =>
            killCount.localScale = Vector3.one * Mathf.Lerp(1.45f, 1f, Ease.OutCubic(t))));
    }

    private void OnEnergyChanged(bool hasEnergy)
    {
        ready = hasEnergy;
        if (energyIcon == null) return;

        if (iconPop != null) StopCoroutine(iconPop);
        if (hasEnergy)
        {
            iconPop = StartCoroutine(Tween.Run(0.4f, t =>
                energyIcon.localScale = Vector3.one * Ease.OutBack(t)));
        }
    }

    private void Update()
    {
        time += Time.unscaledDeltaTime;

        if (energyGlow != null)
        {
            float target = ready ? 0.45f + 0.25f * Mathf.Sin(time * 4f) : 0f;
            SetAlpha(energyGlow, Mathf.MoveTowards(energyGlow.color.a, target, Time.unscaledDeltaTime * 3f));
            energyGlow.rectTransform.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(time * 4f));
        }

        if (readyLabel != null)
        {
            float target = ready ? 0.65f + 0.35f * Mathf.Sin(time * 6f) : 0f;
            readyLabel.alpha = Mathf.MoveTowards(readyLabel.alpha, target, Time.unscaledDeltaTime * 4f);
        }

        if (ready && energyIcon != null && iconPop == null)
            energyIcon.localScale = Vector3.one * (1f + 0.05f * Mathf.Sin(time * 4f));
    }

    private void LateUpdate()
    {
        // 튀어나오는 연출이 끝났으면 맥동으로 넘어감
        if (iconPop != null && energyIcon != null && Mathf.Abs(energyIcon.localScale.x - 1f) < 0.001f)
            iconPop = null;
    }

    private static void SetAlpha(Graphic g, float a)
    {
        Color c = g.color;
        c.a = a;
        g.color = c;
    }
}
