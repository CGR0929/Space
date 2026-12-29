using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 양옆 패널 HUD 연출: 적을 잡으면 숫자가 튀고, 코인을 먹으면 필살기 게이지가 아래부터 차오르며,
/// 필살기가 준비되면 아이콘이 튀어나와 맥동하며 READY 표시.
/// </summary>
public class HudFeel : MonoBehaviour
{
    [Header("남은 적")]
    public RectTransform killCount;

    [Header("필살기")]
    public RectTransform energyIcon;
    public Image energyGlow;
    public TMP_Text readyLabel;
    [Tooltip("코인으로 차오르는 그림 (아래에서 위로 채워지는 Filled 이미지)")]
    public Image energyFill;
    [Tooltip("모은 코인 수 (READY가 아닐 때 그 자리에)")]
    public TMP_Text coinLabel;

    private PlayerSpecialEnergy energy;
    private bool ready;
    private Coroutine killPunch;
    private Coroutine iconPop;
    private float time;
    private float coinPunch;

    private void Start()
    {
        if (GameManager.instance != null) GameManager.instance.onEnemyKilled += OnEnemyKilled;

        energy = FindAnyObjectByType<PlayerSpecialEnergy>();
        if (energy != null)
        {
            energy.EnergyChanged += OnEnergyChanged;
            energy.CoinAdded += OnCoinAdded;
        }

        ready = energy != null && energy.hasEnergy;
        if (readyLabel != null) readyLabel.alpha = ready ? 1f : 0f;
        if (energyGlow != null) SetAlpha(energyGlow, 0f);
        if (energyFill != null) energyFill.fillAmount = 0f;
        if (coinLabel != null) coinLabel.alpha = 0f;
        ShowCoins();
    }

    private void OnDestroy()
    {
        if (GameManager.instance != null) GameManager.instance.onEnemyKilled -= OnEnemyKilled;
        if (energy != null)
        {
            energy.EnergyChanged -= OnEnergyChanged;
            energy.CoinAdded -= OnCoinAdded;
        }
    }

    private void OnEnemyKilled()
    {
        if (killCount == null) return;
        if (killPunch != null) StopCoroutine(killPunch);
        killPunch = StartCoroutine(Tween.Run(0.3f, t =>
            killCount.localScale = Vector3.one * Mathf.Lerp(1.45f, 1f, Ease.OutCubic(t))));
    }

    private void OnCoinAdded()
    {
        coinPunch = 1f;
        ShowCoins();
    }

    private void ShowCoins()
    {
        if (coinLabel != null && energy != null) coinLabel.SetText("COIN  {0} / {1}", energy.Coins, PlayerSpecialEnergy.CoinsNeeded);
    }

    private void OnEnergyChanged(bool hasEnergy)
    {
        ready = hasEnergy;
        ShowCoins();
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

        if (energyFill != null && energy != null)
        {
            // 쏘고 나면 바로 비고, 코인을 먹으면 부드럽게 차오름
            float target = ready ? 0f : energy.Charge;
            energyFill.fillAmount = target < energyFill.fillAmount ? target : Mathf.MoveTowards(energyFill.fillAmount, target, Time.unscaledDeltaTime * 0.9f);
        }
        if (coinLabel != null)
        {
            coinLabel.alpha = Mathf.MoveTowards(coinLabel.alpha, ready ? 0f : 1f, Time.unscaledDeltaTime * 4f);
            coinPunch = Mathf.MoveTowards(coinPunch, 0f, Time.unscaledDeltaTime * 6f);
            coinLabel.rectTransform.localScale = Vector3.one * (1f + 0.14f * coinPunch);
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
