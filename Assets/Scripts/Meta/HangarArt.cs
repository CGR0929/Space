using UnityEngine;

/// <summary>격납고와 기체의 그림 모음 (Resources/Hangar/HangarArt)</summary>
[CreateAssetMenu(menuName = "Space/Hangar Art")]
public class HangarArt : ScriptableObject
{
    [Tooltip("싸울 때의 기체 그림 (ShipId 순서)")]
    public Sprite[] ships;
    [Tooltip("강화 그림 (UpgradeId 순서)")]
    public Sprite[] upgrades;
    [Tooltip("메달: 잠김, 동, 은, 금")]
    public Sprite[] medals;
    public Sprite credit;
    [Tooltip("가디언의 방어막")]
    public Sprite barrier;

    private static HangarArt instance;
    public static HangarArt Instance => instance != null ? instance : instance = Resources.Load<HangarArt>("Hangar/HangarArt");

    public Sprite Ship(ShipId id) => ships != null && (int)id < ships.Length ? ships[(int)id] : null;
    public Sprite Medal(int index) => medals[Medals.IsUnlocked(index) ? 1 + Medals.Get(index).Tier : 0];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
