#if PERF_PROBE
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.LowLevel;
using UnityEngine.SceneManagement;
using Debug = UnityEngine.Debug;

/// <summary>
/// 성능 재기 (PERF_PROBE=1 로 만든 빌드에만 들어감. 올리는 빌드에는 없음).
/// 무한 모드를 혼자 돌리며 가벼운 상황 → 보조 무기를 가득 든 상황 → 보스 웨이브에서
/// 프레임 시간, 한 프레임에 쓴 CPU 시간(어느 단계인지), 새로 잡은 메모리, 그리기 횟수를 콘솔에 적는다.
/// </summary>
public class PerfProbe : MonoBehaviour
{
    private static double[] spent;
    private static string[] names;
    private static long began;
    private static readonly double ToMs = 1000.0 / Stopwatch.Frequency;

    private readonly List<float> frames = new List<float>(4096);
    private ProfilerRecorder allocated, batches, setPass;
    private long allocatedSum;
    private int gcBefore, bulletsMost, enemiesMost;
    private float batchSum, setPassSum;
    private bool recording, steer;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        DontDestroyOnLoad(new GameObject("PerfProbe", typeof(PerfProbe)));
    }

    private void Awake()
    {
        PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
        var all = new List<string>();
        PlayerLoopSystem[] phases = loop.subSystemList;
        for (int i = 0; i < phases.Length; i++)
        {
            PlayerLoopSystem[] subs = phases[i].subSystemList;
            if (subs == null) continue;
            var wrapped = new List<PlayerLoopSystem>(subs.Length * 3);
            foreach (PlayerLoopSystem sub in subs)
            {
                int id = all.Count;
                all.Add(phases[i].type.Name + "." + sub.type.Name);
                wrapped.Add(new PlayerLoopSystem { type = typeof(PerfProbe), updateDelegate = () => began = Stopwatch.GetTimestamp() });
                wrapped.Add(sub);
                wrapped.Add(new PlayerLoopSystem { type = typeof(PerfProbe), updateDelegate = () => spent[id] += (Stopwatch.GetTimestamp() - began) * ToMs });
            }
            phases[i].subSystemList = wrapped.ToArray();
        }
        names = all.ToArray();
        spent = new double[names.Length];
        loop.subSystemList = phases;
        PlayerLoop.SetPlayerLoop(loop);

        allocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
        setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
    }

    private IEnumerator Start()
    {
        yield return new WaitForSecondsRealtime(2f);
        yield return Measure("menu", 3f);

        GameManager.isRetry = false;
        ScreenFader.LoadScene(Endless.Begin());
        Debug.Log("[PERF] waiting");   // 처음 뜨는 조작 안내는 바깥에서 화면을 눌러 넘김
        PlayerHealth player = null;
        while (player == null || RoundIntroManager.IsPlaying || Time.timeScale < 0.5f || SceneManager.GetActiveScene().name != Endless.SceneName)
        {
            player = FindAnyObjectByType<PlayerHealth>();
            yield return null;
        }
        Debug.Log("[PERF] playing");
        steer = true;
        yield return Measure("early", 10f);

        yield return Heavy("weaponsA", 14f, AbilityId.Drone, AbilityId.Saw, AbilityId.Boomerang, AbilityId.Orbit);
        yield return Heavy("weaponsB", 14f, AbilityId.Rocket, AbilityId.Meteor, AbilityId.Mine, AbilityId.Flak);
        yield return Heavy("weaponsC", 14f, AbilityId.Thunder, AbilityId.Beam, AbilityId.Frost, AbilityId.Hole);

        // 보스 웨이브
        Endless.SetWave(24);
        for (float t = 0f; Endless.Wave < 25 && t < 30f; t += 0.5f)
        {
            foreach (Enemy e in new List<Enemy>(Enemy.All)) if (e.IsAlive) e.TakeDamage(99999);
            yield return new WaitForSeconds(0.5f);
        }
        yield return new WaitForSeconds(3f);
        yield return Measure("boss", 16f);
        Debug.Log("[PERF] done");
    }

    private IEnumerator Heavy(string label, float seconds, params AbilityId[] weapons)
    {
        PlayerShooting gun = FindAnyObjectByType<PlayerShooting>();
        Abilities.BeginRun();
        Abilities.SetGun(gun.Weapon);
        Arsenal old = FindAnyObjectByType<Arsenal>();
        GameObject ship = old != null ? old.gameObject : gun.gameObject;
        if (old != null) Destroy(old);
        yield return null;
        ship.AddComponent<Arsenal>();
        foreach (AbilityId id in weapons)
        {
            Abilities.Apply(new AbilityCard(AbilityCardKind.Level, id, 5));
            Abilities.Apply(new AbilityCard(AbilityCardKind.Evolve, id, 1));
        }
        foreach (AbilityId id in new[] { AbilityId.Multi, AbilityId.Split, AbilityId.Pierce, AbilityId.Chain, AbilityId.Rapid, AbilityId.Crit })
            Abilities.Apply(new AbilityCard(AbilityCardKind.Level, id, 5));
        Endless.SetWave(21);
        yield return new WaitForSeconds(2f);
        yield return Measure(label, seconds);
    }

    private IEnumerator Measure(string label, float seconds)
    {
        frames.Clear();
        System.Array.Clear(spent, 0, spent.Length);
        allocatedSum = 0;
        batchSum = setPassSum = 0f;
        bulletsMost = enemiesMost = 0;
        gcBefore = System.GC.CollectionCount(0);
        recording = true;
        yield return new WaitForSecondsRealtime(seconds);
        recording = false;
        Report(label);
    }

    private void Update()
    {
        // 카드가 뜨면 바로 고르고, 맞지 않게 해서 끝까지 감
        if (AbilitySelect.Current != null && AbilitySelect.Current.CanPick) AbilitySelect.Current.Pick(0);
        if (WeaponSelect.Current != null && WeaponSelect.Current.CanPick) WeaponSelect.Current.Pick(0);
        if (!steer) return;
        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) player.Protect(5f);
        if (Abilities.Pending == 0) Abilities.AddXp(-1e6f);

        if (!recording) return;
        frames.Add(Time.unscaledDeltaTime * 1000f);
        allocatedSum += allocated.LastValue;
        batchSum += batches.LastValue;
        setPassSum += setPass.LastValue;
        bulletsMost = Mathf.Max(bulletsMost, EnemyBulletController2D.ActiveCount);
        enemiesMost = Mathf.Max(enemiesMost, Enemy.AliveCount);
    }

    private void LateUpdate()
    {
        if (!steer || Time.timeScale < 0.5f) return;
        PlayerController ship = FindAnyObjectByType<PlayerController>();
        if (ship == null || ship.Locked) return;
        Vector3 p = ship.transform.position;
        p.x = Mathf.Sin(Time.time * 1.3f) * 2.2f;
        ship.transform.position = p;
    }

    private void Report(string label)
    {
        int n = frames.Count;
        if (n == 0) { Debug.Log($"[PERF] {{\"phase\":\"{label}\",\"frames\":0}}"); return; }
        var sorted = new List<float>(frames);
        sorted.Sort();
        float sum = 0f;
        int over20 = 0, over34 = 0, over50 = 0;
        foreach (float f in frames)
        {
            sum += f;
            if (f > 20f) over20++;
            if (f > 34f) over34++;
            if (f > 50f) over50++;
        }
        double cpu = 0;
        var order = new List<int>();
        for (int i = 0; i < spent.Length; i++) { cpu += spent[i]; order.Add(i); }
        order.Sort((a, b) => spent[b].CompareTo(spent[a]));

        CultureInfo c = CultureInfo.InvariantCulture;
        var s = new StringBuilder("[PERF] {");
        s.Append($"\"phase\":\"{label}\",\"frames\":{n},");
        s.Append(string.Format(c, "\"avg\":{0:F1},\"p50\":{1:F1},\"p95\":{2:F1},\"p99\":{3:F1},\"worst\":{4:F1},", sum / n, sorted[n / 2], sorted[(int)(n * 0.95f)], sorted[(int)(n * 0.99f)], sorted[n - 1]));
        s.Append($"\"over20\":{over20},\"over34\":{over34},\"over50\":{over50},");
        s.Append(string.Format(c, "\"cpu\":{0:F2},\"allocKB\":{1:F1},\"gc\":{2},\"batches\":{3:F0},\"setPass\":{4:F0},", cpu / n, allocatedSum / 1024f / n, System.GC.CollectionCount(0) - gcBefore, batchSum / n, setPassSum / n));
        s.Append($"\"bullets\":{bulletsMost},\"enemies\":{enemiesMost},\"wave\":{Endless.Wave},\"top\":{{");
        for (int k = 0; k < 9 && k < order.Count; k++)
            s.Append(string.Format(c, "{0}\"{1}\":{2:F2}", k > 0 ? "," : "", names[order[k]], spent[order[k]] / n));
        s.Append("}}");
        Debug.Log(s.ToString());
    }
}
#endif
