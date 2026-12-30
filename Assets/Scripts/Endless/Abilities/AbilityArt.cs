using System;
using UnityEngine;

/// <summary>무한 모드 능력의 그림 모음 (Resources/Abilities/AbilityArt). 배열은 AbilityId 순서</summary>
[CreateAssetMenu(menuName = "Space/Ability Art")]
public class AbilityArt : ScriptableObject
{
    [Header("카드")]
    [Tooltip("능력 28개, 이어서 즉시 효과 5개 (HEART, CHARGE, OVERLOAD, OVERCLOCK, BOUNTY)")]
    public Sprite[] icons;
    public Sprite[] descriptions;
    [Tooltip("진화한 보조 무기 12개")]
    public Sprite[] evolvedIcons, evolvedDescriptions;

    [Header("싸우는 그림")]
    [Tooltip("보조 무기의 탄 (AbilityId 순서 12개)과 진화한 모습")]
    public Sprite[] shots;
    public Sprite[] evolvedShots;
    [Tooltip("드론이 쏘는 탄과 진화한 탄")]
    public Sprite droneShot, evolvedDroneShot;
    public Sprite shard, bubble, ice;
    [Tooltip("탄이 느려지는 범위, 가만히 있을 때 뜨는 표시, 정예 적을 두르는 빛")]
    public Sprite slowField, idleSign, eliteAura;
    [Tooltip("위성 광선의 끝에서 번지는 빛")]
    public Sprite beamEnd, evolvedBeamEnd;
    public Material additive;

    private static AbilityArt instance;
    public static AbilityArt Instance => instance != null ? instance : instance = Resources.Load<AbilityArt>("Abilities/AbilityArt");

    /// <summary>즉시 효과 카드의 그림 자리 (능력들 다음)</summary>
    private static int Index(AbilityCard card) =>
        card.kind is AbilityCardKind.Level or AbilityCardKind.Evolve ? (int)card.id : Abilities.Count + (card.kind - AbilityCardKind.Heart);

    public Sprite Icon(AbilityCard card) => card.kind == AbilityCardKind.Evolve ? evolvedIcons[(int)card.id] : icons[Index(card)];
    public Sprite Description(AbilityCard card) => card.kind == AbilityCardKind.Evolve ? evolvedDescriptions[(int)card.id] : descriptions[Index(card)];

    /// <summary>지금 갖고 있는 모습의 아이콘</summary>
    public Sprite Icon(AbilityId id) => Abilities.IsEvolved(id) ? evolvedIcons[(int)id] : icons[(int)id];
    /// <summary>지금 갖고 있는 모습의 보조 무기 탄</summary>
    public Sprite Shot(AbilityId id) => (Abilities.IsEvolved(id) ? evolvedShots : shots)[(int)id];

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
