using UnityEngine;

/// <summary>
/// 플레이 영역 위쪽 바깥에서 적을 주기적으로 소환한다 (정해진 수만큼).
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

    [Header("위치")]
    [Tooltip("플레이 영역 위쪽 경계에서 얼마나 위에서 나타날지")]
    public float spawnAbove = 1.2f;
    [Tooltip("좌우 가장자리 여유")]
    public float edgePadding = 0.8f;
    [Tooltip("직전 소환 위치와 최소한 떨어뜨릴 거리")]
    public float minSpacing = 1.8f;

    private float timer;
    private int spawnedCount;
    private float lastX = float.NaN;

    public int SpawnedCount => spawnedCount;

    private void Start()
    {
        spawnInterval *= Difficulty.Settings.spawnInterval;
        timer = spawnInterval;
    }

    private void Update()
    {
        if (enemyPrefabs == null || enemyPrefabs.Length == 0 || spawnedCount >= maxSpawnCount) return;
        if (GameFlow.InCutscene) return;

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

        float x = PickX();
        Vector3 position = new Vector3(x, Playfield.Top + spawnAbove, 0f);
        Instantiate(prefab, position, prefab.transform.rotation);
        spawnedCount++;
        lastX = x;
    }

    private float PickX()
    {
        float minX = Playfield.Left + edgePadding;
        float maxX = Playfield.Right - edgePadding;
        float x = Random.Range(minX, maxX);

        // 직전 적과 겹치지 않게 몇 번 다시 뽑아 봄
        for (int i = 0; i < 4 && !float.IsNaN(lastX) && Mathf.Abs(x - lastX) < minSpacing; i++)
            x = Random.Range(minX, maxX);
        return x;
    }
}
