using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>
/// 배치 모드 자동 플레이 테스트.
///   Unity.exe -batchmode -projectPath . -executeMethod PlayTests.All -logFile log.txt
/// 결과는 로그의 [TEST] 줄과 종료 코드(0 = 통과)로 확인한다.
/// TEST_CAPTURE_DIR 환경 변수를 주면 주요 장면을 PNG로 저장한다.
/// </summary>
[InitializeOnLoad]
public static class PlayTests
{
    const string KeyQueue = "PlayTests.Queue";
    const string KeyFailed = "PlayTests.Failed";

    class Step
    {
        public string name;
        public float timeout;
        public Func<bool> tick;   // true를 반환하면 다음 단계로
        public Action enter;
    }

    static List<Step> steps;
    static int index;
    static double stepStart;
    static string scenario;
    static int errorCount;
    static readonly List<string> errors = new List<string>();
    static Keyboard keyboard;
    static readonly List<(Key key, int releaseFrame)> pendingReleases = new List<(Key, int)>();
    static readonly Dictionary<string, object> vars = new Dictionary<string, object>();

    static PlayTests()
    {
        if (!string.IsNullOrEmpty(SessionState.GetString(KeyQueue, "")))
            EditorApplication.update += Tick;
    }

    // ───────────── 진입점 ─────────────
    public static void All() => Begin("Menu,Stage1,Boss");
    public static void Menu() => Begin("Menu");
    public static void Stage1() => Begin("Stage1");
    public static void Boss() => Begin("Boss");

    static void Begin(string queue)
    {
        SessionState.SetString(KeyQueue, queue);
        SessionState.SetBool(KeyFailed, false);
        StartNextScenario();
    }

    static void StartNextScenario()
    {
        string queue = SessionState.GetString(KeyQueue, "");
        if (string.IsNullOrEmpty(queue))
        {
            bool failed = SessionState.GetBool(KeyFailed, false);
            Debug.Log(failed ? "[TEST] ALL DONE: FAILED" : "[TEST] ALL DONE: PASSED");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(failed ? 1 : 0);
            return;
        }

        string next = queue.Split(',')[0];
        string scenePath = next switch
        {
            "Menu" => "Assets/Scenes/MainMenu.unity",
            "Boss" => "Assets/Scenes/BossStage.unity",
            _ => "Assets/Scenes/Stage1.unity",
        };
        EditorSceneManager.OpenScene(scenePath);
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        EditorApplication.isPlaying = true;
    }

    static void FinishScenario(bool ok, string message)
    {
        Debug.Log($"[TEST] {(ok ? "PASS" : "FAIL")} {scenario}: {message}");
        if (!ok) SessionState.SetBool(KeyFailed, true);

        string queue = SessionState.GetString(KeyQueue, "");
        int comma = queue.IndexOf(',');
        SessionState.SetString(KeyQueue, comma < 0 ? "" : queue.Substring(comma + 1));

        steps = null;
        Application.logMessageReceived -= OnLog;
        if (keyboard != null) { InputSystem.RemoveDevice(keyboard); keyboard = null; }
        EditorApplication.isPlaying = false;
        EditorApplication.delayCall += WaitForEditModeThenContinue;
    }

    static void WaitForEditModeThenContinue()
    {
        if (EditorApplication.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorApplication.delayCall += WaitForEditModeThenContinue;
            return;
        }
        StartNextScenario();
    }

    static void Log(string m) => Debug.Log($"[TEST] {scenario} | {m}");

    static void OnLog(string condition, string stackTrace, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        if (stackTrace.Contains("UnityEditor.Search") || condition.Contains("[TEST]")) return;
        errorCount++;
        if (errors.Count < 5) errors.Add(condition);
    }

    // ───────────── 메인 루프 ─────────────
    static void Tick()
    {
        if (!EditorApplication.isPlaying) return;

        if (steps == null)
        {
            string queue = SessionState.GetString(KeyQueue, "");
            if (string.IsNullOrEmpty(queue)) return;
            scenario = queue.Split(',')[0];
            steps = Build(scenario);
            index = 0;
            errorCount = 0;
            errors.Clear();
            vars.Clear();
            pendingReleases.Clear();
            Application.logMessageReceived += OnLog;
            SetupInput();
            EnterStep();
        }

        ProcessKeyReleases();

        Step step = steps[index];
        double elapsed = EditorApplication.timeSinceStartup - stepStart;
        bool done;
        try { done = step.tick(); }
        catch (Exception e) { FinishScenario(false, $"step '{step.name}' threw {e.GetType().Name}: {e.Message}"); return; }

        if (done)
        {
            Log($"ok: {step.name} ({elapsed:F1}s)");
            index++;
            if (index >= steps.Count)
            {
                if (errorCount > 0) FinishScenario(false, $"{errorCount} error log(s): {string.Join(" | ", errors)}");
                else FinishScenario(true, "all steps passed");
                return;
            }
            EnterStep();
        }
        else if (elapsed > step.timeout)
        {
            FinishScenario(false, $"timeout in step '{step.name}' after {step.timeout}s");
        }
    }

    static void EnterStep()
    {
        stepStart = EditorApplication.timeSinceStartup;
        steps[index].enter?.Invoke();
    }

    static double StepTime => EditorApplication.timeSinceStartup - stepStart;

    // ───────────── 가상 키보드 입력 ─────────────
    static void SetupInput()
    {
        // 배치 모드에는 게임 뷰 포커스가 없으므로 모든 입력이 게임으로 가도록
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        keyboard = InputSystem.AddDevice<Keyboard>("TestKeyboard");
    }

    static readonly HashSet<Key> held = new HashSet<Key>();

    static void Press(Key key)
    {
        held.Add(key);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(new List<Key>(held).ToArray()));
        pendingReleases.Add((key, Time.frameCount + 3));
    }

    static void ProcessKeyReleases()
    {
        for (int i = pendingReleases.Count - 1; i >= 0; i--)
        {
            if (Time.frameCount < pendingReleases[i].releaseFrame) continue;
            held.Remove(pendingReleases[i].key);
            pendingReleases.RemoveAt(i);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(new List<Key>(held).ToArray()));
        }
    }

    // ───────────── 도우미 ─────────────
    static Step S(string name, float timeout, Func<bool> tick, Action enter = null) =>
        new Step { name = name, timeout = timeout, tick = tick, enter = enter };

    static Step Wait(float seconds) => S($"wait {seconds}s", seconds + 5f, () => StepTime >= seconds);

    static Step Check(string name, Func<bool> condition, Func<string> detail = null) => S(name, 0.5f, () =>
    {
        bool ok = condition();
        if (detail != null) Log($"{name}: {detail()}");
        if (!ok) throw new Exception("check failed: " + name + (detail != null ? " (" + detail() + ")" : ""));
        return true;
    });

    static Step Capture(string name) => S("capture " + name, 10f, () => { TestCapture.Save(name); return true; });

    static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

    static Step WaitGameplayStart() => S("story/round intro finish", 60f, () =>
        !StoryIntroManager.IsPlaying && !RoundIntroManager.IsPlaying && Time.timeScale > 0.5f);

    static int CountBullets(string namePrefix)
    {
        int n = 0;
        foreach (EnemyBulletController2D b in Object.FindObjectsByType<EnemyBulletController2D>())
            if (b.name.StartsWith(namePrefix)) n++;
        return n;
    }

    /// <summary>보스 체력을 목표 비율까지 깎음 (무적 중이면 다음 프레임에 다시 시도됨)</summary>
    static void DamageBossTo(float ratio)
    {
        Boss boss = Find<Boss>();
        int damage = Mathf.CeilToInt((boss.GetHealthPercent() - ratio) * boss.maxHealth);
        if (damage > 0) boss.TakeDamage(damage);
    }

    static SpecialItem FindLightning()
    {
        foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>())
            if (item.type == SpecialItem.ItemType.Lightning) return item;
        return null;
    }

    /// <summary>플레이어를 가장 가까운 적 아래로 조금씩 이동 (조준 대신)</summary>
    static void SteerPlayerUnderEnemy()
    {
        PlayerController player = Find<PlayerController>();
        if (player == null) return;

        Enemy target = null;
        float best = float.MaxValue;
        foreach (Enemy e in Object.FindObjectsByType<Enemy>())
        {
            if (!e.IsAlive || e.IsEntering) continue;
            float d = Mathf.Abs(e.transform.position.x - player.transform.position.x);
            if (d < best) { best = d; target = e; }
        }
        if (target == null) return;

        Vector3 p = player.transform.position;
        p.x = Mathf.MoveTowards(p.x, target.transform.position.x, 8f * Time.deltaTime);
        player.transform.position = p;
    }

    static void MakePlayerTough()
    {
        PlayerHealth player = Find<PlayerHealth>();
        if (player != null && player.CurrentHealth < 1000) player.TakeDamage(-100000);
    }

    // ───────────── 시나리오 ─────────────
    static List<Step> Build(string name)
    {
        switch (name)
        {
            case "Menu": return MenuScenario();
            case "Boss": return BossScenario();
            default: return Stage1Scenario();
        }
    }

    static List<Step> MenuScenario() => new List<Step>
    {
        Wait(1f),
        Check("Systems prefab created", () => BGMManager.Instance != null && SettingsManager.Instance != null && CursorManager.Instance != null),
        Check("main menu music playing", () => BGMManager.Instance.bgmSource != null && BGMManager.Instance.bgmSource.isPlaying,
            () => BGMManager.Instance.bgmSource != null && BGMManager.Instance.bgmSource.clip != null ? BGMManager.Instance.bgmSource.clip.name : "none"),
        Check("start button auto-selected", () =>
        {
            GameObject sel = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            return sel != null && sel.name.Contains("Start");
        }, () => EventSystem.current?.currentSelectedGameObject?.name ?? "none"),
        Capture("menu"),
        S("start game -> Stage1", 15f, () => SceneManager.GetActiveScene().name == "Stage1",
            () => Find<MainMenuManager>().OnStartButton()),
        Check("only one Systems object", () => Object.FindObjectsByType<BGMManager>(FindObjectsInactive.Include).Length == 1),
    };

    static List<Step> Stage1Scenario() => new List<Step>
    {
        S("story starts", 10f, () => StoryIntroManager.IsPlaying),
        Wait(1.2f),
        Capture("story"),
        S("Esc skips story", 4f, () => !StoryIntroManager.IsPlaying, () => Press(Key.Escape)),
        S("round intro shows", 5f, () => RoundIntroManager.IsPlaying),
        Wait(0.4f),
        Capture("round"),
        WaitGameplayStart(),
        S("setup", 1f, () =>
        {
            MakePlayerTough();
            vars["hp0"] = Find<PlayerHealth>().CurrentHealth;
            return true;
        }),
        Check("vertical 3:4 playfield", () =>
        {
            Rect b = Playfield.Bounds;
            Rect vp = Playfield.Viewport;
            Rect camRect = Camera.main.rect;
            vars["pf"] = $"bounds={b} viewport={vp} camRect={camRect}";
            return Mathf.Abs(b.width / b.height - 0.75f) < 0.01f && b.height > b.width &&
                   Mathf.Abs(camRect.width - vp.width) < 0.001f && Mathf.Abs(camRect.x - vp.x) < 0.001f;
        }, () => (string)vars["pf"]),
        S("player stays inside playfield", 3f, () =>
        {
            Vector3 p = Find<PlayerController>().transform.position;
            return Playfield.Bounds.Contains(p);
        }, () =>
        {
            Transform t = Find<PlayerController>().transform;
            t.position = new Vector3(50f, -50f, t.position.z);
        }),
        S("player bullet kills an enemy", 60f, () =>
        {
            SteerPlayerUnderEnemy();
            return GameManager.instance != null && GameManager.instance.RemainingEnemies < GameManager.instance.totalEnemies;
        }),
        Check("player bullets fly up", () =>
        {
            foreach (PlayerBulletController2D b in Object.FindObjectsByType<PlayerBulletController2D>())
                if (b.transform.right.y > 0.95f) return true;
            return false;
        }),
        Check("enemies stay inside playfield", () =>
        {
            foreach (Enemy e in Object.FindObjectsByType<Enemy>())
            {
                if (e.IsEntering) continue;
                Vector3 p = e.transform.position;
                if (!Playfield.Bounds.Contains(p) || p.y < Playfield.Bounds.center.y) { vars["bad"] = $"{e.name} at {p}"; return false; }
            }
            return true;
        }, () => vars.TryGetValue("bad", out object v) ? (string)v : ""),
        Capture("combat"),
        S("enemy bullet hits player", 40f, () =>
        {
            SteerPlayerUnderEnemy();
            return Find<PlayerHealth>().CurrentHealth < (int)vars["hp0"];
        }),
        Check("hit effects spawned", () =>
            Object.FindObjectsByType<PooledEffect>(FindObjectsInactive.Include).Length > 0 &&
            Find<CameraShake>() != null),
        S("energy item spawns", 3f, () => FindLightning() != null, () =>
        {
            ItemSpawner2D spawner = Find<ItemSpawner2D>();
            Object.Instantiate(spawner.energyItemPrefab, Playfield.FromNormalized(0.5f, 0.42f), Quaternion.identity);
        }),
        Wait(0.6f),
        Capture("item"),
        S("player picks up energy item", 6f, () =>
        {
            SpecialItem item = FindLightning();
            Transform player = Find<PlayerController>().transform;
            if (item != null)
                player.position = Vector3.MoveTowards(player.position,
                    new Vector3(item.transform.position.x, item.transform.position.y, player.position.z), 10f * Time.deltaTime);
            return Find<PlayerSpecialEnergy>().hasEnergy;
        }),
        Wait(0.7f),
        Capture("ready"),
        S("special laser fires upward", 5f, () =>
        {
            LaserBeam laser = Object.FindAnyObjectByType<LaserBeam>();
            if (laser == null) return false;
            vars["laserUp"] = laser.transform.right.y;
            return true;
        }, () => Press(Key.Space)),
        Wait(0.1f),
        Capture("laser"),
        Check("laser points up", () => (float)vars["laserUp"] > 0.95f),
        Check("bullets are pooled", () =>
        {
            int count = Object.FindObjectsByType<PlayerBulletController2D>(FindObjectsInactive.Include).Length;
            vars["bullets"] = count;
            return count < 40;
        }, () => $"{vars["bullets"]} player bullet objects exist"),
        S("Esc pauses", 3f, () => PauseManager.IsPaused && Time.timeScale == 0f, () => Press(Key.Escape)),
        Wait(0.5f),
        Capture("pause"),
        S("Esc resumes", 3f, () => !PauseManager.IsPaused && Time.timeScale == 1f, () => Press(Key.Escape)),
        S("kill remaining -> Stage2", 60f, () =>
        {
            if (SceneManager.GetActiveScene().name == "Stage2") return true;
            EnemySpawner2D spawner = Find<EnemySpawner2D>();
            if (spawner != null) spawner.spawnInterval = 0.1f;
            foreach (Enemy e in Object.FindObjectsByType<Enemy>())
                if (e.IsAlive) e.TakeDamage(999);
            return false;
        }),
    };

    static List<Step> BossScenario() => new List<Step>
    {
        WaitGameplayStart(),
        Wait(0.8f),
        Capture("warning"),
        S("boss enters", 30f, () => Find<Boss>() != null && Find<Boss>().HasEntered(), MakePlayerTough),
        S("boss fires", 15f, () => EnemyBulletController2D.ActiveCount > 0),
        Check("boss faces down", () => Find<Boss>().transform.right.y < -0.95f || Mathf.Abs(Find<Boss>().transform.eulerAngles.z - 90f) < 1f),
        S("boss takes damage", 5f, () => Find<Boss>().GetHealthPercent() < 1f, () => Find<Boss>().TakeDamage(25)),
        Wait(1f),
        Capture("boss"),
        S("boss fires orb patterns", 12f, () => CountBullets("BossOrb") > 0),
        Check("hp bar has phase ticks", () =>
        {
            GameObject ticks = GameObject.Find("PhaseTicks");
            return ticks != null && ticks.transform.childCount == 2;
        }),
        S("phase 2 starts below 66%", 5f, () =>
        {
            vars["bulletsAfterPhase"] = EnemyBulletController2D.ActiveCount;
            return Find<Boss>().PhaseIndex == 1;
        }, () => DamageBossTo(0.6f)),
        Check("phase change clears bullets and blocks damage", () =>
        {
            Boss boss = Find<Boss>();
            float before = boss.GetHealthPercent();
            boss.TakeDamage(10);
            Log($"bullets after phase change: {vars["bulletsAfterPhase"]}, invulnerable: {boss.IsInvulnerable}");
            return boss.IsInvulnerable && Mathf.Approximately(before, boss.GetHealthPercent()) && (int)vars["bulletsAfterPhase"] <= 1;
        }),
        Wait(0.5f),
        Capture("phase_change"),
        S("phase 2 attacks after transition", 8f, () => !Find<Boss>().IsInvulnerable && CountBullets("Boss") + CountBullets("EnemyBullet") > 6),
        Wait(1.5f),
        Capture("phase2"),
        S("phase 3 starts below 33%", 8f, () =>
        {
            Boss boss = Find<Boss>();
            vars["p3x"] = boss.transform.position.x;
            return boss.PhaseIndex == 2;
        }, () => DamageBossTo(0.3f)),
        Wait(1.2f),
        S("phase 3 spiral fires", 6f, () => CountBullets("BossOrbSmall") > 20),
        Wait(1.2f),
        Capture("phase3"),
        Check("boss moves side to side", () => Mathf.Abs(Find<Boss>().transform.position.x - (float)vars["p3x"]) > 0.15f),
        S("kill boss", 5f, () =>
        {
            Boss boss = Find<Boss>();
            if (boss != null && boss.IsAlive) boss.TakeDamage(100000);
            vars["deathTime"] = EditorApplication.timeSinceStartup;
            return BossGameManager.IsBossDefeated;
        }),
        Check("slow motion during boss explosion", () => Time.timeScale < 0.5f && Time.timeScale > 0f),
        Wait(0.45f),
        Capture("boss_death"),
        S("ending starts", 10f, () =>
        {
            if (!EndingStoryManager.IsPlaying) return false;
            Log($"ending started {EditorApplication.timeSinceStartup - (double)vars["deathTime"]:F2}s after boss death");
            return true;
        }),
        Wait(1.5f),
        Capture("ending"),
        S("ending finishes", 40f, () => !EndingStoryManager.IsPlaying),
        Wait(1.5f),
        Check("clear screen shown on top", () =>
        {
            ClearUIManager clear = Find<ClearUIManager>();
            GameObject panel = clear.clearPanel;
            return panel.activeInHierarchy && panel.transform.GetSiblingIndex() == panel.transform.parent.childCount - 1 && Time.timeScale == 0f;
        }),
        Capture("clear"),
    };
}
