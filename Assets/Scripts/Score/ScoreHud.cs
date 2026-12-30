using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 게임 중 점수 표시: 오른쪽 패널의 점수·최고 점수(숫자가 굴러 올라감)와 플레이 화면 위의 콤보.
/// </summary>
public class ScoreHud : MonoBehaviour
{
    [Header("점수 (오른쪽 패널)")]
    public TMP_Text scoreText;
    public TMP_Text bestText;
    public Color bestColor = new Color(0.62f, 0.74f, 0.9f);
    public Color recordColor = new Color(1f, 0.83f, 0.35f);

    [Header("콤보 (플레이 화면 위)")]
    public CanvasGroup comboGroup;
    public TMP_Text comboText;
    public TMP_Text multiplierText;
    [Tooltip("콤보가 끊기기까지 남은 시간 막대")]
    public Image comboTimer;
    [Tooltip("이 콤보부터 표시")]
    public int showFrom = 3;
    [Tooltip("배율(×1~×4)에 따른 색")]
    public Color[] multiplierColors =
    {
        new Color(0.85f, 0.92f, 1f), new Color(1f, 0.85f, 0.35f), new Color(1f, 0.6f, 0.15f), new Color(1f, 0.35f, 0.25f),
    };

    private float shown;
    private float comboScale = 1f;
    private float multiplierScale = 1f;
    private float scoreScale = 1f;

    // 글자를 새로 만드는 일은 무거워서, 값이 바뀌었을 때만 그리고 숫자가 구를 때도 1초에 15번까지만 바꿈
    private const float WriteInterval = 0.066f;
    private int writtenScore = -1, writtenBest = -1;
    private bool writtenRecord;
    private float nextWrite;

    private void OnEnable()
    {
        ScoreKeeper.Changed += OnScoreChanged;
        ScoreKeeper.ComboChanged += OnComboChanged;
    }

    private void OnDisable()
    {
        ScoreKeeper.Changed -= OnScoreChanged;
        ScoreKeeper.ComboChanged -= OnComboChanged;
    }

    private void Start()
    {
        shown = ScoreKeeper.Score;
        comboGroup.alpha = 0f;
        WriteScore();
        WriteCombo();
    }

    private void OnScoreChanged()
    {
        if (ScoreKeeper.Score > shown) scoreScale = 1.12f;
        else shown = ScoreKeeper.Score;
    }

    private void OnComboChanged(int previous, int current)
    {
        // 끊길 때는 마지막 숫자를 남긴 채 사라지게
        if (current == 0) return;
        comboScale = 1.35f;
        if (ScoreKeeper.MultiplierFor(current) > ScoreKeeper.MultiplierFor(previous))
        {
            multiplierScale = 2f;
            BGMManager.Instance?.PlaySFX(ProceduralSfx.ComboUp, 0.4f);
        }
        WriteCombo();
    }

    private void WriteCombo()
    {
        int m = ScoreKeeper.Multiplier;
        Color color = multiplierColors[Mathf.Clamp(m - 1, 0, multiplierColors.Length - 1)];
        comboText.SetText("{0} COMBO", ScoreKeeper.Combo);
        multiplierText.SetText("x{0}", m);
        multiplierText.color = color;
        comboTimer.color = color;
    }

    private void WriteScore()
    {
        int score = Mathf.RoundToInt(shown), best = Mathf.Max(ScoreKeeper.Best, score);
        bool record = ScoreKeeper.IsNewRecord;
        if (score != writtenScore) scoreText.SetText("{0}", score);
        if (best != writtenBest) bestText.SetText("BEST  {0}", best);
        if (record != writtenRecord || writtenBest < 0) bestText.color = record ? recordColor : bestColor;
        writtenScore = score;
        writtenBest = best;
        writtenRecord = record;
        nextWrite = Time.unscaledTime + WriteInterval;
    }

    /// <summary>1로 부드럽게 돌아가는 크기. 다 돌아가면 더는 건드리지 않음</summary>
    private static void Settle(ref float scale, float k, RectTransform target)
    {
        if (scale == 1f) return;
        scale = Mathf.Lerp(scale, 1f, k);
        if (Mathf.Abs(scale - 1f) < 0.004f) scale = 1f;
        // 2% 단위로만 바꿈: 조금만 달라져도 HUD 전체를 다시 묶어 그리기 때문
        float stepped = Mathf.Round(scale * 50f) / 50f;
        if (target.localScale.x != stepped) target.localScale = Vector3.one * stepped;
    }

    private void Update()
    {
        if (!GameFlow.InCutscene) ScoreKeeper.Tick(Time.deltaTime);
        PlayTime.Tick(Time.deltaTime);

        float dt = Time.unscaledDeltaTime;
        if (!Mathf.Approximately(shown, ScoreKeeper.Score))
        {
            // 차이가 클수록 빨리 굴러 올라감
            float gap = Mathf.Abs(ScoreKeeper.Score - shown);
            shown = Mathf.MoveTowards(shown, ScoreKeeper.Score, Mathf.Max(200f, gap * 6f) * dt);
            if (shown == ScoreKeeper.Score || Time.unscaledTime >= nextWrite) WriteScore();
        }

        bool visible = ScoreKeeper.Combo >= showFrom;
        float alpha = Mathf.MoveTowards(comboGroup.alpha, visible ? 1f : 0f, dt * (visible ? 8f : 4f));
        if (alpha != comboGroup.alpha) comboGroup.alpha = alpha;
        if (alpha > 0f) comboTimer.fillAmount = Mathf.Round(ScoreKeeper.ComboRatio * 85f) / 85f;   // 막대가 2칸씩 줄어듦

        float settle = 1f - Mathf.Exp(-12f * dt);
        Settle(ref comboScale, settle, comboText.rectTransform);
        Settle(ref multiplierScale, settle, multiplierText.rectTransform);
        Settle(ref scoreScale, settle, scoreText.rectTransform);
    }
}
