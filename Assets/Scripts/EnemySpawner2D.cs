using UnityEngine;

/// <summary>
/// 화면 밖에서 적을 주기적으로 소환한다 (정해진 수만큼).
/// </summary>
public class EnemySpawner2D : MonoBehaviour
{
    [Header("소환 설정")]
    [Tooltip("소환할 적 프리팹 (이 중 하나가 랜덤 선택됨)")]
    public GameObject[] enemyPrefabs;
    [Tooltip("소환 간격 (초)")]
    public float spawnInterval = 2f;
    [Tooltip("이 스포너가 소환할 총 적의 수")]
    public int maxSpawnCount = 10;

    [Header("위치 범위")]
    public float minY = -4f;
    public float maxY = 4f;
    [Tooltip("적이 소환될 X 좌표 (화면 밖 오른쪽)")]
    public float spawnX = 10f;

    private float timer;
    private int spawnedCount;

    public int SpawnedCount => spawnedCount;

    private void Start()
    {
        timer = spawnInterval;
    }

    private void Update()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0 || spawnedCount >= maxSpawnCount) return;

        timer -= Time.deltaTime;
        if (timer <= 0f)
        {
            SpawnEnemy();
            timer = spawnInterval;
        }
    }

    private void SpawnEnemy()
    {
        GameObject prefab = enemyPrefabs[Random.Range(0, enemyPrefabs.Length)];
        if (prefab == null) return;

        Vector2 position = new Vector2(spawnX, Random.Range(minY, maxY));
        Instantiate(prefab, position, prefab.transform.rotation);
        spawnedCount++;
    }
}
