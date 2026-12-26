using UnityEngine;

/// <summary>
/// 필살기 에너지: 번개 아이템을 먹으면 에너지 아이콘이 켜지고, 레이저를 쏘면 꺼진다.
/// </summary>
public class PlayerSpecialEnergy : MonoBehaviour
{
    [Header("에너지 상태")]
    public bool hasEnergy = false;

    [Header("UI 연결")]
    public GameObject energyIconUI;

    /// <summary>에너지 보유 상태가 바뀔 때 호출</summary>
    public event System.Action<bool> EnergyChanged;

    private void Start()
    {
        SetEnergy(false);
    }

    public void GainEnergy() => SetEnergy(true);

    public void ConsumeEnergy() => SetEnergy(false);

    private void SetEnergy(bool value)
    {
        hasEnergy = value;
        if (energyIconUI != null) energyIconUI.SetActive(value);
        EnergyChanged?.Invoke(value);
    }
}
