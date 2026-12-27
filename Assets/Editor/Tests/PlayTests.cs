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
    const string KeyPref = "PlayTests.Difficulty";
    const string KeyPrefSaved = "PlayTests.DifficultySaved";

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
    public static void All() => Begin("Menu,Stage1,Boss,Easy,Hard");
    public static void Menu() => Begin("Menu");
    public static void Stage1() => Begin("Stage1");
    public static void Boss() => Begin("Boss");

    /// <summary>보스전을 난이도별로 짧게 확인 (배율 적용·탄막)</summary>
    public static void Levels() => Begin("Easy,Hard");
    public static void Easy() => Begin("Easy");
    public static void Hard() => Begin("Hard");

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
            int saved = SessionState.GetInt(KeyPref, -1);
            if (saved < 0) PlayerPrefs.DeleteKey("Difficulty"); else PlayerPrefs.SetInt("Difficulty", saved);
            PlayerPrefs.Save();
            Debug.Log(failed ? "[TEST] ALL DONE: FAILED" : "[TEST] ALL DONE: PASSED");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(failed ? 1 : 0);
            return;
        }

        string next = queue.Split(',')[0];
        string scenePath = next switch
        {
            "Menu" => "Assets/Scenes/MainMenu.unity",
            "Boss" or "Easy" or "Hard" => "Assets/Scenes/BossStage.unity",
            _ => "Assets/Scenes/Stage1.unity",
        };
        // 테스트가 사용자의 난이도 설정을 바꾸지 않도록 저장해 두고, 시나리오마다 정해진 난이도로 시작
        if (!SessionState.GetBool(KeyPrefSaved, false))
        {
            SessionState.SetInt(KeyPref, PlayerPrefs.GetInt("Difficulty", -1));
            SessionState.SetBool(KeyPrefSaved, true);
        }
        PlayerPrefs.SetInt("Difficulty", next == "Easy" ? 0 : next == "Hard" ? 2 : 1);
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

    /// <summary>화면의 모든 스프라이트·이미지에 그림이 연결돼 있는지 (깨진 연결 찾기)</summary>
    static Step CheckSprites() => Check("no missing sprites", () =>
    {
        vars["missing"] = "none";
        foreach (SpriteRenderer sr in Object.FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include))
            if (sr.sprite == null) { vars["missing"] = sr.name; return false; }
        foreach (UnityEngine.UI.Image image in Object.FindObjectsByType<UnityEngine.UI.Image>(FindObjectsInactive.Include))
            if (IsBrokenReference(image, "m_Sprite")) { vars["missing"] = image.name; return false; }
        return true;
    }, () => (string)vars["missing"]);

    /// <summary>연결은 돼 있는데 대상이 사라진 경우만 true (처음부터 비워 둔 단색 이미지는 제외)</summary>
    static bool IsBrokenReference(Object target, string property)
    {
        using var so = new SerializedObject(target);
        SerializedProperty p = so.FindProperty(property);
        return p.objectReferenceValue == null && p.objectReferenceEntityIdValue != EntityId.None;
    }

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
            case "Easy": return LevelScenario(DifficultyLevel.Easy, 140, 2.7f);
            case "Hard": return LevelScenario(DifficultyLevel.Hard, 280, 4.5f);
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
        CheckSprites(),
        S("open settings", 2f, () => StepTime > 0.6f, () => Find<MainMenuManager>().settingsPanel.SetActive(true)),
        Capture("settings"),
        S("open resolution list", 2f, () => StepTime > 0.3f, () => Object.FindAnyObjectByType<DropdownToggle>().ToggleDropdown()),
        Capture("resolution"),
        S("open manual", 2f, () => StepTime > 0.6f, () =>
        {
            Object.FindAnyObjectByType<DropdownToggle>().Close();
            Find<ManualManager>().OpenManual();
        }),
        Capture("manual"),
        S("Esc closes manual", 3f, () => !Find<ManualManager>().IsOpen, () => Press(Key.Escape)),
        Wait(0.2f),
        S("Esc closes settings", 3f, () => !Find<MainMenuManager>().settingsPanel.activeSelf, () => Press(Key.Escape)),
        Wait(0.3f),
        S("START opens difficulty select", 3f, () => Find<MainMenuManager>().difficultyPanel.activeSelf,
            () => Find<MainMenuManager>().OnStartButton()),
        Wait(0.6f),
        Check("NORMAL is preselected", () => SelectedName() == "NormalCard", SelectedName),
        Capture("difficulty"),
        S("right arrow selects HARD", 3f, () => SelectedName() == "HardCard", () => Press(Key.RightArrow)),
        Wait(0.4f),
        Capture("difficulty_hard"),
        S("down arrow selects BACK", 3f, () => SelectedName() == "BackButton", () => Press(Key.DownArrow)),
        Wait(0.2f),
        S("Esc closes difficulty select", 3f, () => !Find<MainMenuManager>().difficultyPanel.activeSelf, () => Press(Key.Escape)),
        Wait(0.2f),
        Check("still in menu, START selected again", () => SceneManager.GetActiveScene().name == "MainMenu" && SelectedName().Contains("Start"), SelectedName),
        S("reopen with START", 3f, () => SelectedName() == "NormalCard", () => Press(Key.Enter)),
        Wait(0.3f),
        S("left arrow selects EASY", 3f, () => SelectedName() == "EasyCard", () => Press(Key.LeftArrow)),
        Wait(0.2f),
        S("Enter on EASY -> Stage1", 15f, () => SceneManager.GetActiveScene().name == "Stage1", () => Press(Key.Enter)),
        Check("difficulty is EASY and saved", () => Difficulty.Current == DifficultyLevel.Easy && PlayerPrefs.GetInt("Difficulty", -1) == 0),
        Check("only one Systems object", () => Object.FindObjectsByType<BGMManager>(FindObjectsInactive.Include).Length == 1),
    };

    static string SelectedName()
    {
        GameObject go = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return go != null ? go.name : "none";
    }

    /// <summary>난이도별 보스전: 체력·탄 속도 배율과 HUD 표시 확인 후 3페이즈 화면 저장</summary>
    static List<Step> LevelScenario(DifficultyLevel level, int bossHealth, float maxOrbSpeed) => new List<Step>
    {
        Check("difficulty loaded", () => Difficulty.Current == level),
        WaitGameplayStart(),
        S("boss enters", 30f, () => Find<Boss>() != null && Find<Boss>().HasEntered(), MakePlayerTough),
        Check("boss health scaled", () => Find<Boss>().maxHealth == bossHealth, () => Find<Boss>().maxHealth.ToString()),
        Check("HUD shows mode", () =>
        {
            DifficultyLabel label = Find<DifficultyLabel>();
            return label != null && label.GetComponent<TMPro.TMP_Text>().text == level.ToString().ToUpperInvariant();
        }),
        S("orb speed scaled", 20f, () =>
        {
            foreach (EnemyBulletController2D b in Object.FindObjectsByType<EnemyBulletController2D>())
            {
                if (!b.name.StartsWith("BossOrbSmall")) continue;
                // 1페이즈 부채꼴 탄 속도 3.6 × 난이도 배율
                float expected = 3.6f * Difficulty.Settings.bulletSpeed;
                Log($"orb speed {b.CurrentSpeed:F2}, expected {expected:F2}");
                if (Mathf.Abs(expected - maxOrbSpeed) > 0.01f || Mathf.Abs(b.CurrentSpeed - expected) > 0.05f)
                    throw new Exception("orb speed not scaled");
                return true;
            }
            return false;
        }),
        S("phase 3", 8f, () => Find<Boss>().PhaseIndex == 2, () => DamageBossTo(0.3f)),
        Wait(5f),
        Capture("boss_" + level.ToString().ToLowerInvariant()),
        S("game over", 5f, () => GameOverManager.IsShowing, () => Find<PlayerHealth>().TakeDamage(10000000)),
        Wait(2f),
        Check("RETRY is preselected", () => SelectedName() == "RetryButton", SelectedName),
        Capture("gameover"),
        // 죽은 플레이어는 꺼져 있으므로, 다시 찾아지면 스테이지가 새로 시작된 것
        S("RETRY restarts the stage", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null,
            () => Press(Key.Enter)),
        WaitGameplayStart(),
        Check("RETRY keeps the difficulty", () => Difficulty.Current == level && Find<Boss>().maxHealth == bossHealth, () => Difficulty.Current.ToString()),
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
        // 적이 다 죽어 다음 스테이지로 넘어가기 전에 확인
        S("Esc pauses", 3f, () => PauseManager.IsPaused && Time.timeScale == 0f, () => Press(Key.Escape)),
        Wait(0.5f),
        Capture("pause"),
        S("Esc resumes", 3f, () => !PauseManager.IsPaused && Time.timeScale == 1f, () => Press(Key.Escape)),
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
            vars["laserHalf"] = laser.GetComponent<Collider2D>().bounds.extents.x;
            return true;
        }, () => Press(Key.Space)),
        Wait(0.25f),
        Capture("laser"),
        CheckSprites(),
        Check("laser points up", () => (float)vars["laserUp"] > 0.95f),
        Check("laser hitbox matches the visible beam", () => (float)vars["laserHalf"] > 0.4f && (float)vars["laserHalf"] < 0.7f,
            () => $"half width {vars["laserHalf"]:F2}"),
        Check("bullets are pooled", () =>
        {
            int count = Object.FindObjectsByType<PlayerBulletController2D>(FindObjectsInactive.Include).Length;
            vars["bullets"] = count;
            return count < 40;
        }, () => $"{vars["bullets"]} player bullet objects exist"),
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
        CheckSprites(),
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
