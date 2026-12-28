using UnityEngine;

/// <summary>
/// 일정 시간마다 듀얼샷/번개(필살기)/하트 아이템 중 하나를 플레이 영역 안 랜덤 위치에 생성한다.
/// 하트는 난이도별 확률로 나오고, 하트가 이미 최대이거나 화면에 하트가 있으면 나오지 않는다.
/// </summary>
public class ItemSpawner2D : MonoBehaviour
{
    [Header("아이템")]
    public GameObject energyItemPrefab;
    public GameObject dualShotItemPrefab;
    public GameObject heartItemPrefab;

    [Header("생성 위치 (플레이 영역 비율)")]
    [Tooltip("가로 범위 (0~1)")]
    public Vector2 horizontalRange = new Vector2(0.12f, 0.88f);
    [Tooltip("세로 범위 (0~1). 플레이어가 닿기 쉬운 중간~아래쪽")]
    public Vector2 verticalRange = new Vector2(0.18f, 0.55f);

    [Header("생성 간격 (초)")]
    public float minSpawnTime = 5f;
    public float maxSpawnTime = 10f;

    private float spawnTimer;
    private PlayerHealth player;
    private GameObject activeHeart;

    private void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        SetNextSpawnTime();
    }

    private void Update()
    {
        if (GameFlow.InCutscene) return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        SpawnRandomItem();
        SetNextSpawnTime();
    }

    private void SetNextSpawnTime()
    {
        spawnTimer = Random.Range(minSpawnTime, maxSpawnTime) * Difficulty.Settings.itemInterval;
    }

    private void SpawnRandomItem()
    {
        bool heart = heartItemPrefab != null && activeHeart == null && player != null && player.CanGainHeart &&
                     Random.value < Difficulty.Settings.heartChance;
        GameObject item = heart ? heartItemPrefab : Random.value < 0.5f ? dualShotItemPrefab : energyItemPrefab;
        if (item == null) item = energyItemPrefab != null ? energyItemPrefab : dualShotItemPrefab;
        if (item == null) return;

        Vector2 position = Playfield.FromNormalized(
            Random.Range(horizontalRange.x, horizontalRange.y),
            Random.Range(verticalRange.x, verticalRange.y));
        GameObject spawned = Instantiate(item, position, Quaternion.identity);
        if (heart) activeHeart = spawned;
    }
}
