using UnityEngine;

/// <summary>
/// 일정 시간마다 듀얼샷/번개(필살기) 아이템 중 하나를 랜덤 위치에 생성한다.
/// </summary>
public class ItemSpawner2D : MonoBehaviour
{
    [Header("아이템")]
    public GameObject energyItemPrefab;
    public GameObject dualShotItemPrefab;

    [Header("생성 위치 범위")]
    public float minX = -8f;
    public float maxX = 8f;
    public float minY = -4f;
    public float maxY = 4f;

    [Header("생성 간격 (초)")]
    public float minSpawnTime = 5f;
    public float maxSpawnTime = 10f;

    private float spawnTimer;

    private void Start()
    {
        SetNextSpawnTime();
    }

    private void Update()
    {
        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f) return;

        SpawnRandomItem();
        SetNextSpawnTime();
    }

    private void SetNextSpawnTime()
    {
        spawnTimer = Random.Range(minSpawnTime, maxSpawnTime);
    }

    private void SpawnRandomItem()
    {
        GameObject item = Random.value < 0.5f ? dualShotItemPrefab : energyItemPrefab;
        if (item == null) item = energyItemPrefab != null ? energyItemPrefab : dualShotItemPrefab;
        if (item == null) return;

        Vector2 position = new Vector2(Random.Range(minX, maxX), Random.Range(minY, maxY));
        Instantiate(item, position, Quaternion.identity);
    }
}
