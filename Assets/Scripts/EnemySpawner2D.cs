using UnityEngine;

/// <summary>한 무리의 적: 무엇을 몇 대, 어떤 간격으로</summary>
[System.Serializable]
public class EnemyWave
{
    public GameObject prefab;
    [Min(1)] public int count = 3;
    [Tooltip("한 대씩 나오는 간격 (초). 편대형은 줄지어 한꺼번에 나온다")]
    public float interval = 1.7f;
    [Tooltip("앞 무리가 다 나온 뒤 기다리는 시간 (초). 화면이 비면 더 빨리 나온다")]
    public float delay = 2.5f;
    [Tooltip("화면의 적을 모두 잡은 뒤에 나옴 (중간 보스)")]
    public bool waitClear;
    /// <summary>체력 배율 (무한 모드에서 다시 나오는 중간 보스)</summary>
    [System.NonSerialized] public float toughness = 1f;
    /// <summary>앞에서부터 이만큼은 정예로 나옴 (무한 모드)</summary>
    [System.NonSerialized] public int elites;
}

/// <summary>
/// 플레이 영역 위쪽 바깥에서 적을 무리(웨이브) 순서대로 소환한다.
/// 일반 스테이지에서는 모든 무리를 처치해야 라운드가 끝난다 (적 수는 GameManager가 TotalCount로 읽음).
/// </summary>
public class EnemySpawner2D : MonoBehaviour
{
    [Header("웨이브")]
    public EnemyWave[] waves;
    [Tooltip("화면에 이만큼 살아 있으면 다음 적을 기다림")]
    public int maxAlive = 6;

    [Header("위치")]
    [Tooltip("플레이 영역 위쪽 경계에서 얼마나 위에서 나타날지")]
    public float spawnAbove = 1.2f;
    [Tooltip("좌우 가장자리 여유")]
    public float edgePadding = 0.8f;
    [Tooltip("직전 소환 위치와 최소한 떨어뜨릴 거리")]
    public float minSpacing = 1.8f;

    private float timer;
    private int waveIndex;
    private int spawnedInWave;
    private float lastX = float.NaN;
    private float swarmSide = 1f;

    public int SpawnedCount { get; private set; }

    /// <summary>모든 웨이브의 적 수</summary>
    public int TotalCount
    {
        get
        {
            int n = 0;
            if (waves != null)
                foreach (EnemyWave wave in waves) n += wave.count;
            return n;
        }
    }

    /// <summary>적힌 무리가 모두 나왔는지</summary>
    public bool Finished => waves == null || waveIndex >= waves.Length;

    /// <summary>새 무리들을 처음부터 내보냄 (무한 모드의 웨이브)</summary>
    public void Play(EnemyWave[] next, int alive)
    {
        waves = next;
        maxAlive = alive;
        waveIndex = spawnedInWave = 0;
        timer = next.Length > 0 ? next[0].delay : 0f;
    }

    private void Start()
    {
        if (waves != null && waves.Length > 0) timer = waves[0].delay;
        swarmSide = Random.value < 0.5f ? -1f : 1f;
        if (waves == null) return;
        foreach (EnemyWave wave in waves) Prewarm(wave.prefab);
    }

    /// <summary>그 적이 쏠 탄과 폭발을 미리 만들어 둠 (첫 사격 때 멈칫하지 않게)</summary>
    public static void Prewarm(GameObject enemy)
    {
        if (enemy == null || !enemy.TryGetComponent(out Enemy e)) return;
        Pool.Prewarm(e.bulletPrefab, 12);
        Pool.Prewarm(e.explosionEffect, 2);
    }

    private void Update()
    {
        if (waves == null || waveIndex >= waves.Length || GameFlow.InCutscene || ControlGuide.IsShowing) return;

        // 화면이 비었으면 다음 무리를 앞당김
        bool waiting = spawnedInWave == 0 && Enemy.AliveCount == 0;
        timer -= Time.deltaTime * (waiting ? 1.8f : 1f);
        if (timer > 0f || Enemy.AliveCount >= maxAlive) return;

        EnemyWave wave = waves[waveIndex];
        if (wave.waitClear && spawnedInWave == 0 && Enemy.AliveCount > 0) return;
        if (wave.prefab != null && wave.prefab.TryGetComponent(out SwarmEnemy _)) SpawnSwarm(wave);
        else SpawnOne(wave);

        if (spawnedInWave < wave.count)
        {
            timer = wave.interval * Difficulty.Settings.spawnInterval;
            return;
        }
        waveIndex++;
        spawnedInWave = 0;
        if (waveIndex < waves.Length) timer = waves[waveIndex].delay * Difficulty.Settings.spawnInterval;
    }

    private void SpawnOne(EnemyWave wave)
    {
        bool elite = spawnedInWave < wave.elites;
        spawnedInWave++;
        SpawnedCount++;
        if (wave.prefab == null) return;

        lastX = PickX();
        GameObject go = Instantiate(wave.prefab, new Vector3(lastX, Playfield.Top + spawnAbove, 0f), wave.prefab.transform.rotation);
        if (wave.toughness != 1f && go.TryGetComponent(out Enemy enemy))
        {
            enemy.maxHealth = Mathf.RoundToInt(enemy.maxHealth * wave.toughness);
            enemy.scoreValue = Mathf.RoundToInt(enemy.scoreValue * Mathf.Max(1f, wave.toughness) / 100f) * 100;
        }
        if (elite) go.GetComponent<Enemy>().Promote();
    }

    /// <summary>편대: 같은 길을 시간차로 따라오도록 한 번에 만들고, 다음 편대는 반대쪽으로 휘게</summary>
    private void SpawnSwarm(EnemyWave wave)
    {
        float center = Playfield.Bounds.center.x + Random.Range(-0.7f, 0.7f);
        for (int i = 0; i < wave.count; i++)
        {
            GameObject go = Instantiate(wave.prefab, new Vector3(center, Playfield.Top + spawnAbove, 0f), wave.prefab.transform.rotation);
            SwarmEnemy swarm = go.GetComponent<SwarmEnemy>();
            swarm.Join(i, swarmSide, center);
            if (i < wave.elites) swarm.Promote();
        }
        swarmSide = -swarmSide;
        spawnedInWave += wave.count;
        SpawnedCount += wave.count;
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
