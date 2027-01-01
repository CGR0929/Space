using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// 일정 시간마다 총 강화/번개(필살기)/하트 아이템 중 하나를 화면 위쪽에서 떨어뜨린다.
///   하트   : 하트를 잃었을 때만 (화면에 이미 하트가 있으면 나오지 않음)
///   번개   : 아주 드물게 (필살기는 코인을 모아 채우는 것이 기본). 필살기를 이미 가지고 있으면 나오지 않음
///   총 강화: 하트를 잃을 때마다 한 단계씩 풀리므로 그때 되찾는 용도. 1단계일 때 더 자주, 이미 최대 단계면 드물게 (점수용)
/// </summary>
public class ItemSpawner2D : MonoBehaviour
{
    [Header("아이템")]
    public GameObject energyItemPrefab;
    [FormerlySerializedAs("dualShotItemPrefab")] public GameObject weaponItemPrefab;
    public GameObject heartItemPrefab;

    [Header("생성 위치 (플레이 영역 비율)")]
    [Tooltip("가로 범위 (0~1)")]
    public Vector2 horizontalRange = new Vector2(0.12f, 0.88f);
    [Tooltip("세로 범위 (0~1). 여기서 나타나 천천히 떨어짐")]
    public Vector2 verticalRange = new Vector2(0.62f, 0.82f);

    [Header("나올 확률")]
    [Range(0f, 1f)] public float weaponChance = 0.4f;
    [Tooltip("총이 1단계일 때 (맞아서 약해졌을 때 빨리 회복하도록)")]
    [Range(0f, 1f)] public float lowWeaponChance = 0.6f;
    [Tooltip("총 강화가 이미 최대 단계일 때")]
    [Range(0f, 1f)] public float maxedWeaponChance = 0.12f;
    [Range(0f, 1f)] public float energyChance = 0.04f;
    [Tooltip("필살기를 이미 가지고 있을 때")]
    [Range(0f, 1f)] public float heldEnergyChance = 0f;

    [Header("생성 간격 (초)")]
    public float minSpawnTime = 4f;
    public float maxSpawnTime = 7f;

    private float spawnTimer;
    private PlayerHealth player;
    private PlayerShooting shooting;
    private GameObject activeHeart;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) shooting = player.GetComponent<PlayerShooting>();
        SetNextSpawnTime();

        GameObject line = Resources.Load<GameObject>("FX/ItemLine");
        if (line != null) Instantiate(line);
    }

    private void Update()
    {
        if (GameFlow.InCutscene || GameManager.IsStageCleared || BossGameManager.IsBossDefeated) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        Spawn(PickItem());
        SetNextSpawnTime();
    }

    private void SetNextSpawnTime()
    {
        spawnTimer = Random.Range(minSpawnTime, maxSpawnTime) * Difficulty.Settings.itemInterval / Hangar.Supply;
    }

    /// <summary>이번에 내보낼 아이템 (필요한 것이 없으면 null)</summary>
    public GameObject PickItem()
    {
        if (heartItemPrefab != null && activeHeart == null && player != null && player.CanGainHeart &&
            Random.value < Difficulty.Settings.heartChance * Hangar.Supply)
            return heartItemPrefab;

        int level = shooting != null ? shooting.WeaponLevel : 1;
        bool held = shooting != null && shooting.IsSpecialReady;
        float weapon = level >= PlayerShooting.MaxWeaponLevel ? maxedWeaponChance : level <= 1 ? lowWeaponChance : weaponChance;
        float energy = held ? heldEnergyChance : energyChance;

        float roll = Random.value;
        if (roll < weapon) return weaponItemPrefab;
        return roll < weapon + energy ? energyItemPrefab : null;
    }

    private void Spawn(GameObject item)
    {
        if (item == null) return;
        Vector2 position = Playfield.FromNormalized(
            Random.Range(horizontalRange.x, horizontalRange.y),
            Random.Range(verticalRange.x, verticalRange.y));

        GameObject spawned = Instantiate(item, position, Quaternion.identity);
        if (item == heartItemPrefab) activeHeart = spawned;
    }
}
