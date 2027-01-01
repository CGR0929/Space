using UnityEngine;

/// <summary>
/// 필살기 게이지: 코인을 먹을 때마다 조금씩 차고, 가득 차면 레이저를 한 번 쏠 수 있다.
/// 아주 드물게 나오는 번개 아이템은 한 번에 가득 채운다. 라운드마다 가득 찬 채로 시작한다.
/// 필살기는 하나만 가질 수 있어서, 가득 찬 동안 먹은 코인은 점수만 된다.
/// </summary>
public class PlayerSpecialEnergy : MonoBehaviour
{
    [Header("에너지 상태")]
    public bool hasEnergy = false;
    [Tooltip("라운드를 시작할 때 필살기를 가지고 있을지")]
    public bool readyAtStart = true;

    [Header("UI 연결")]
    public GameObject energyIconUI;

    /// <summary>지금 플레이 중인 기체의 게이지 (없으면 null)</summary>
    public static PlayerSpecialEnergy Current { get; private set; }

    /// <summary>에너지 보유 상태가 바뀔 때 호출</summary>
    public event System.Action<bool> EnergyChanged;
    /// <summary>코인이 게이지에 들어갈 때 호출</summary>
    public event System.Action CoinAdded;

    /// <summary>게이지에 모인 코인 수</summary>
    public int Coins { get; private set; }
    /// <summary>필살기 하나를 채우는 데 필요한 코인 수</summary>
    public static int CoinsNeeded => Mathf.Max(5, Mathf.RoundToInt(Difficulty.Settings.coinsForSpecial * Hangar.ChargeCost));
    /// <summary>게이지가 찬 정도 (0~1)</summary>
    public float Charge => hasEnergy ? 1f : Mathf.Clamp01(Coins / (float)CoinsNeeded);

    private PlayerShooting shooting;

    private void Awake() => shooting = GetComponent<PlayerShooting>();

    private void OnEnable() => Current = this;

    private void OnDisable()
    {
        if (Current == this) Current = null;
    }

    private void Start()
    {
        if (readyAtStart) GainEnergy();
        else SetEnergy(false);
    }

    /// <summary>코인을 하나 먹음. 다 모이면 필살기가 준비됨</summary>
    public void AddCoin()
    {
        if (hasEnergy) return;
        Coins++;
        CoinAdded?.Invoke();
        if (Coins < CoinsNeeded) return;

        GainEnergy();
        BGMManager.Instance?.PlaySFX(ProceduralSfx.PowerUp, 0.55f);
        Narrator.Say("special", cooldown: 25f);
    }

    /// <summary>게이지를 가득 채움</summary>
    public void GainEnergy()
    {
        if (shooting != null) shooting.EnableSpecialAttack();
        SetEnergy(true);
    }

    public void ConsumeEnergy() => SetEnergy(false);

    private void SetEnergy(bool value)
    {
        hasEnergy = value;
        Coins = 0;
        if (energyIconUI != null) energyIconUI.SetActive(value);
        EnergyChanged?.Invoke(value);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Current = null;
}
