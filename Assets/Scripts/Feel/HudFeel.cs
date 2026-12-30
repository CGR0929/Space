using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 양옆 패널 HUD 연출: 적을 잡으면 숫자가 튀고, 코인을 먹으면 필살기 게이지가 아래부터 차오르며,
/// 필살기가 준비되면 아이콘이 튀어나와 맥동하며 READY 표시. 맞은 직후 필살기로 하트를 지킬 수 있는 틈에는 아이콘이 크게 두근거린다.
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
    private float readyAlpha, glowAlpha, coinAlpha;
    private const float PulseSteps = 12f;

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
        // 투명도는 CanvasRenderer로 바꿈: 글자와 그림을 매 프레임 새로 만들지 않아 가벼움
        foreach (Graphic g in new Graphic[] { readyLabel, energyGlow, coinLabel })
            if (g != null) g.color = new Color(g.color.r, g.color.g, g.color.b, 1f);
        SetAlpha(readyLabel, readyAlpha = ready ? 1f : 0f);
        SetAlpha(energyGlow, glowAlpha = 0f);
        if (energyFill != null) energyFill.fillAmount = 0f;
        SetAlpha(coinLabel, coinAlpha = 0f);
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
        // 맥동은 1초에 12번만 바뀜: HUD는 글자·그림 하나만 바뀌어도 패널 전체를 다시 묶어 그리는데, 매 프레임 바뀌면 그 일을 매 프레임 함
        float beat = Mathf.Floor(time * PulseSteps) / PulseSteps;
        float slowPulse = Mathf.Sin(beat * 4f), fastPulse = Mathf.Sin(beat * 6f);
        bool urgent = ready && PlayerHealth.Current != null && PlayerHealth.Current.IsHitPending;

        if (energyGlow != null)
        {
            float target = ready ? 0.45f + 0.25f * slowPulse : 0f;
            glowAlpha = urgent ? 1f : Mathf.MoveTowards(glowAlpha, target, Time.unscaledDeltaTime * 6f);
            SetAlpha(energyGlow, glowAlpha);
            if (glowAlpha > 0f) SetScale(energyGlow.rectTransform, 1f + 0.08f * slowPulse);
        }

        if (readyLabel != null)
        {
            // READY와 COIN은 같은 자리라서, 앞의 글이 다 사라진 뒤에 나타남
            float target = ready && coinAlpha <= 0f ? 0.65f + 0.35f * fastPulse : 0f;
            readyAlpha = Mathf.MoveTowards(readyAlpha, target, Time.unscaledDeltaTime * 9f);
            SetAlpha(readyLabel, readyAlpha);
        }

        if (energyFill != null && energy != null)
        {
            // 쏘고 나면 바로 비고, 코인을 먹으면 부드럽게 차오름
            float target = ready ? 0f : energy.Charge;
            energyFill.fillAmount = target < energyFill.fillAmount ? target : Mathf.MoveTowards(energyFill.fillAmount, target, Time.unscaledDeltaTime * 0.9f);
        }
        if (coinLabel != null)
        {
            coinAlpha = Mathf.MoveTowards(coinAlpha, ready || readyAlpha > 0f ? 0f : 1f, Time.unscaledDeltaTime * 6f);
            SetAlpha(coinLabel, coinAlpha);
            if (coinPunch > 0f)
            {
                coinPunch = Mathf.MoveTowards(coinPunch, 0f, Time.unscaledDeltaTime * 6f);
                coinLabel.rectTransform.localScale = Vector3.one * (1f + 0.14f * coinPunch);
            }
        }

        if (ready && energyIcon != null && iconPop == null)
            SetScale(energyIcon, urgent ? 1.3f + 0.1f * Mathf.Sin(time * 45f) : 1f + 0.05f * slowPulse);
    }

    private void LateUpdate()
    {
        // 튀어나오는 연출이 끝났으면 맥동으로 넘어감
        if (iconPop != null && energyIcon != null && Mathf.Abs(energyIcon.localScale.x - 1f) < 0.001f)
            iconPop = null;
    }

    private static void SetScale(RectTransform t, float scale)
    {
        if (t.localScale.x != scale) t.localScale = Vector3.one * scale;
    }

    private static void SetAlpha(Graphic g, float a)
    {
        if (g == null) return;
        CanvasRenderer r = g.canvasRenderer;
        if (r.GetAlpha() != a) r.SetAlpha(a);
    }
}
