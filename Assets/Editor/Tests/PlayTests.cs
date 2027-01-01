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
    static readonly string[] BestKeys = { "BestScore_Easy", "BestScore_Normal", "BestScore_Hard", "BestScore_Endless3", "BestWave_Endless3", "GuideKeys", "GuideTouch" };
    static readonly string[] TextKeys = { "PlayerId", "RankPending_Endless3" };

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
    public static void All() => Begin("Menu,Stage1,Rounds,Boss,Laser,Easy,Hard,Enemies,Weapons,MidBosses,Practice,Ranking,Endless,AbilityCards,NewSkills,SkillBullets,Guide,Cheat,Autoplay,PhoneMenu,PhoneStage,PhoneBoss,PhoneEndless,PhoneAbility,PhoneGuide");
    /// <summary>TESTS 환경 변수에 적은 것들만 (쉼표로)</summary>
    public static void Some() => Begin(Environment.GetEnvironmentVariable("TESTS"));
    public static void Menu() => Begin("Menu");
    public static void Stage1() => Begin("Stage1");
    public static void Boss() => Begin("Boss");

    /// <summary>2 → 3 → 보스 라운드 이동</summary>
    public static void Rounds() => Begin("Rounds");
    /// <summary>필살기 레이저 (보스 상대). TEST_CAPTURE_DIR이 있으면 2프레임마다 연속 캡처</summary>
    public static void Laser() => Begin("Laser");
    /// <summary>보스전을 난이도별로 짧게 확인 (배율 적용·탄막)</summary>
    public static void Levels() => Begin("Easy,Hard");
    public static void Easy() => Begin("Easy");
    public static void Hard() => Begin("Hard");
    /// <summary>새 적 3종, 총 강화, 점수·콤보</summary>
    public static void Enemies() => Begin("Enemies");
    /// <summary>중간 보스 3종: 스펠카드 보너스·실패·시간 초과, 익스텐드</summary>
    public static void MidBosses() => Begin("MidBosses");
    /// <summary>연습 모드: 메뉴에서 라운드를 골라 시작하고, 깨면 메뉴로 돌아옴</summary>
    public static void PracticeMode() => Begin("Practice");
    /// <summary>아이디 입력과 온라인 순위표. 환경 변수 RANKING_URL에 시험용 서버(Server/test_endless.py serve) 주소가 있어야 함</summary>
    public static void Ranking() => Begin("Ranking");

    /// <summary>무한 모드: 웨이브, 보스와 무기 선택, 난이도 상승, 게임 오버와 다시 시작</summary>
    public static void Endless_() => Begin("Endless");
    /// <summary>봇으로 무한 모드의 난이도 곡선 재기. PLAY_WAVES 환경 변수까지 (기본 25)</summary>
    public static void PlayEndless() => Begin("PlayEndless");

    /// <summary>무한 모드의 능력 카드: 레벨업, 세트, 진화, 보호막, 다시 뽑기, 보조 무기 9종</summary>
    public static void AbilityCards() => Begin("AbilityCards");
    public static void PhoneAbility() => Begin("PhoneAbility");

    /// <summary>격납고: 크레딧으로 강화와 기체를 사고, 메달을 받고, 저장된 것이 남는지</summary>
    public static void HangarTest() => Begin("Hangar,PhoneHangar");
    /// <summary>판이 끝나면 받는 크레딧과 알림, 하루 첫 판 보너스</summary>
    public static void Reward() => Begin("Reward");
    /// <summary>새 기체 3종이 싸울 때 제 특성대로 움직이는지</summary>
    public static void Ships() => Begin("Ships");

    /// <summary>폰 세로 화면과 손가락 조작. 화면 크기는 TEST_PHONE 환경 변수 (기본 1080x2340)</summary>
    public static void Phone() => Begin("PhoneMenu,PhoneStage,PhoneBoss,PhoneEndless");
    public static void PhoneMenu() => Begin("PhoneMenu");
    public static void PhoneStage() => Begin("PhoneStage");
    public static void PhoneBoss() => Begin("PhoneBoss");
    public static void PhoneEndless() => Begin("PhoneEndless");

    /// <summary>무기 6종 × 강화 3단계가 모두 나가는지, 보스에게 초당 얼마나 피해를 주는지</summary>
    public static void Weapons() => Begin("Weapons");
    // 반씩 나눠서 (복사본 프로젝트에서 동시에 돌릴 때)
    public static void WeaponsA() => Begin("WeaponsA");
    public static void WeaponsB() => Begin("WeaponsB");
    /// <summary>무한 모드의 20웨이브쯤 되는 적 무리를 무기마다 최고 등급으로 몇 번씩 쓸어 보고 걸린 시간을 잰다 (무기 균형 확인용)</summary>
    public static void ClearA() => Begin("ClearA");
    /// <summary>보조 무기 9종이 저마다 혼자 적 무리를 정리하는 시간</summary>
    public static void SupportA() => Begin("SupportA");
    public static void SupportB() => Begin("SupportB");
    public static void SupportC() => Begin("SupportC");
    public static void ClearB() => Begin("ClearB");
    public static void ClearC() => Begin("ClearC");

    /// <summary>자동 회피 봇으로 보스 페이즈별 피격 횟수 측정 (밸런스 비교용, 통과·실패 판정 없음)</summary>
    public static void Dodge() => Begin("DodgeEasy,DodgeNormal,DodgeHard");
    // 난이도별로 따로 (복사본 프로젝트에서 동시에 돌릴 때)
    public static void DodgeEasy() => Begin("DodgeEasy");
    public static void DodgeNormal() => Begin("DodgeNormal");
    public static void DodgeHard() => Begin("DodgeHard");

    /// <summary>봇이 1라운드부터 보스까지 플레이하며 라운드별 시간·피격 수·총 단계를 잰다 (밸런스 확인용)</summary>
    public static void PlayEasy() => Begin("PlayEasy");
    public static void PlayNormal() => Begin("PlayNormal");
    public static void PlayHard() => Begin("PlayHard");

    static void Begin(string queue)
    {
        // 크레딧·강화·메달은 테스트하는 판의 메모리에만 둠 (MetaStore)
        Environment.SetEnvironmentVariable("SPACE_TEST_STORE", "1");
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
            foreach (string key in BestKeys)
            {
                int best = SessionState.GetInt("PlayTests." + key, -1);
                if (best < 0) PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetInt(key, best);
            }
            foreach (string key in TextKeys)
            {
                string text = SessionState.GetString("PlayTests." + key, "");
                if (text == "") PlayerPrefs.DeleteKey(key); else PlayerPrefs.SetString(key, text);
            }
            PlayerPrefs.Save();
            Debug.Log(failed ? "[TEST] ALL DONE: FAILED" : "[TEST] ALL DONE: PASSED");
            EditorApplication.update -= Tick;
            EditorApplication.Exit(failed ? 1 : 0);
            return;
        }

        string next = queue.Split(',')[0];
        string scenePath = next switch
        {
            "Menu" or "Practice" or "Ranking" or "PhoneMenu" or "Hangar" or "PhoneHangar" => "Assets/Scenes/MainMenu.unity",
            "Reward" or "Ships" or "Endless" or "PlayEndless" or "PhoneEndless" or "AbilityCards" or "PhoneAbility" or "SupportA" or "SupportB" or "SupportC" or "SupportD" or "NewSkills" or "SkillBullets" or "DrawCalls" or "PhoneDrawCalls" or "Cheat" or "Autoplay" or "PhoneGuide" or "ClearA" or "ClearB" or "ClearC" => "Assets/Scenes/Endless.unity",
            "Rounds" or "Enemies" or "MidBosses" => "Assets/Scenes/Stage2.unity",
            "Boss" or "PhoneBoss" or "Laser" or "Weapons" or "WeaponsA" or "WeaponsB" or "Easy" or "Hard" or "DodgeEasy" or "DodgeNormal" or "DodgeHard" => "Assets/Scenes/BossStage.unity",
            _ => "Assets/Scenes/Stage1.unity",
        };
        // 테스트가 사용자의 난이도 설정을 바꾸지 않도록 저장해 두고, 시나리오마다 정해진 난이도로 시작
        if (!SessionState.GetBool(KeyPrefSaved, false))
        {
            SessionState.SetInt(KeyPref, PlayerPrefs.GetInt("Difficulty", -1));
            foreach (string key in BestKeys) SessionState.SetInt("PlayTests." + key, PlayerPrefs.GetInt(key, -1));
            foreach (string key in TextKeys) SessionState.SetString("PlayTests." + key, PlayerPrefs.GetString(key, ""));
            SessionState.SetBool(KeyPrefSaved, true);
        }
        PlayerPrefs.SetInt("Difficulty", next.EndsWith("Easy") ? 0 : next.EndsWith("Hard") ? 2 : 1);
        foreach (string key in BestKeys) PlayerPrefs.DeleteKey(key);
        foreach (string key in TextKeys) PlayerPrefs.DeleteKey(key);
        // 아이디를 처음 정하는 흐름은 Ranking과 PhoneMenu에서만 확인
        if (next != "Ranking" && next != "PhoneMenu") PlayerPrefs.SetString("PlayerId", "TESTER");
        // 첫 판 안내는 Guide와 PhoneGuide에서만 확인
        if (!next.EndsWith("Guide")) { PlayerPrefs.SetInt("GuideKeys", 1); PlayerPrefs.SetInt("GuideTouch", 1); }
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
        if (touchscreen != null) { InputSystem.RemoveDevice(touchscreen); touchscreen = null; }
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
        KeepPlayerAlive();
        AutoPickWeapon();
        AutoPickAbility();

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

    static void Hold(Key key, bool down)
    {
        if (down) held.Add(key); else held.Remove(key);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(new List<Key>(held).ToArray()));
    }

    static void ProcessKeyReleases()
    {
        for (int i = pendingLifts.Count - 1; i >= 0; i--)
        {
            if (Time.frameCount < pendingLifts[i].frame) continue;
            Lift(pendingLifts[i].id, pendingLifts[i].at);
            pendingLifts.RemoveAt(i);
        }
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
            if (!b.Soft && b.name.StartsWith(namePrefix)) n++;
        return n;
    }

    /// <summary>보스 체력을 목표 비율까지 깎음 (무적 중이면 다음 프레임에 다시 시도됨)</summary>
    static void DamageBossTo(float ratio)
    {
        Boss boss = Find<Boss>();
        float damage = (boss.GetHealthPercent() - ratio) * boss.maxHealth;
        if (damage > 0) boss.TakeDamage(damage);
    }

    // ───────────── 웨이브·음악·음성 ─────────────
    static GameObject LoadPrefab(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/{name}.prefab");

    /// <summary>남은 웨이브 뒤에 적을 더 붙임</summary>
    static void AddWave(string prefab, int count, float interval = 1.5f)
    {
        EnemySpawner2D spawner = Find<EnemySpawner2D>();
        var waves = new List<EnemyWave>(spawner.waves) { new EnemyWave { prefab = LoadPrefab(prefab), count = count, interval = interval, delay = 0.2f } };
        spawner.waves = waves.ToArray();
        GameManager.instance.totalEnemies += count;
    }

    /// <summary>남은 적이 기다리지 않고 쏟아져 나오게</summary>
    static void Rush(EnemySpawner2D spawner)
    {
        if (spawner == null) return;
        spawner.maxAlive = 99;
        foreach (EnemyWave wave in spawner.waves) wave.delay = wave.interval = 0.05f;
    }

    static string MusicName => BGMManager.Instance.bgmSource.clip != null ? BGMManager.Instance.bgmSource.clip.name : "none";

    static Step CheckMusic(string expected) => S("music is " + expected, 3f,
        () => MusicName == expected && BGMManager.Instance.bgmSource.isPlaying && BGMManager.Instance.bgmSource.volume > 0.1f);

    static Step CheckVoice(string expected, float timeout = 4f) => S("voice says " + expected, timeout, () => Narrator.LastLine == expected);

    static T Spawn<T>(string prefab, float nx, float ny) where T : Component
    {
        GameObject source = LoadPrefab(prefab);
        return Object.Instantiate(source, Playfield.FromNormalized(nx, ny), source.transform.rotation).GetComponent<T>();
    }

    static void ClearEnemies()
    {
        foreach (Enemy e in Object.FindObjectsByType<Enemy>()) Object.Destroy(e.gameObject);
        foreach (ScoreGem gem in Object.FindObjectsByType<ScoreGem>()) Pool.Despawn(gem.gameObject);
        EnemyBulletController2D.DespawnAll();
    }

    /// <summary>필살기를 바로 쓸 수 있게 하거나 비움</summary>
    /// <summary>떠오르는 글(ScorePopup) 중에 이 글이 지금 보이는지</summary>
    static bool PopupSays(string text)
    {
        foreach (ScorePopup popup in Object.FindObjectsByType<ScorePopup>())
            if (popup.isActiveAndEnabled && popup.GetComponent<TMPro.TextMeshPro>().text == text) return true;
        return false;
    }

    static void SetSpecial(bool ready)
    {
        PlayerShooting gun = Find<PlayerShooting>();
        PlayerSpecialEnergy energy = gun.GetComponent<PlayerSpecialEnergy>();
        if (ready) { energy.GainEnergy(); return; }
        typeof(PlayerShooting).GetProperty("IsSpecialReady").SetValue(gun, false);
        energy.ConsumeEnergy();
    }

    static void SetSpellTime(float seconds) => typeof(SpellCard).GetProperty("TimeLeft").SetValue(SpellCard.Current, seconds);

    /// <summary>한동안 맞지 않게 (스펠카드 보너스 확인용)</summary>
    static void ShieldPlayer(float seconds) =>
        typeof(PlayerHealth).GetField("shieldUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(Find<PlayerHealth>(), Time.time + seconds);

    static Step PickWeapon(string name, Func<bool> done) => S(name, 4f, () => done() && Object.FindObjectsByType<SpecialItem>().Length == 0,
        () => Object.Instantiate(Find<ItemSpawner2D>().weaponItemPrefab, Find<PlayerController>().transform.position, Quaternion.identity));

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

    /// <summary>테스트 중 죽지 않도록, 마지막 하트가 되면 시작 하트 수로 되돌림 (피격·무적은 평소대로)</summary>
    static void MakePlayerTough() => vars["keepAlive"] = true;

    static readonly System.Reflection.PropertyInfo HeartsField =
        typeof(PlayerHealth).GetProperty("Count", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    static readonly System.Reflection.FieldInfo InvincibleField =
        typeof(PlayerHealth).GetField("invincibleUntil", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

    static void KeepPlayerAlive()
    {
        if (!vars.ContainsKey("keepAlive")) return;
        PlayerHealth player = Find<PlayerHealth>();
        if (player != null && player.Hearts == 1) HeartsField.SetValue(player, Difficulty.Settings.hearts);
    }

    /// <summary>무기 선택 화면이 뜨면 정해진 카드를 자동으로 고름 (vars["pick"] = 0~2, 1이 쓰던 무기의 업그레이드)</summary>
    static void AutoPickWeapon()
    {
        if (!vars.TryGetValue("pick", out object pick)) return;
        WeaponSelect select = WeaponSelect.Current;
        if (select == null || !select.CanPick) return;
        vars["offers"] = string.Join(" / ", System.Linq.Enumerable.Select(select.Offered, o => $"{o.type} {o.mark}{(o.KeepsWeapon ? "*" : "")}"));
        select.Pick((int)pick);
    }

    /// <summary>
    /// 능력 카드가 뜨면 자동으로 고름. vars["holdAbility"]가 있으면 그대로 둠.
    /// vars["cards"]: "smart"(진화 → 좋은 카드 → 가진 무기 키우기), "random", 없으면 가운데
    /// </summary>
    static void AutoPickAbility()
    {
        if (vars.ContainsKey("holdAbility")) return;
        AbilitySelect select = AbilitySelect.Current;
        if (select == null || !select.CanPick) return;
        select.Pick(BestCard(select.Offered));
    }

    static int BestCard(IReadOnlyList<AbilityCard> cards)
    {
        string how = vars.TryGetValue("cards", out object v) ? (string)v : "";
        if (how == "random") return UnityEngine.Random.Range(0, cards.Count);
        if (how != "smart") return 1;
        int pick = 0;
        for (int i = 1; i < cards.Count; i++)
            if (CardWorth(cards[i]) > CardWorth(cards[pick])) pick = i;
        return pick;
    }

    /// <summary>그 웨이브까지 온 것처럼 카드를 화면 없이 골라 둠</summary>
    static void SkipCards(int wave)
    {
        for (int w = 1; w < wave; w++)
        {
            Endless.SetWave(w);
            for (int i = 0; i < (w % 5 == 0 ? 2 : 1); i++)
            {
                if (i == 0) { LevelUpNow(); Abilities.TakePending(); }
                var cards = Abilities.Offer(3, i == 1, false, false);
                Abilities.Apply(cards[BestCard(cards)]);
            }
        }
    }

    /// <summary>조합을 아는 사람이 볼 만한 카드의 값어치</summary>
    static float CardWorth(AbilityCard c)
    {
        if (c.kind == AbilityCardKind.Evolve) return 10f;
        if (c.kind == AbilityCardKind.Heart) return Find<PlayerHealth>().Hearts <= 1 ? 9f : 1.2f;
        if (c.kind != AbilityCardKind.Level) return c.kind == AbilityCardKind.Charge ? 0.5f : 1f + c.gain * 0.1f;
        AbilitySpec spec = Abilities.Get(c.id);
        float worth = c.gain + (Abilities.Has(c.id) ? 0.5f : 0f);
        if (spec.IsWeapon) worth += 0.6f + 0.4f * Abilities.FamilyCount(spec.family);
        if (Abilities.Has(spec.partner)) worth += 0.5f;
        if (c.id == AbilityId.Magnet && !Abilities.Has(AbilityId.Frost)) worth -= 1f;
        return worth;
    }

    /// <summary>아이템을 n번 뽑아 봤을 때 그 종류가 나온 비율</summary>
    static float DropRate(SpecialItem.ItemType type, int n = 2000)
    {
        ItemSpawner2D spawner = Find<ItemSpawner2D>();
        int hit = 0;
        for (int i = 0; i < n; i++)
        {
            GameObject item = spawner.PickItem();
            if (item != null && item.GetComponent<SpecialItem>().type == type) hit++;
        }
        return hit / (float)n;
    }

    static int VisibleHearts()
    {
        int n = 0;
        HeartBar bar = Find<HeartBar>();
        foreach (UnityEngine.UI.Image image in bar.hearts)
            if (image.gameObject.activeInHierarchy && image.sprite == bar.fullSprite) n++;
        return n;
    }

    static Step CheckHearts(string name, int expected) => Check(name, () =>
        Find<PlayerHealth>().Hearts == expected && VisibleHearts() == expected,
        () => $"hearts={Find<PlayerHealth>().Hearts}, shown={VisibleHearts()}, expected={expected}");

    /// <summary>하트 아이템을 플레이어 앞에 만들고 먹음</summary>
    static Step PickHeart(string name, int expected) => S(name, 6f, () =>
    {
        PlayerHealth player = Find<PlayerHealth>();
        return player.Hearts == expected && Object.FindObjectsByType<SpecialItem>().Length == 0;
    }, () => Object.Instantiate(Find<ItemSpawner2D>().heartItemPrefab, Find<PlayerController>().transform.position, Quaternion.identity));

    // ───────────── 시나리오 ─────────────
    /// <summary>NORMAL 보스 체력 (Boss_0 프리팹)</summary>
    const float BossHp = 720f;

    static List<Step> Build(string name)
    {
        switch (name)
        {
            case "Menu": return MenuScenario();
            case "PhoneMenu": return PhoneMenuScenario();
            case "Hangar": return HangarScenario(false);
            case "PhoneHangar": return HangarScenario(true);
            case "Reward": return RewardScenario();
            case "Ships": return ShipsScenario();
            case "PhoneStage": return PhoneStageScenario();
            case "PhoneBoss": return PhoneBossScenario();
            case "Boss": return BossScenario();
            case "Easy": return LevelScenario(DifficultyLevel.Easy, BossHp * 0.78f, 0.62f, 4);
            case "Hard": return LevelScenario(DifficultyLevel.Hard, BossHp * 1.1f, 0.87f, 2);
            case "Rounds": return RoundsScenario();
            case "Laser": return LaserScenario();
            case "Enemies": return EnemiesScenario();
            case "Weapons": return WeaponsScenario(0, 6);
            case "WeaponsA": return WeaponsScenario(0, 3);
            case "WeaponsB": return WeaponsScenario(3, 6);
            case "ClearA": return ClearScenario(0, 2);
            case "ClearB": return ClearScenario(2, 4);
            case "ClearC": return ClearScenario(4, 6);
            case "MidBosses": return MidBossScenario();
            case "Practice": return PracticeScenario();
            case "Ranking": return RankingScenario();
            case "Endless": return EndlessScenario();
            case "PlayEndless": return PlayEndlessScenario();
            case "PhoneEndless": return PhoneEndlessScenario();
            case "SupportA": return SupportScenario(0, 3);
            case "SupportB": return SupportScenario(3, 6);
            case "SupportC": return SupportScenario(6, 9);
            case "SupportD": return SupportScenario(9, 12);
            case "NewSkills": return NewSkillsScenario();
            case "SkillBullets": return SkillBulletsScenario();
            case "DrawCalls": return DrawCallsScenario(false);
            case "PhoneDrawCalls": return DrawCallsScenario(true);
            case "Cheat": return CheatScenario();
            case "Autoplay": return AutoplayScenario();
            case "Guide": return GuideScenario(false);
            case "PhoneGuide": return GuideScenario(true);
            case "AbilityCards": return AbilityCardsScenario();
            case "PhoneAbility": return PhoneAbilityScenario();
            case "PlayEasy": case "PlayNormal": case "PlayHard": return PlayScenario();
            case "DodgeEasy": case "DodgeNormal": case "DodgeHard": return DodgeScenario();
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
        Check("settings has 4 sliders", () => Object.FindObjectsByType<SoundSlider>().Length == 4, () => Object.FindObjectsByType<SoundSlider>().Length.ToString()),
        Check("SHAKE and VOICE sliders work", () =>
        {
            float shake = CameraShake.Intensity, voice = Narrator.Volume;
            foreach (SoundSlider s in Object.FindObjectsByType<SoundSlider>())
                if (s.soundType == SoundSlider.SoundType.Shake || s.soundType == SoundSlider.SoundType.Voice) s.GetComponent<UnityEngine.UI.Slider>().value = 0.3f;
            bool ok = Mathf.Approximately(CameraShake.Intensity, 0.3f) && Mathf.Approximately(Narrator.Volume, 0.3f);
            foreach (SoundSlider s in Object.FindObjectsByType<SoundSlider>())
            {
                if (s.soundType == SoundSlider.SoundType.Shake) s.GetComponent<UnityEngine.UI.Slider>().value = shake;
                if (s.soundType == SoundSlider.SoundType.Voice) s.GetComponent<UnityEngine.UI.Slider>().value = voice;
            }
            return ok && Mathf.Approximately(CameraShake.Intensity, shake);
        }),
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
        S("set best scores", 1f, () =>
        {
            PlayerPrefs.SetInt("BestScore_Easy", 48200);
            PlayerPrefs.SetInt("BestScore_Normal", 12350);
            PlayerPrefs.SetInt("BestScore_Endless3", 65430);
            PlayerPrefs.SetInt("BestWave_Endless3", 12);
            return true;
        }),
        S("down arrow selects RANKING", 3f, () => SelectedName() == "RankingButton", () => Press(Key.DownArrow)),
        Wait(0.2f),
        S("down arrow selects PRACTICE", 3f, () => SelectedName() == "PracticeButton", () => Press(Key.DownArrow)),
        S("PRACTICE opens the round list", 3f, () => Find<MainMenuManager>().practicePanel.activeSelf && SelectedName() == "Round1", () => Press(Key.Enter)),
        Wait(0.6f),
        Capture("practice"),
        S("Esc closes the round list", 3f, () => !Find<MainMenuManager>().practicePanel.activeSelf && SelectedName() == "PracticeButton", () => Press(Key.Escape)),
        Wait(0.2f),
        S("up arrow selects RANKING", 3f, () => SelectedName() == "RankingButton", () => Press(Key.UpArrow)),
        Wait(0.2f),
        S("up arrow goes back to START", 3f, () => SelectedName().Contains("Start"), () => Press(Key.UpArrow)),
        S("START opens mode select", 3f, () => Find<MainMenuManager>().modePanel.activeSelf && SelectedName() == "StoryCard", () => Press(Key.Enter)),
        Wait(0.6f),
        Check("ENDLESS shows the best score and wave", () => GameObject.Find("BestEndless").GetComponent<TMPro.TMP_Text>().text == "BEST  65430     WAVE  12", () => GameObject.Find("BestEndless").GetComponent<TMPro.TMP_Text>().text),
        Capture("mode"),
        S("right arrow selects ENDLESS", 3f, () => SelectedName() == "EndlessCard", () => Press(Key.RightArrow)),
        Wait(0.4f),
        Capture("mode_endless"),
        S("Esc closes mode select", 3f, () => !Find<MainMenuManager>().modePanel.activeSelf && SelectedName().Contains("Start"), () => Press(Key.Escape)),
        Wait(0.2f),
        S("reopen mode select", 3f, () => Find<MainMenuManager>().modePanel.activeSelf && SelectedName().EndsWith("Card"), () => Press(Key.Enter)),
        Wait(0.3f),
        S("left arrow selects STORY", 3f, () => SelectedName() == "StoryCard", () => Press(Key.LeftArrow)),
        Wait(0.2f),
        S("STORY opens difficulty select", 3f, () => Find<MainMenuManager>().difficultyPanel.activeSelf && SelectedName() == "NormalCard", () => Press(Key.Enter)),
        Wait(0.6f),
        Check("NORMAL is preselected", () => SelectedName() == "NormalCard", SelectedName),
        Capture("difficulty"),
        S("right arrow selects HARD", 3f, () => SelectedName() == "HardCard", () => Press(Key.RightArrow)),
        Wait(0.4f),
        Capture("difficulty_hard"),
        S("down arrow selects BACK", 3f, () => SelectedName() == "BackButton", () => Press(Key.DownArrow)),
        Wait(0.2f),
        S("Esc goes back to mode select", 3f, () => !Find<MainMenuManager>().difficultyPanel.activeSelf && Find<MainMenuManager>().modePanel.activeSelf, () => Press(Key.Escape)),
        Wait(0.2f),
        Check("STORY selected again", () => SceneManager.GetActiveScene().name == "MainMenu" && SelectedName() == "StoryCard", SelectedName),
        S("reopen with STORY", 3f, () => SelectedName() == "NormalCard", () => Press(Key.Enter)),
        Wait(0.3f),
        S("left arrow selects EASY", 3f, () => SelectedName() == "EasyCard", () => Press(Key.LeftArrow)),
        Wait(0.2f),
        S("Enter on EASY -> Stage1", 15f, () => SceneManager.GetActiveScene().name == "Stage1", () => Press(Key.Enter)),
        Check("difficulty is EASY and saved", () => Difficulty.Current == DifficultyLevel.Easy && PlayerPrefs.GetInt("Difficulty", -1) == 0),
        Check("only one Systems object", () => Object.FindObjectsByType<BGMManager>(FindObjectsInactive.Include).Length == 1),
    };

    // ───────────── 폰 (세로 화면 + 손가락) ─────────────
    static Touchscreen touchscreen;

    /// <summary>폰처럼: 세로 화면, 웹·모바일용 메뉴, 터치스크린</summary>
    static Step BecomePhone() => S("become a phone", 3f, () => Playfield.IsPortrait && StepTime > 0.3f, () =>
    {
        string[] size = (Environment.GetEnvironmentVariable("TEST_PHONE") ?? "1080x2340").Split('x');
        Playfield.ScreenSizeOverride = new Vector2Int(int.Parse(size[0]), int.Parse(size[1]));
        ScreenLayout.Handheld = true;
        touchscreen ??= InputSystem.AddDevice<Touchscreen>("TestTouchscreen");
        Playfield.RefreshLayout();
    });

    static void Touch(int id, UnityEngine.InputSystem.TouchPhase phase, Vector2 position) =>
        InputSystem.QueueStateEvent(touchscreen, new TouchState { touchId = id, phase = phase, position = position });

    static void Finger(int id, Vector2 position) => Touch(id, UnityEngine.InputSystem.TouchPhase.Began, position);
    static void MoveFinger(int id, Vector2 position) => Touch(id, UnityEngine.InputSystem.TouchPhase.Moved, position);
    static void Lift(int id, Vector2 position) => Touch(id, UnityEngine.InputSystem.TouchPhase.Ended, position);

    static Vector2 ButtonPosition(TouchButton.Kind kind)
    {
        foreach (TouchButton b in TouchButton.All)
        {
            if (b.kind != kind) continue;
            var corners = new Vector3[4];
            ((RectTransform)b.transform).GetWorldCorners(corners);
            return (corners[0] + corners[2]) * 0.5f;
        }
        throw new Exception($"no {kind} touch button on screen");
    }

    /// <summary>터치 버튼을 톡 누름</summary>
    static void Tap(TouchButton.Kind kind, int id)
    {
        Vector2 p = ButtonPosition(kind);
        Finger(id, p);
        Lift(id, p);
    }

    static bool OnScreen(string name)
    {
        foreach (RectTransform t in Object.FindObjectsByType<RectTransform>()) if (t.name.Trim() == name) return true;
        return false;
    }

    /// <summary>이름으로 찾은 버튼 자리를 손가락으로 톡 침 (실제로 눌리는 위치인지까지 확인)</summary>
    static void TapButton(string name)
    {
        foreach (UnityEngine.UI.Button b in Object.FindObjectsByType<UnityEngine.UI.Button>())
        {
            if (b.name.Trim() != name || !b.IsInteractable()) continue;
            var corners = new Vector3[4];
            ((RectTransform)b.transform).GetWorldCorners(corners);
            Vector2 p = (corners[0] + corners[2]) * 0.5f;
            int id = nextFinger++;
            Finger(id, p);
            pendingLifts.Add((id, p, Time.frameCount + 2));
            return;
        }
        throw new Exception("no button " + name);
    }

    static int nextFinger = 1000;
    static readonly List<(int id, Vector2 at, int frame)> pendingLifts = new List<(int, Vector2, int)>();

    // ───────────── 격납고 · 크레딧 · 메달 ─────────────

    /// <summary>게임을 껐다 켠 것처럼 저장된 값을 다시 읽게 함</summary>
    static void ReloadMeta()
    {
        foreach (Type type in new[] { typeof(Career), typeof(Hangar), typeof(Medals) })
            type.GetMethod("ResetStatics", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, null);
    }

    static bool Near(float a, float b) => Mathf.Abs(a - b) < 0.001f;

    static List<Step> HangarScenario(bool phone)
    {
        HangarScreen Screen() => HangarScreen.Current;
        string tag = phone ? "phone_" : "";
        void Buy(int index) { if (phone) TapButton("Cell" + (index + 1)); else Screen().BuyUpgrade(index); }
        var list = new List<Step> { Wait(1.2f) };
        if (phone) { list.Add(BecomePhone()); list.Add(Wait(0.5f)); }
        list.AddRange(new[]
        {
            Check("a new player has nothing", () => Career.Credits == 0 && Hangar.Ship == ShipId.Vanguard && Medals.UnlockedCount == 0 && Near(Hangar.Damage, 1f) && Near(Hangar.SafeTime(2f), 2f) &&
                Near(Hangar.FireRate, 1f) && Near(Hangar.Hitbox, 1f) && Near(Hangar.ChargeCost, 1f) && Near(Hangar.Supply, 1f) && Near(Hangar.Salvage, 1f) && Near(Hangar.Magnet, 1f)),
            Check("HANGAR and the credits are on the menu", () => OnScreen("HangarButton") && OnScreen("Credits")),
            Capture(tag + "hangar_menu"),
            S("HANGAR opens", 3f, () => Screen() != null && StepTime > 0.7f, () => { if (phone) TapButton("HangarButton"); else Find<MainMenuManager>().OnHangarButton(); }),
            Capture(tag + "hangar_new"),
            Check("nothing can be bought without credits", () =>
            {
                Screen().BuyUpgrade(0);
                Screen().ShowShip(1);
                Screen().ShipAction();
                return Hangar.LevelOf(UpgradeId.Firepower) == 0 && !Hangar.Owns(ShipId.Striker) && Hangar.Ship == ShipId.Vanguard;
            }),
            S("credits arrive", 3f, () => StepTime > 1.2f, () => { Screen().ShowShip(0); Career.AddCredits(5000); }),
            S("FIREPOWER level 1 costs 100", 2f, () => Hangar.LevelOf(UpgradeId.Firepower) == 1 && Career.Credits == 4900 && StepTime > 0.3f, () => Buy(0)),
            S("level 2 costs 200", 2f, () => Hangar.LevelOf(UpgradeId.Firepower) == 2 && Career.Credits == 4700 && Near(Hangar.Damage, 1.04f) && StepTime > 0.3f, () => Buy(0)),
            S("MAGNET goes to the top level", 2f, () => Hangar.LevelOf(UpgradeId.Magnet) == 5 && Hangar.CostOf(UpgradeId.Magnet) < 0 && Near(Hangar.Magnet, 1.6f), () => { for (int i = 0; i < 5; i++) Screen().BuyUpgrade(2); }),
            Check("a maxed upgrade gives the ENGINEER medal and its 200 credits", () => Career.Credits == 2900 && Medals.UnlockedCount == 1 && RewardBanner.Busy, () => $"credits={Career.Credits}, medals={Medals.UnlockedCount}"),
            Check("a sixth level cannot be bought", () => { Screen().BuyUpgrade(2); return Career.Credits == 2900 && Hangar.LevelOf(UpgradeId.Magnet) == 5; }),
            Wait(1.3f),
            Capture(tag + "hangar_bought"),
            S("the arrow shows the next ship", 2f, () => Screen().ViewedShip == ShipId.Striker && StepTime > 0.4f, () => { if (phone) TapButton("Next"); else Screen().ShowShip(1); }),
            Capture(tag + "hangar_striker"),
            S("buying STRIKER puts it in use", 2f, () => Hangar.Owns(ShipId.Striker) && Hangar.Ship == ShipId.Striker && Career.Credits == 2300 && Near(Hangar.FireRate, 1.1f) && StepTime > 0.4f,
                () => { if (phone) TapButton("Action"); else Screen().ShipAction(); }),
            S("an owned ship is selected for free", 2f, () => Hangar.Ship == ShipId.Vanguard && Career.Credits == 2300 && StepTime > 0.3f, () => { Screen().ShowShip(0); Screen().ShipAction(); }),
            S("the whole fleet gives the FLEET medal", 2f, () => Hangar.OwnedShips == 4 && Hangar.Ship == ShipId.Phantom && Career.Credits == 2800 && Medals.UnlockedCount == 2 && Near(Hangar.Hitbox, 0.75f) && StepTime > 0.5f, () =>
            {
                Career.AddCredits(4500);
                Screen().ShowShip(2);
                Screen().ShipAction();
                Screen().ShowShip(3);
                Screen().ShipAction();
            }),
            Capture(tag + "hangar_phantom"),
            S("MEDALS page", 2f, () => Screen().ShowingMedals && StepTime > 0.6f, () => { if (phone) TapButton("PageButton"); else Screen().ShowPage(true); }),
            Capture(tag + "medals"),
            S("a medal shows how to get it", 2f, () => Screen().ViewedMedal == 19 && Screen().medalName.text == "FLEET" && StepTime > 0.4f, () => { if (phone) TapButton("Medal20"); else Screen().ShowMedal(19); }),
            Capture(tag + "medals_fleet"),
            S("back to the HANGAR page", 2f, () => !Screen().ShowingMedals && StepTime > 0.4f, () => { if (phone) TapButton("PageButton"); else Screen().ShowPage(false); }),
            S("BACK closes it", 2f, () => Screen() == null && StepTime > 0.4f, () => { if (phone) TapButton("BackButton"); else Press(Key.Escape); }),
            Wait(1.2f),
            Check("the menu shows the credits", () => Find<CreditsLabel>().GetComponent<TMPro.TMP_Text>().text == "2800", () => Find<CreditsLabel>().GetComponent<TMPro.TMP_Text>().text),
            Capture(tag + "hangar_menu_after"),
            Check("everything is still there after a restart", () =>
            {
                ReloadMeta();
                return Career.Credits == 2800 && Hangar.LevelOf(UpgradeId.Firepower) == 2 && Hangar.LevelOf(UpgradeId.Magnet) == 5 && Hangar.Ship == ShipId.Phantom && Hangar.OwnedShips == 4 && Medals.UnlockedCount == 2;
            }, () => $"credits={Career.Credits}, ship={Hangar.Ship}, owned={Hangar.OwnedShips}, medals={Medals.UnlockedCount}"),
            Check("credits edited in the save file are thrown away", () =>
            {
                MetaStore.SetInt("Career_Credits", 999999);
                ReloadMeta();
                return Career.Credits == 0 && Hangar.LevelOf(UpgradeId.Magnet) == 5;
            }, () => $"credits={Career.Credits}"),
            Check("wiping the medals in the save file does not pay their rewards again", () =>
            {
                MetaStore.SetInt("Career_Medals", 0);
                ReloadMeta();
                bool again = Medals.Check();
                return !again && Career.Credits == 0 && Medals.UnlockedCount == 2 && Medals.NextFresh() == null;
            }, () => $"credits={Career.Credits}, medals={Medals.UnlockedCount}"),
            Check("upgrades and ships edited in the save file are thrown away", () =>
            {
                MetaStore.SetInt("Hangar_Level0", 5);
                ReloadMeta();
                bool upgrades = Hangar.LevelOf(UpgradeId.Firepower) == 0 && Hangar.LevelOf(UpgradeId.Magnet) == 0 && Near(Hangar.Damage, 1f);
                return upgrades && Hangar.OwnedShips == 1 && Hangar.Ship == ShipId.Vanguard;
            }, () => $"firepower={Hangar.LevelOf(UpgradeId.Firepower)}, magnet={Hangar.LevelOf(UpgradeId.Magnet)}, owned={Hangar.OwnedShips}, ship={Hangar.Ship}"),
        });
        return list;
    }

    static List<Step> RewardScenario()
    {
        void Coins(int n) { for (int i = 0; i < n; i++) ScoreKeeper.AddGem(10, true); }
        Step Die(string name, Func<bool> then, Action before) => S(name, 8f, () => GameOverManager.IsShowing && StepTime > 2.5f && then(), () =>
        {
            before();
            Find<PlayerHealth>().Kill();
        });
        Step Retry() => S("RETRY", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null && StepTime > 1.5f, () => Find<GameOverManager>().Retry());
        return new List<Step>
        {
            Wait(0.5f),
            WaitGameplayStart(),
            Check("nothing yet", () => Career.Credits == 0 && RunReward.Last.Total == 0 && Career.Get(CareerStat.Runs) == 0),
            Die("a run pays its coins, a wave bonus and the first-run bonus", () => RunReward.Last.coins == 30 && RunReward.Last.bonus == 30 && RunReward.Last.daily == 100 &&
                Career.Credits == 210 && Career.Get(CareerStat.Runs) == 1 && Career.Get(CareerStat.Coins) == 30 && Career.Get(CareerStat.BestWave) == 4 && Medals.IsUnlocked(0),
                () => { Find<EndlessManager>().StopAllCoroutines(); Coins(30); Endless.SetWave(4); }),
            Check("the reward is announced", () => RewardBanner.Busy && RewardBanner.ShownTitle.StartsWith("CREDITS"), () => RewardBanner.ShownTitle),
            Capture("reward"),
            S("then the new medal", 9f, () => RewardBanner.ShownTitle.StartsWith("MEDAL")),
            Wait(0.6f),
            Capture("reward_medal"),
            Retry(),
            Check("the notice is put away when fighting again", () => !RewardBanner.Busy),
            Die("the second run of the day has no first-run bonus", () => RunReward.Last.daily == 0 && RunReward.Last.coins == 5 && RunReward.Last.bonus == 0 && Career.Credits == 215 && Career.Get(CareerStat.Runs) == 2,
                () => { Find<EndlessManager>().StopAllCoroutines(); Coins(5); }),
            Retry(),
            Die("SALVAGE adds 10% per level to the coins", () => RunReward.Last.coins == 44 && RunReward.Last.bonus == 11 && Career.Credits == 170,
                () => { Find<EndlessManager>().StopAllCoroutines(); Hangar.Buy(UpgradeId.Salvage); Coins(40); Endless.SetWave(2); }),
            Check("a reward is given once", () => { int before = Career.Credits; RunReward.Grant(); return Career.Credits == before; }),
            Retry(),
            S("quitting from the pause menu pays too", 15f, () => SceneManager.GetActiveScene().name == "MainMenu" && StepTime > 1.5f && Career.Credits == 181 && Career.Get(CareerStat.Runs) == 4, () =>
            {
                Coins(10);
                Find<PauseManager>().PauseGame();
                Find<PauseManager>().QuitToMainMenu();
            }),
            Check("and the notice follows to the menu", () => RewardBanner.Busy, () => RewardBanner.ShownTitle),
            Wait(0.8f),
            Capture("reward_menu"),
        };
    }

    static List<Step> ShipsScenario()
    {
        Sprite Shown() => Find<PlayerHealth>().transform.Find("Visual").GetComponent<SpriteRenderer>().sprite;
        Step Fly(ShipId id) => S($"fly the {id}", 20f, () => Find<PlayerHealth>() != null && Hangar.Ship == id && StepTime > 2.5f && Time.timeScale > 0.5f && Shown() == HangarArt.Instance.Ship(id), () =>
        {
            Career.AddCredits(5000);
            if (Hangar.Owns(id)) Hangar.Select(id); else Hangar.BuyShip(id);
            Endless.Begin();
            SceneManager.LoadScene("Endless");
        });
        Step Quiet() => S("no enemies", 1f, () => { Find<EndlessManager>().StopAllCoroutines(); Find<ItemSpawner2D>().enabled = false; ClearEnemies(); return true; });
        return new List<Step>
        {
            Wait(0.5f),
            WaitGameplayStart(),
            Quiet(),
            Check("the first ship is the VANGUARD", () =>
            {
                vars["radius"] = Find<PlayerHealth>().HitRadius;
                vars["coins"] = PlayerSpecialEnergy.CoinsNeeded;
                return Shown() == HangarArt.Instance.Ship(ShipId.Vanguard) && !ShipLoadout.BarrierReady;
            }),
            Fly(ShipId.Guardian),
            Quiet(),
            Check("the GUARDIAN has a barrier and 10% less damage", () => ShipLoadout.BarrierReady && Near(Abilities.DamagePower, 0.9f) && Near(Find<PlayerHealth>().HitRadius, (float)vars["radius"]), () => $"damage={Abilities.DamagePower}"),
            Capture("ship_guardian"),
            S("the barrier takes the first hit", 1f, () => Find<PlayerHealth>().Hearts == 3 && !ShipLoadout.BarrierReady && Find<PlayerHealth>().IsInvulnerable, () => Find<PlayerHealth>().TakeDamage(1)),
            Wait(1.3f),
            S("the next hit costs a heart", 1f, () => Find<PlayerHealth>().Hearts == 2, () => Find<PlayerHealth>().TakeDamage(1)),
            S("the barrier comes back after a while", 3f, () => ShipLoadout.BarrierReady, () =>
                typeof(ShipLoadout).GetField("timer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(Find<ShipLoadout>(), Hangar.BarrierTime - 0.5f)),
            Fly(ShipId.Phantom),
            Quiet(),
            Check("the PHANTOM is smaller to hit, grazes wider and is safe for less time", () => Near(Find<PlayerHealth>().HitRadius, (float)vars["radius"] * 0.75f) && Near(Hangar.GrazeReach, 1.3f) &&
                Near(Hangar.SafeTime(2f), 1.6f) && Find<ShipLoadout>() == null, () => $"radius={Find<PlayerHealth>().HitRadius} was {vars["radius"]}"),
            Capture("ship_phantom"),
            Fly(ShipId.Striker),
            Quiet(),
            Check("the STRIKER fires 10% faster and charges its laser slower", () => Near(Abilities.Haste, 1.1f) && PlayerSpecialEnergy.CoinsNeeded == Mathf.RoundToInt((int)vars["coins"] * 1.5f),
                () => $"haste={Abilities.Haste}, coins={PlayerSpecialEnergy.CoinsNeeded} was {vars["coins"]}"),
            Capture("ship_striker"),
            S("ARMOR and CHARGE upgrades", 1f, () => Near(Hangar.SafeTime(2f), 2.5f) && PlayerSpecialEnergy.CoinsNeeded == Mathf.Max(5, Mathf.RoundToInt((int)vars["coins"] * 1.5f * 0.8f)), () =>
            {
                Career.AddCredits(9000);
                for (int i = 0; i < 5; i++) { Hangar.Buy(UpgradeId.Armor); Hangar.Buy(UpgradeId.Charge); }
            }),
            S("a longer safe time is not taken for a cheat", 5f, () => StepTime > 3.2f && !FairPlay.Flagged && Find<PlayerHealth>().Hearts == 2, () => Find<PlayerHealth>().TakeDamage(1)),
        };
    }

    static List<Step> PhoneMenuScenario() => new List<Step>
    {
        Wait(1.2f),
        BecomePhone(),
        Wait(0.5f),
        Capture("menu"),
        Check("no QUIT on a phone", () => !OnScreen("QuitButton") && OnScreen("StartButton") && OnScreen("PracticeButton")),
        S("open settings", 2f, () => StepTime > 0.6f, () => Find<MainMenuManager>().settingsPanel.SetActive(true)),
        Capture("settings"),
        Check("no RESOLUTION on a phone", () => !OnScreen("DropdownHeader") && Object.FindObjectsByType<SoundSlider>().Length == 4),
        S("open manual", 2f, () => StepTime > 0.6f, () => Find<ManualManager>().OpenManual()),
        Capture("manual"),
        S("close both", 1f, () => { Find<ManualManager>().CloseManual(); Find<MainMenuManager>().settingsPanel.SetActive(false); return true; }),
        S("tap RANKING", 5f, () => RankingScreen.Current != null && RankingScreen.Current.Shown != null && StepTime > 1f, () => TapButton("RankingButton")),
        Capture("ranking"),
        S("tap PAST SEASON", 5f, () => RankingScreen.Current.Season == 2 && RankingScreen.Current.Shown != null && StepTime > 1f, () => TapButton("SeasonButton")),
        Capture("ranking_season2"),
        S("tap it again", 5f, () => RankingScreen.Current.Season == 1 && RankingScreen.Current.Shown != null && StepTime > 1f, () => TapButton("SeasonButton")),
        Capture("ranking_season1"),
        S("tap THIS SEASON", 5f, () => RankingScreen.Current.Season == 3 && RankingScreen.Current.Shown != null && StepTime > 0.5f, () => TapButton("SeasonButton")),
        S("tap CHANGE ID", 3f, () => IdEntry.Current != null && StepTime > 0.5f, () => TapButton("ChangeIdButton")),
        S("tap S", 2f, () => IdEntry.Current.Typed == "S", () => TapButton("KeyS")),
        S("tap P", 2f, () => IdEntry.Current.Typed == "SP", () => TapButton("KeyP")),
        S("tap 0", 2f, () => IdEntry.Current.Typed == "SP0", () => TapButton("Key0")),
        S("tap DEL", 2f, () => IdEntry.Current.Typed == "SP", () => TapButton("Erase")),
        Capture("id"),
        S("tap OK", 5f, () => IdEntry.Current == null && PlayerId.Current == "SP" && RankingScreen.Current.Shown != null, () => TapButton("OkButton")),
        S("tap BACK", 2f, () => RankingScreen.Current == null && StepTime > 0.4f, () => TapButton("BackButton")),
        S("open practice", 2f, () => StepTime > 0.6f, () => Find<MainMenuManager>().OnPracticeButton()),
        Capture("practice"),
        S("tap START", 3f, () => Find<MainMenuManager>().modePanel.activeSelf && StepTime > 0.8f, () =>
        {
            PlayerPrefs.SetInt("BestScore_Easy", 48200);
            PlayerPrefs.SetInt("BestScore_Normal", 123500);
            PlayerPrefs.SetInt("BestScore_Endless3", 165430);
            PlayerPrefs.SetInt("BestWave_Endless3", 24);
            Find<MainMenuManager>().ClosePractice();
            TapButton("StartButton");
        }),
        Capture("mode"),
        // PC용 그림(제목이 그려진 가로 배경)이 세로 화면의 제목 뒤로 비치지 않아야 함
        Check("no wide picture behind the title", () => Array.TrueForAll(Find<MainMenuManager>().modePanel.GetComponentsInChildren<UnityEngine.UI.Image>(), i => i.sprite == null || !i.sprite.name.StartsWith("ModeBack"))),
        S("tap STORY", 3f, () => Find<MainMenuManager>().difficultyPanel.activeSelf && StepTime > 0.6f, () =>
        {
            TapButton("StoryCard");
        }),
        Capture("difficulty"),
        S("turn the phone sideways", 2f, () => !Playfield.IsPortrait && StepTime > 0.5f, () =>
        {
            Playfield.ScreenSizeOverride = new Vector2Int(Playfield.ScreenSizeOverride.y, Playfield.ScreenSizeOverride.x);
        }),
        Capture("side_difficulty"),
        S("mode sideways", 2f, () => StepTime > 0.3f, () => Find<MainMenuManager>().CloseDifficulty()),
        Capture("side_mode"),
        S("settings sideways", 2f, () => StepTime > 0.6f, () => { Find<MainMenuManager>().CloseMode(); Find<MainMenuManager>().settingsPanel.SetActive(true); }),
        Capture("side_settings"),
        S("use the touchscreen", 1f, () => TouchControls.Active, () => { Finger(1, new Vector2(5, 5)); Lift(1, new Vector2(5, 5)); }),
        S("manual sideways", 2f, () => StepTime > 0.6f, () => Find<ManualManager>().OpenManual()),
        Capture("side_manual"),
        S("menu sideways", 2f, () => StepTime > 0.3f, () => { Find<ManualManager>().CloseManual(); Find<MainMenuManager>().settingsPanel.SetActive(false); }),
        Capture("side_menu"),
        S("ranking sideways", 5f, () => RankingScreen.Current != null && RankingScreen.Current.Shown != null && StepTime > 1f, () => Find<MainMenuManager>().OnRankingButton()),
        Capture("side_ranking"),
        S("ID sideways", 3f, () => IdEntry.Current != null && StepTime > 0.6f, () => IdEntry.Open(true, null)),
        Capture("side_id"),
    };

    static Vector2Int Resized(float scale) => Vector2Int.RoundToInt((Vector2)Playfield.ScreenSizeOverride * scale);

    /// <summary>느린 폰·120Hz 폰을 흉내 낸 프레임 시간을 넣어, 해상도를 낮추고 되돌리는 판단을 확인</summary>
    static Step CheckPhonePerformance() => S("slow phones get a lower resolution", 1f, () =>
    {
        bool hadKey = PlayerPrefs.HasKey("RenderStep");
        int saved = PlayerPrefs.GetInt("RenderStep", 0), vsync = QualitySettings.vSyncCount;
        float longest = Time.maximumDeltaTime;
        PlayerPrefs.DeleteKey("RenderStep");
        var go = new GameObject("PhonePerformanceTest");
        var perf = go.AddComponent<PhonePerformance>();
        perf.enabled = false;
        void Feed(float seconds) { for (int i = 0; i < 90; i++) perf.Sample(seconds); }
        void Expect(int step, int sync, string what)
        {
            if (perf.Step != step || QualitySettings.vSyncCount != sync) throw new Exception($"{what}: step {perf.Step}, vSync {QualitySettings.vSyncCount}");
        }
        try
        {
            QualitySettings.vSyncCount = 1;
            Feed(1 / 60f); Expect(0, 1, "smooth phone is left alone");
            Feed(0.034f); Expect(1, 1, "slow: one step down");
            Feed(0.026f); Expect(2, 1, "faster but still slow: another step");
            Feed(1 / 60f); Expect(2, 1, "smooth now: stays");
            Feed(0.030f); Expect(3, 1, "slow again: last step");
            Feed(0.030f); Expect(2, 1, "no faster: back up");
            Feed(0.034f); Expect(2, 1, "and no more tries for a while");
            Feed(1 / 120f); Expect(2, 2, "120Hz: draws every other time");
            Feed(1 / 60f); Expect(2, 2, "60 a second is fine");
            Feed(1 / 30f); Expect(2, 1, "the screen went down to 60Hz: draws every time");
            Feed(1 / 120f); Expect(2, 1, "and stays so");
            if (PlayerPrefs.GetInt("RenderStep") != 2) throw new Exception("not remembered");
        }
        finally
        {
            Object.Destroy(go);
            if (hadKey) PlayerPrefs.SetInt("RenderStep", saved); else PlayerPrefs.DeleteKey("RenderStep");
            QualitySettings.vSyncCount = vsync;
            Time.maximumDeltaTime = longest;
        }
        return true;
    });

    static List<Step> PhoneStageScenario()
    {
        // 화면 가운데 아래쪽에서 밀기 (픽셀)
        Vector2 at = Vector2.zero;
        float Moved(Vector2 delta) => delta.magnitude * Playfield.WorldPerPixel * Find<PlayerController>().touchSensitivity;
        var from = Vector3.zero;
        return new List<Step>
        {
            BecomePhone(),
            S("story starts", 10f, () => StoryIntroManager.IsPlaying),
            Wait(1.3f),
            Capture("story1"),
            S("tap shows the next picture", 3f, () => Find<StoryIntroManager>().image.sprite.name.Contains("scene_2") && Find<StoryIntroManager>().image.color.a > 0.98f,
                () => { Finger(1, new Vector2(300, 300)); Lift(1, new Vector2(300, 300)); }),
            Check("touch mode is on", () => TouchControls.Active),
            Capture("story2"),
            S("tap again", 3f, () => Find<StoryIntroManager>().image.sprite.name.Contains("scene_3") && StepTime > 2.4f,
                () => { Finger(2, new Vector2(300, 300)); Lift(2, new Vector2(300, 300)); }),
            Capture("story3"),
            S("SKIP button ends the story", 4f, () => !StoryIntroManager.IsPlaying, () => Tap(TouchButton.Kind.Skip, 3)),
            S("round title shows", 6f, () => Find<RoundBanner>() != null && Find<RoundBanner>().GetComponent<CanvasGroup>().alpha > 0.99f),
            Wait(0.2f),
            Capture("round"),
            S("hold the enemies back", 1f, () => { Find<EnemySpawner2D>().enabled = Find<ItemSpawner2D>().enabled = false; return true; }),
            S("a finger is already down when the round starts", 1f, () => TouchControls.Dragging, () => { at = new Vector2(500, 400); Finger(4, at); }),
            WaitGameplayStart(),
            Wait(0.4f),
            S("remember the position", 1f, () => { from = Find<PlayerController>().transform.position; return true; }),
            S("ship follows the finger", 2f, () => StepTime > 0.5f, () => { at += new Vector2(160, 120); MoveFinger(4, at); }),
            Check("moved as far as the finger", () => Mathf.Abs(Vector2.Distance(from, Find<PlayerController>().transform.position) - Moved(new Vector2(160, 120))) < 0.05f,
                () => $"{Vector2.Distance(from, Find<PlayerController>().transform.position):F2} / {Moved(new Vector2(160, 120)):F2}"),
            S("two fingers slow down", 1f, () => Find<PlayerController>().Focused, () => { from = Find<PlayerController>().transform.position; Finger(5, new Vector2(900, 300)); }),
            S("drag while slow", 2f, () => StepTime > 0.5f, () => { at += new Vector2(-160, 0); MoveFinger(4, at); }),
            Check("moved half as far", () => Mathf.Abs(Vector2.Distance(from, Find<PlayerController>().transform.position) - Moved(new Vector2(160, 0)) * 0.5f) < 0.05f,
                () => $"{Vector2.Distance(from, Find<PlayerController>().transform.position):F2}"),
            Capture("slow"),
            S("lift the second finger", 1f, () => !Find<PlayerController>().Focused, () => Lift(5, new Vector2(900, 300))),
            S("push far past the wall", 2f, () => StepTime > 0.8f, () => { at += new Vector2(-3000, 0); MoveFinger(4, at); }),
            Check("stopped at the wall", () => Mathf.Abs(Find<PlayerController>().transform.position.x - Playfield.Left - Find<PlayerController>().edgePadding.x) < 0.02f),
            S("comes off the wall at once", 1f, () => StepTime > 0.3f, () => { from = Find<PlayerController>().transform.position; at += new Vector2(200, 0); MoveFinger(4, at); }),
            Check("no slack", () => Mathf.Abs(Find<PlayerController>().transform.position.x - from.x - Moved(new Vector2(200, 0))) < 0.05f),
            S("the drawing resolution drops while dragging", 1f, () => StepTime > 0.3f, () => { from = Find<PlayerController>().transform.position; at *= 0.75f; Playfield.ScreenSizeOverride = Resized(0.75f); }),
            S("the finger reports its new position", 1f, () => StepTime > 0.3f, () => MoveFinger(4, at)),
            Check("the ship did not jump", () => Vector2.Distance(from, Find<PlayerController>().transform.position) < 0.02f, () => $"{Vector2.Distance(from, Find<PlayerController>().transform.position):F3}"),
            S("and still follows", 1f, () => StepTime > 0.3f, () => { at += new Vector2(120, 0); MoveFinger(4, at); }),
            Check("as far as the finger", () => Mathf.Abs(Find<PlayerController>().transform.position.x - from.x - Moved(new Vector2(120, 0))) < 0.05f),
            S("back to full resolution", 1f, () => StepTime > 0.3f, () => { at /= 0.75f; Playfield.ScreenSizeOverride = Resized(1f / 0.75f); }),
            S("and its position again", 1f, () => StepTime > 0.3f, () => MoveFinger(4, at)),
            CheckPhonePerformance(),
            S("special button fires while dragging", 2f, () => Find<PlayerShooting>().IsLaserFiring, () => { SetSpecial(true); Tap(TouchButton.Kind.Special, 6); }),
            Check("the button finger does not steer", () => TouchControls.Dragging && !TouchControls.FocusHeld),
            Wait(0.5f),
            Capture("laser"),
            S("laser ends", 4f, () => !Find<PlayerShooting>().IsLaserFiring && !Find<PlayerHealth>().IsInvulnerable),
            S("a hit with a laser ready shows the lightning beside the ship", 1f, () => Find<PlayerHealth>().IsHitPending, () => { SetSpecial(true); HitPlayer(hold: 5f); }),
            Wait(0.2f),
            CheckPrompt("PromptTouch"),
            Capture("last_chance"),
            S("the special button saves the heart", 1f, () => Find<PlayerShooting>().IsLaserFiring && Find<PlayerHealth>().Hearts == Find<PlayerHealth>().MaxHearts && !Find<PlayerHealth>().IsHitPending,
                () => Tap(TouchButton.Kind.Special, 12)),
            S("that laser ends too", 4f, () => !Find<PlayerShooting>().IsLaserFiring),
            // 필살기 버튼을 누른 적이 있는 채로 조종하던 손가락을 떼도, 예전에 누른 버튼이 다시 눌리면 안 됨
            S("lifting the steering finger does not use the laser", 2f, () =>
            {
                if (Find<PlayerShooting>().IsLaserFiring) throw new Exception("the laser fired by itself");
                return StepTime > 0.6f && !TouchControls.Dragging;
            }, () => { SetSpecial(true); Lift(4, at); }),
            S("a quick tap still works", 2f, () => Find<PlayerShooting>().IsLaserFiring, () => Tap(TouchButton.Kind.Special, 12)),
            S("and that one ends", 4f, () => !Find<PlayerShooting>().IsLaserFiring),
            S("steer again", 1f, () => TouchControls.Dragging, () => Finger(4, at)),
            S("special button without lightning does nothing", 1f, () => StepTime > 0.3f && !Find<PlayerShooting>().IsLaserFiring, () => Tap(TouchButton.Kind.Special, 7)),
            S("enemies on", 1f, () => { MakePlayerTough(); Find<EnemySpawner2D>().enabled = true; SetSpecial(true); return true; }),
            S("fight", 6f, () => { SteerPlayerUnderEnemy(); return StepTime > 4.5f; }),
            Capture("combat"),
            S("pause button", 2f, () => PauseManager.IsPaused && StepTime > 0.5f, () => Tap(TouchButton.Kind.Pause, 8)),
            Capture("pause"),
            S("tapping the hidden buttons while paused does nothing", 1f, () => StepTime > 0.3f && PauseManager.IsPaused && !Find<PlayerShooting>().IsLaserFiring, () => Tap(TouchButton.Kind.Special, 9)),
            S("resume", 2f, () => !PauseManager.IsPaused, () => Find<PauseManager>().ResumeGame()),
            S("hiding the web page pauses", 1f, () => PauseManager.IsPaused, () => GameObject.Find("TouchControls").SendMessage("OnPageHidden")),
            S("resume again", 2f, () => !PauseManager.IsPaused, () => Find<PauseManager>().ResumeGame()),
            S("a key hides the touch buttons", 1f, () => !TouchControls.Active && !OnScreen("PauseButton"), () => Press(Key.LeftShift)),
            S("a new touch brings them back", 1f, () => TouchControls.Active && OnScreen("PauseButton"), () => { Lift(4, at); Finger(10, at); }),
            Wait(0.2f),
            Check("a quick re-touch counts as one finger", () => TouchControls.Dragging && !Find<PlayerController>().Focused,
                () => $"dragging={TouchControls.Dragging}, two fingers={TouchControls.FocusHeld}, slow={Find<PlayerController>().Focused}"),
            S("turn sideways", 2f, () => !Playfield.IsPortrait && StepTime > 0.5f, () => Playfield.ScreenSizeOverride = new Vector2Int(Playfield.ScreenSizeOverride.y, Playfield.ScreenSizeOverride.x)),
            Capture("side_combat"),
            S("pause sideways", 2f, () => PauseManager.IsPaused && StepTime > 0.5f, () => Tap(TouchButton.Kind.Pause, 11)),
            S("turn back", 2f, () => Playfield.IsPortrait && StepTime > 0.4f, () =>
            {
                Find<PauseManager>().ResumeGame();
                Playfield.ScreenSizeOverride = new Vector2Int(Playfield.ScreenSizeOverride.y, Playfield.ScreenSizeOverride.x);
            }),
            S("weapon choice", 8f, () => WeaponSelect.Current != null && WeaponSelect.Current.CanPick && StepTime > 1f, () => Object.FindAnyObjectByType<GameManager>().StartCoroutine(WeaponSelect.Choose(Find<PlayerShooting>()))),
            Capture("weapon_select"),
            S("special button does not pick a card", 1f, () => StepTime > 0.3f && WeaponSelect.Current != null, () => Tap(TouchButton.Kind.Special, 12)),
            S("pick", 3f, () => WeaponSelect.Current == null, () => WeaponSelect.Current.Pick(1)),
            S("game over", 6f, () => GameOverManager.IsShowing && StepTime > 3f, () => { vars.Remove("keepAlive"); Find<PlayerHealth>().Kill(); }),
            Wait(1.5f),
            Capture("gameover"),
        };
    }

    static List<Step> PhoneBossScenario() => new List<Step>
    {
        BecomePhone(),
        S("touch", 1f, () => TouchControls.Active, () => Finger(1, new Vector2(500, 300))),
        S("warning", 12f, () => Find<BossWarning>() != null && Find<BossWarning>().GetComponent<CanvasGroup>().alpha > 0.95f),
        Capture("warning"),
        WaitGameplayStart(),
        S("spell card", 12f, () => { MakePlayerTough(); return SpellCard.Current != null && StepTime > 4f; }),
        Capture("boss"),
        S("message", 2f, () => StepTime > 0.5f, () => SpellHud.Message("SPELL BREAK!", "NO MISS BONUS  +12345", new Color(1f, 0.85f, 0.35f))),
        Capture("message"),
        S("defeat the boss", 40f, () =>
        {
            Boss boss = Find<Boss>();
            if (boss != null && !BossGameManager.IsBossDefeated) boss.TakeDamage(40);
            return EndingStoryManager.IsPlaying;
        }),
        Wait(2.2f),
        Capture("ending1"),
        S("tap to the last picture", 12f, () =>
        {
            if (Time.frameCount % 20 == 0) { int id = Time.frameCount; Finger(id, new Vector2(300, 300)); Lift(id, new Vector2(300, 300)); }
            return Find<EndingStoryManager>().image.sprite.name.Contains("scene_3") && Find<EndingStoryManager>().image.color.a > 0.98f;
        }),
        Capture("ending3"),
        S("SKIP", 6f, () => ClearUIManager.IsShowing, () => Tap(TouchButton.Kind.Skip, 100001)),
        Wait(4f),
        Check("a story clear is not ranked", () => !Find<ResultPanel>().bestText.text.Contains("RANKING") && !OnScreen("RankingButton"), () => Find<ResultPanel>().bestText.text),
        CheckGrade(),
        Capture("clear"),
    };

    /// <summary>등급 설명의 줄이 모두 나왔고, 더하고 빼면 합계가 맞는지</summary>
    static Step CheckGrade() => S("the grade is explained", 4f, () =>
    {
        GradePanel panel = Find<GradePanel>();
        foreach (CanvasGroup row in panel.rows) if (row.alpha < 0.99f) return false;
        if (panel.tip.color.a < 0.99f) return false;
        int sum = 0;
        for (int i = 0; i < 5; i++) sum += int.Parse(panel.points[i].text);
        Log($"grade {ScoreKeeper.Grade.Letter}: {string.Join(" ", System.Linq.Enumerable.Select(panel.points, p => p.text))}, next {panel.nextText.text}, tip {panel.tip.sprite.name}");
        if (Mathf.Max(0, sum) != int.Parse(panel.points[5].text) || panel.Shown.Letter != Find<ResultPanel>().rankText.text) throw new Exception($"grade does not add up: {sum}");
        return true;
    });

    /// <summary>정해진 기록으로 클리어 화면을 다시 띄움</summary>
    static void ShowClear(int hits, int captured, int faced, int retries, int graze)
    {
        void Set(string name, int value) => typeof(ScoreKeeper).GetProperty(name).SetValue(null, value);
        Set("Hits", hits); Set("SpellsCaptured", captured); Set("SpellsFaced", faced); Set("Retries", retries); Set("Graze", graze);
        GameObject panel = Find<ResultPanel>().gameObject;
        panel.SetActive(false);
        panel.SetActive(true);
    }

    static string SelectedName()
    {
        GameObject go = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
        return go != null ? go.name : "none";
    }

    /// <summary>난이도별 보스전: 체력·탄 속도 배율과 HUD 표시 확인 후 3페이즈 화면 저장</summary>
    static List<Step> LevelScenario(DifficultyLevel level, float bossHealth, float bulletSpeed, int hearts) => new List<Step>
    {
        S("scene ready", 10f, () => Find<Boss>() != null && Find<PlayerHealth>() != null && Find<HeartBar>() != null),
        Check("difficulty loaded", () => Difficulty.Current == level),
        WaitGameplayStart(),
        CheckHearts("starting hearts", hearts),
        S("boss enters", 30f, () => Find<Boss>() != null && Find<Boss>().HasEntered(), MakePlayerTough),
        Check("boss health scaled", () => Find<Boss>().maxHealth == Mathf.RoundToInt(bossHealth), () => Find<Boss>().maxHealth.ToString()),
        Check("HUD shows mode", () =>
        {
            DifficultyLabel label = Find<DifficultyLabel>();
            return label != null && label.GetComponent<TMPro.TMP_Text>().text == level.ToString().ToUpperInvariant();
        }),
        S("orb speed scaled", 20f, () =>
        {
            foreach (EnemyBulletController2D b in Object.FindObjectsByType<EnemyBulletController2D>())
            {
                if (!b.name.StartsWith("DotCyan")) continue;
                // 1페이즈 원형 탄 속도 3.5 × 난이도 배율
                float expected = 3.5f * bulletSpeed;
                Log($"orb speed {b.CurrentSpeed:F2}, expected {expected:F2}");
                if (Mathf.Abs(b.CurrentSpeed - expected) > 0.05f) throw new Exception("orb speed not scaled");
                return true;
            }
            return false;
        }),
        S("spell time runs out -> phase 2 without a bonus", 4f, () => Find<Boss>().PhaseIndex == 1 && ScoreKeeper.SpellsFaced == 1, () => SetSpellTime(0.3f)),
        Check("a timed-out spell is not captured and health drops to the next phase", () =>
            ScoreKeeper.SpellsCaptured == 0 && Find<Boss>().GetHealthPercent() < 0.67f, () => $"{Find<Boss>().GetHealthPercent():F2}"),
        S("phase 3", 8f, () =>
        {
            DamageBossTo(0.3f);
            return Find<Boss>().PhaseIndex == 2;
        }),
        Wait(5f),
        Capture("boss_" + level.ToString().ToLowerInvariant()),
        S("game over", 5f, () => GameOverManager.IsShowing, () => Find<PlayerHealth>().Kill()),
        Wait(2f),
        Check("RETRY is preselected", () => SelectedName() == "RetryButton", SelectedName),
        Capture("gameover"),
        // 죽은 플레이어는 꺼져 있으므로, 다시 찾아지면 스테이지가 새로 시작된 것
        S("RETRY restarts the stage", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null,
            () => Press(Key.Enter)),
        WaitGameplayStart(),
        Check("RETRY keeps the difficulty", () => Difficulty.Current == level && Find<Boss>().maxHealth == Mathf.RoundToInt(bossHealth), () => Difficulty.Current.ToString()),
        CheckHearts("RETRY restores hearts", hearts),
    };

    /// <summary>보스 탄만 남기고 페이즈마다 60초(게임 시간)씩 봇이 피하게 해 피격 횟수를 잰다</summary>
    const float DodgeSeconds = 240f; // 페이즈마다 재는 게임 시간 (10배속이라 실제로는 24초)

    static List<Step> DodgeScenario()
    {
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<Boss>() != null && Find<PlayerHealth>() != null && Find<EnemySpawner2D>() != null),
            WaitGameplayStart(),
            S("boss enters", 30f, () => Find<Boss>() != null && Find<Boss>().HasEntered(), () =>
            {
                vars["hits"] = 0;
                Find<PlayerHealth>().invincibleTime = 0f;   // 맞는 횟수를 모두 세기 위해
                Find<PlayerHealth>().Damaged += _ => vars["hits"] = (int)vars["hits"] + 1;
                Find<PlayerShooting>().enabled = false;
                Find<EnemySpawner2D>().enabled = false;
                foreach (Enemy e in Object.FindObjectsByType<Enemy>()) Object.Destroy(e.gameObject);
                DodgeBot.Reset();
                // 판정 크기 실험용: 환경 변수로 기체 판정 반지름(월드)을 바꿔 봄
                string radius = Environment.GetEnvironmentVariable("DODGE_RADIUS");
                if (!string.IsNullOrEmpty(radius))
                {
                    var circle = Find<PlayerController>().GetComponent<CircleCollider2D>();
                    circle.radius = float.Parse(radius, System.Globalization.CultureInfo.InvariantCulture) / circle.transform.lossyScale.x;
                }
            }),
        };
        float[] health = { 1f, 0.6f, 0.3f };
        for (int i = 0; i < health.Length; i++)
        {
            int phase = i;
            list.Add(S($"dodge phase {phase + 1}", 60f, () =>
            {
                Boss boss = Find<Boss>();
                if (boss.PhaseIndex < phase) { DamageBossTo(health[phase]); vars["t0"] = Time.time; vars["hits"] = 0; }
                if (SpellCard.Current != null) SetSpellTime(30f);
                DodgeBot.Tick(Find<PlayerController>());
                HeartsField.SetValue(Find<PlayerHealth>(), 1000);   // 무적이 없어 한 번에 여러 발 맞아도 끝나지 않게
                if (Time.time - (float)vars["t0"] < DodgeSeconds) return false;
                Log($"DODGE {Difficulty.Current} phase {phase + 1}: {(int)vars["hits"] * 60f / DodgeSeconds:F1} hits / 60s (fps {1f / Time.unscaledDeltaTime:F0})");
                return true;
            }, () => { Time.timeScale = 10f; vars["t0"] = Time.time; vars["hits"] = 0; }));
        }
        list.Add(S("restore time", 1f, () => { Time.timeScale = 1f; return true; }));
        return list;
    }

    const float PlaySpeed = 5f;

    static List<Step> PlayScenario()
    {
        // PLAY_WEAPON: 처음부터 그 무기로 시작 / PLAY_PICK=new: 업그레이드 대신 매번 새 무기로 바꿈 (밸런스 비교)
        string fixedWeapon = Environment.GetEnvironmentVariable("PLAY_WEAPON");
        var list = new List<Step>
        {
            S("skip story", 20f, () =>
            {
                vars["pick"] = Environment.GetEnvironmentVariable("PLAY_PICK") == "new" ? 0 : 1;
                if (StoryIntroManager.IsPlaying && !held.Contains(Key.Escape)) Press(Key.Escape);
                return !StoryIntroManager.IsPlaying && Find<GameManager>() != null && StepTime > 1f;
            }),
        };
        foreach (string stage in new[] { "Stage1", "Stage2", "Stage3", "BossStage" })
        {
            string scene = stage;
            list.Add(S(scene + " starts", 20f, () => SceneManager.GetActiveScene().name == scene && Find<PlayerHealth>() != null));
            list.Add(WaitGameplayStart());
            list.Add(S("play " + scene, 100f, () =>
            {
                bool over = scene == "BossStage" ? BossGameManager.IsBossDefeated : GameManager.IsStageCleared;
                PlayerController player = Find<PlayerController>();
                if (player != null)
                {
                    PlayerShooting gun = player.GetComponent<PlayerShooting>();
                    vars["levelSum"] = (float)vars["levelSum"] + gun.WeaponLevel * Time.deltaTime;
                    vars["most"] = Mathf.Max((int)vars["most"], EnemyBulletController2D.ActiveCount);
                    vars["frames"] = (float)vars["frames"] + 1f;
                    // 스펠카드마다 걸린 시간
                    SpellCard spell = SpellCard.Current;
                    if (spell != null) { vars["spell"] = spell.name; vars["spellTime"] = spell.timeLimit - spell.TimeLeft; }
                    else if ((string)vars["spell"] != "") { vars["spells"] += $"{vars["spell"]} {vars["spellTime"]:F0}s "; vars["spell"] = ""; }
                    // 라운드마다 한창 싸우는 장면을 몇 장 저장
                    int shot = (int)((Time.time - (float)vars["t0"]) / 9f);
                    if (shot > (int)vars["shot"]) { vars["shot"] = shot; TestCapture.Save($"play_{Difficulty.Current}_{scene}_{shot}"); }
                    if (!over) PlayStep(player);
                }
                if (!over) { if (Time.timeScale == 1f) Time.timeScale = PlaySpeed; return false; }
                Time.timeScale = 1f;
                float seconds = Time.time - (float)vars["t0"];
                Log($"PLAY {Difficulty.Current} {scene} [{vars["gun"]}]: {seconds:F0}s, hits {vars["hits"]}, avg gun {(float)vars["levelSum"] / seconds:F1}, spells {ScoreKeeper.SpellsCaptured}/{ScoreKeeper.SpellsFaced} ({vars["spells"]}), rank {ScoreKeeper.Grade.Letter}, coins {ScoreKeeper.Coins}, specials {ScoreKeeper.StageSpecials}, score {ScoreKeeper.Score}, max combo {ScoreKeeper.MaxCombo}, graze {ScoreKeeper.Graze}, most bullets {vars["most"]}, fps {vars["frames"]:F0}/{(seconds / PlaySpeed):F0}s");
                return true;
            }, () =>
            {
                vars["hits"] = 0; vars["t0"] = Time.time; vars["levelSum"] = 0f; vars["special"] = 0f;
                vars["spell"] = ""; vars["spells"] = "";
                vars["most"] = 0; vars["frames"] = 0f; vars["shot"] = 0;
                DodgeBot.Reset();
                PlayerShooting shooting = Find<PlayerShooting>();
                if (!string.IsNullOrEmpty(fixedWeapon) && scene == "Stage1") shooting.SetWeapon((WeaponType)Enum.Parse(typeof(WeaponType), fixedWeapon));
                vars["gun"] = $"{shooting.Weapon} {shooting.Mark}";
                Find<PlayerHealth>().Damaged += _ => vars["hits"] = (int)vars["hits"] + 1;
                MakePlayerTough();
                Time.timeScale = PlaySpeed;
            }));
        }
        return list;
    }

    /// <summary>봇의 한 프레임: 가까운 아이템 → 가장 가까운 적의 아래 순으로 자리를 정하고, 필살기는 모이면 바로 씀</summary>
    static void PlayStep(PlayerController player)
    {
        Vector2 p = player.transform.position;
        Vector2? goal = null;
        float best = 6f;
        foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>())
        {
            float d = Vector2.Distance(p, item.transform.position);
            if (d < best) { best = d; goal = item.transform.position; }
        }
        if (goal == null)
        {
            best = float.MaxValue;
            foreach (Enemy e in Object.FindObjectsByType<Enemy>())
            {
                if (!e.IsAlive || e.transform.position.y < p.y + 2f || e.transform.position.y > Playfield.Top) continue;
                float d = Mathf.Abs(e.transform.position.x - p.x);
                if (d < best) { best = d; goal = new Vector2(e.transform.position.x, Mathf.Lerp(Playfield.Bottom, Playfield.Top, 0.17f)); }
            }
            Boss boss = Find<Boss>();
            if (boss != null && goal == null) goal = new Vector2(boss.transform.position.x, Mathf.Lerp(Playfield.Bottom, Playfield.Top, 0.17f));
        }
        // 덜 맞히는 봇: 정해진 비율의 시간 동안 적에게서 벗어난 자리를 잡음
        if (goal != null && vars.TryGetValue("miss", out object miss))
        {
            if (Time.time > (float)vars["missUntil"]) { vars["missUntil"] = Time.time + 1.1f; vars["missBy"] = UnityEngine.Random.value < (float)miss ? (UnityEngine.Random.value < 0.5f ? -1.8f : 1.8f) : 0f; }
            goal = goal.Value + Vector2.right * (float)vars["missBy"];
        }
        DodgeBot.Goal = goal;
        DodgeBot.Tick(player);
        // 스펠카드 동안에는 보너스를 노리고 아끼다가, 맞아서 놓친 뒤에만 씀
        if ((SpellCard.Current == null || SpellCard.Current.Failed) && player.GetComponent<PlayerSpecialEnergy>().hasEnergy && Time.time - (float)vars["special"] > 3f)
        {
            vars["special"] = Time.time;
            Press(Key.Space);
        }
    }

    /// <summary>탄에 맞힘. hold = 필살기로 하트를 지킬 수 있는 시간 (화면을 찍는 동안 끝나지 않게 늘릴 수 있음)</summary>
    static void HitPlayer(float hold)
    {
        PlayerHealth player = Find<PlayerHealth>();
        float normal = player.lastChanceTime;
        player.lastChanceTime = hold;
        player.TakeDamage(1);
        player.lastChanceTime = normal;
    }

    /// <summary>맞은 직후 눌러야 할 버튼이 기체 옆, 플레이 영역 안에 떠 있는지</summary>
    static Step CheckPrompt(string picture) => Check($"{picture} shows beside the ship", () =>
    {
        LastChancePrompt prompt = Find<LastChancePrompt>();
        if (prompt == null) return false;
        Bounds b = prompt.GetComponent<SpriteRenderer>().bounds;
        Vector3 ship = Find<PlayerController>().transform.position;
        return prompt.GetComponent<SpriteRenderer>().sprite.name.StartsWith(picture) && b.min.x > Playfield.Left && b.max.x < Playfield.Right &&
            (b.min.x > ship.x + 0.4f || b.max.x < ship.x - 0.4f) && Mathf.Abs(b.center.y - ship.y) < 0.1f;
    }, () => Find<LastChancePrompt>() is { } p ? $"{p.GetComponent<SpriteRenderer>().sprite.name} {p.GetComponent<SpriteRenderer>().bounds}" : "no prompt");

    static List<Step> Stage1Scenario() => new List<Step>
    {
        S("story starts", 10f, () => StoryIntroManager.IsPlaying),
        CheckVoice("story1"),
        Wait(1.2f),
        Capture("story"),
        Check("ship waits below the screen during the story", () => RoundIntroManager.IsPlaying &&
            Find<PlayerController>().Locked && Find<PlayerController>().transform.position.y < Playfield.Bottom - 1f,
            () => $"intro={RoundIntroManager.IsPlaying}, y={Find<PlayerController>().transform.position.y:F2}, bottom={Playfield.Bottom:F2}"),
        S("Esc skips story", 4f, () => !StoryIntroManager.IsPlaying, () => Press(Key.Escape)),
        S("ship flies in without freezing the game", 3f, () => Time.timeScale == 1f && RoundIntroManager.IsPlaying &&
            Find<PlayerController>().transform.position.y > Playfield.Bottom + 0.5f),
        Capture("round_enter"),
        Check("no shooting during the intro", () => Object.FindObjectsByType<PlayerBulletController2D>().Length == 0),
        S("round title shows", 3f, () => Find<RoundBanner>() != null && Find<RoundBanner>().GetComponent<CanvasGroup>().alpha > 0.99f),
        CheckVoice("round1"),
        CheckMusic("InGame"),
        Wait(0.2f),
        Capture("round"),
        // 가만히 서서 하는 하트·아이템 확인이 끝날 때까지 적이 나오지 않게 (아래 setup에서 다시 켬)
        S("hold the enemies back", 1f, () => { Find<EnemySpawner2D>().enabled = Find<ItemSpawner2D>().enabled = false; return true; }),
        WaitGameplayStart(),
        Check("ship is at the start position and controllable", () =>
        {
            PlayerController pc = Find<PlayerController>();
            Vector2 start = Playfield.FromNormalized(Find<PlayerSpawner>().startPosition);
            return !pc.Locked && Vector2.Distance(pc.transform.position, start) < 0.3f;
        }, () => Find<PlayerController>().transform.position.ToString()),
        S("round title goes away by itself", 4f, () => Find<RoundBanner>() == null),
        CheckHearts("NORMAL starts with 3 hearts", 3),
        Check("a round starts with one laser ready", () => Find<PlayerShooting>().IsSpecialReady && Find<PlayerSpecialEnergy>().hasEnergy),
        // 맞은 직후 아주 짧은 틈에 필살기를 쓰면 하트를 지킴
        Check("the moment to save the heart lasts 0.3 seconds", () => Mathf.Approximately(Find<PlayerHealth>().lastChanceTime, 0.3f), () => Find<PlayerHealth>().lastChanceTime.ToString()),
        S("a hit with a laser ready is held for a moment", 1f, () => Find<PlayerHealth>().IsHitPending && Find<PlayerHealth>().Hearts == 3,
            () => HitPlayer(hold: 5f)),
        Wait(0.2f),
        CheckPrompt("PromptKey"),
        Capture("last_chance"),
        S("using the laser in that moment saves the heart", 2f, () => Find<PlayerShooting>().IsLaserFiring && !Find<PlayerHealth>().IsHitPending, () => Press(Key.Space)),
        Wait(0.35f),
        Capture("saved"),
        Check("the prompt goes away after saving", () => Find<LastChancePrompt>() == null),
        S("laser ends with all hearts", 4f, () => !Find<PlayerShooting>().IsLaserFiring && Find<PlayerHealth>().Hearts == 3 && !Find<PlayerHealth>().IsInvulnerable),
        S("moving with a gamepad", 1f, () => GameInput.UsingGamepad, () =>
        {
            vars["pad"] = InputSystem.AddDevice<Gamepad>("TestPad");
            InputSystem.QueueStateEvent((Gamepad)vars["pad"], new GamepadState { leftStick = new Vector2(1f, 0f) });
        }),
        S("the prompt names the gamepad button", 1f, () => Find<PlayerHealth>().IsHitPending, () =>
        {
            InputSystem.QueueStateEvent((Gamepad)vars["pad"], new GamepadState());
            SetSpecial(true);
            HitPlayer(hold: 0.3f);
            vars["hit"] = Time.time;
        }),
        CheckPrompt("PromptPad"),
        S("without the laser the heart is lost", 2f, () => Find<PlayerHealth>().Hearts == 2 && !Find<PlayerHealth>().IsHitPending),
        Check("after about 0.3 seconds", () => Time.time - (float)vars["hit"] is > 0.29f and < 0.45f, () => $"{Time.time - (float)vars["hit"]:F2}"),
        S("the missed prompt fades away", 1f, () => Find<LastChancePrompt>() == null, () => InputSystem.RemoveDevice((Gamepad)vars["pad"])),
        S("back to the keyboard", 1f, () => !GameInput.UsingGamepad, () => Press(Key.LeftArrow)),
        S("ready for the next checks", 4f, () => !Find<PlayerHealth>().IsInvulnerable, () =>
        {
            SetSpecial(false);
            Find<PlayerHealth>().GainHeart();
        }),
        S("a hit costs exactly one heart", 1f, () => Find<PlayerHealth>().Hearts == 2, () => Find<PlayerHealth>().TakeDamage(5)),
        Check("invulnerable right after a hit", () =>
        {
            PlayerHealth p = Find<PlayerHealth>();
            p.TakeDamage(5);
            return p.IsInvulnerable && p.Hearts == 2 && VisibleHearts() == 2;
        }),
        Wait(0.35f),
        Capture("hit"),
        S("invulnerability ends", 4f, () => !Find<PlayerHealth>().IsInvulnerable),
        S("heart item shows", 2f, () => StepTime > 0.6f, () =>
            Object.Instantiate(Find<ItemSpawner2D>().heartItemPrefab, Playfield.FromNormalized(0.5f, 0.42f), Quaternion.identity)),
        Capture("heart_item"),
        S("items drift down by themselves", 2f, () => Object.FindObjectsByType<SpecialItem>()[0].Anchor.y < Mathf.Lerp(Playfield.Bottom, Playfield.Top, 0.42f) - 0.6f),
        S("flying above the line collects every item", 4f, () => Object.FindObjectsByType<SpecialItem>().Length == 0 && Find<PlayerHealth>().Hearts == 3, () =>
        {
            Object.Instantiate(Find<ItemSpawner2D>().weaponItemPrefab, Playfield.FromNormalized(0.1f, 0.3f), Quaternion.identity);
            Find<PlayerController>().transform.position = Playfield.FromNormalized(0.8f, ItemLine.NormalizedHeight + 0.05f);
        }),
        S("clear items", 2f, () => Object.FindObjectsByType<SpecialItem>().Length == 0, () =>
        {
            Find<PlayerController>().transform.position = Playfield.FromNormalized(Find<PlayerSpawner>().startPosition);
            HeartsField.SetValue(Find<PlayerHealth>(), 2);
            foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>()) Object.Destroy(item.gameObject);
        }),
        S("touching an item with a wing is enough", 2f, () => Find<PlayerHealth>().Hearts == 3 && Object.FindObjectsByType<SpecialItem>().Length == 0,
            () => Object.Instantiate(Find<ItemSpawner2D>().heartItemPrefab, Find<PlayerController>().transform.position + Vector3.right * 0.65f, Quaternion.identity)),
        S("remember score", 1f, () => { vars["score"] = ScoreKeeper.Score; return true; }),
        PickHeart("a heart at full life does not go above the maximum", 3),
        CheckHearts("HUD shows 3 hearts", 3),
        Check("the extra heart becomes score", () => ScoreKeeper.Score >= (int)vars["score"] + 300, () => $"{vars["score"]} -> {ScoreKeeper.Score}"),
        Check("no heart drops at full life", () =>
        {
            // 앞 단계와 이 단계 사이에 적 탄에 맞았을 수 있으므로 하트를 채우고 확인
            int before = Find<PlayerHealth>().Hearts;
            HeartsField.SetValue(Find<PlayerHealth>(), 3);
            float rate = DropRate(SpecialItem.ItemType.Heart);
            vars["rate"] = $"hearts were {before}, rate at full life {rate:P1}";
            return rate == 0f;
        }, () => (string)vars["rate"]),
        Check("hearts drop after losing one", () =>
        {
            HeartsField.SetValue(Find<PlayerHealth>(), 2);
            float rate = DropRate(SpecialItem.ItemType.Heart);
            HeartsField.SetValue(Find<PlayerHealth>(), 3);
            vars["rate"] = rate;
            return Mathf.Abs(rate - Difficulty.Settings.heartChance) < 0.1f;
        }, () => $"{vars["rate"]:P0}"),
        Check("lightning is very rare, and never drops while the special is ready", () =>
        {
            PlayerShooting gun = Find<PlayerShooting>();
            float before = DropRate(SpecialItem.ItemType.Lightning);
            gun.EnableSpecialAttack();
            float held = DropRate(SpecialItem.ItemType.Lightning);
            SetSpecial(false);
            vars["rate"] = $"empty {before:P1}, held {held:P1}";
            return before > 0.002f && before < 0.08f && held == 0f;
        }, () => (string)vars["rate"]),
        // 코인을 모으면 필살기가 참. 지운 탄에서 나온 조각은 점수만
        S("score pieces do not charge the special", 3f, () => ScoreGem.ActiveCount == 0 && StepTime > 0.3f && Find<PlayerSpecialEnergy>().Coins == 0 && !Find<PlayerShooting>().IsSpecialReady,
            () => { for (int i = 0; i < 6; i++) ScoreGem.FromBullet(Find<PlayerController>().transform.position); }),
        S("half the coins fill half the gauge", 4f, () => ScoreGem.ActiveCount == 0 && Find<PlayerSpecialEnergy>().Coins == PlayerSpecialEnergy.CoinsNeeded / 2 && !Find<PlayerShooting>().IsSpecialReady,
            () => ScoreGem.Burst(Find<PlayerController>().transform.position, PlayerSpecialEnergy.CoinsNeeded / 2)),
        Wait(0.8f),
        Capture("coin_gauge"),
        S("enough coins ready the special", 4f, () => Find<PlayerShooting>().IsSpecialReady && Find<PlayerSpecialEnergy>().hasEnergy,
            () => ScoreGem.Burst(Find<PlayerController>().transform.position, PlayerSpecialEnergy.CoinsNeeded - Find<PlayerSpecialEnergy>().Coins)),
        S("using it empties the gauge", 5f, () => !Find<PlayerShooting>().IsLaserFiring && StepTime > 0.5f && Find<PlayerSpecialEnergy>().Coins == 0 && !Find<PlayerShooting>().IsSpecialReady, () => Press(Key.Space)),
        // 저속 이동: 피격 판정 고리가 나타나고 느려짐
        S("Shift slows the ship and shows the hitbox", 2f, () =>
        {
            HitboxMarker m = Find<HitboxMarker>();
            return Find<PlayerController>().Focused && m.ring.color.a > 0.8f && StepTime > 0.4f;
        }, () => Hold(Key.LeftShift, true)),
        Capture("focus"),
        S("releasing Shift goes back to normal", 2f, () => !Find<PlayerController>().Focused && !Find<HitboxMarker>().ring.enabled, () => Hold(Key.LeftShift, false)),
        Check("hitbox dot matches the real hitbox", () =>
        {
            float radius = Find<PlayerController>().GetComponent<CircleCollider2D>().bounds.extents.x;
            float shown = Find<HitboxMarker>().dot.bounds.extents.x;
            vars["rate"] = $"hitbox {radius:F3}, dot {shown:F3}";
            return shown > radius * 0.9f && shown < radius * 1.6f;
        }, () => (string)vars["rate"]),
        S("setup", 1f, () =>
        {
            Find<ItemSpawner2D>().enabled = true;
            Find<EnemySpawner2D>().enabled = true;
            // 확인이 끝나기 전에 자동 사격으로 적이 다 떨어지지 않게
            AddWave("Enemy", 30);
            MakePlayerTough();
            vars["hp0"] = Find<PlayerHealth>().Hearts;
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
                if (e.IsEntering || e is SwarmEnemy || e is ChargerEnemy) continue;   // 훑고 지나가는 적은 제외
                Vector3 p = e.transform.position;
                if (!Playfield.Bounds.Contains(p) || p.y < Playfield.Bounds.center.y) { vars["bad"] = $"{e.name} at {p}"; return false; }
            }
            return true;
        }, () => vars.TryGetValue("bad", out object v) ? (string)v : ""),
        Capture("combat"),
        S("enemy bullet hits player", 40f, () =>
        {
            SteerPlayerUnderEnemy();
            return Find<PlayerHealth>().Hearts < (int)vars["hp0"];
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
            if (laser == null || laser.Head < 5f) return false;
            vars["laserUp"] = laser.transform.right.y;
            vars["laserHalf"] = laser.hitHalfWidth;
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
            return count < 60;
        }, () => $"{vars["bullets"]} player bullet objects exist"),
        S("all enemies destroyed -> round clear", 60f, () =>
        {
            if (GameManager.IsStageCleared) return true;
            EnemySpawner2D spawner = Find<EnemySpawner2D>();
            Rush(spawner);
            foreach (Enemy e in Object.FindObjectsByType<Enemy>())
                if (e.IsAlive) e.TakeDamage(999);
            return false;
        }, () =>
        {
            GameManager gm = GameManager.instance;
            gm.totalEnemies = gm.totalEnemies - gm.RemainingEnemies + 1;   // 하나만 더 잡으면 클리어
        }),
        Check("round clear: safe, no shooting, no pause", () =>
        {
            PlayerHealth p = Find<PlayerHealth>();
            vars["carried"] = p.Hearts;
            p.TakeDamage(1);
            return p.IsInvulnerable && p.Hearts == (int)vars["carried"] && GameFlow.InCutscene && EnemyBulletController2D.ActiveCount == 0;
        }),
        Wait(0.6f),
        Capture("round_clear"),
        S("weapon selection opens", 5f, () => WeaponSelect.Current != null && WeaponSelect.Current.CanPick && StepTime > 1.2f),
        Check("the middle card upgrades the current weapon, the others are new", () =>
        {
            IReadOnlyList<WeaponOffer> o = WeaponSelect.Current.Offered;
            vars["offer"] = $"{o[0].type} {o[0].mark}, {o[1].type} {o[1].mark}, {o[2].type} {o[2].mark}";
            return o.Count == 3 && o[1].kind == OfferKind.Upgrade && o[1].type == WeaponType.Vulcan && o[1].mark == 2 &&
                   o[0].kind == OfferKind.New && o[2].kind == OfferKind.New && o[0].type != o[2].type && o[0].type != WeaponType.Vulcan && o[2].type != WeaponType.Vulcan &&
                   o[0].mark == 1 && o[2].mark == 1 && SelectedName() == "Card2" && Cursor.visible;
        }, () => $"{vars["offer"]}, selected {SelectedName()}"),
        Capture("weapon_select"),
        S("right arrow moves to the next card", 2f, () => SelectedName() == "Card3", () => Press(Key.RightArrow)),
        Wait(0.3f),
        S("Enter picks the weapon", 3f, () => Find<PlayerShooting>().Weapon == (WeaponType)vars["picked"], () =>
        {
            vars["picked"] = WeaponSelect.Current.Offered[2].type;
            Press(Key.Enter);
        }),
        S("ship gathers and launches upward", 6f, () => MultiBackgroundScroll.SpeedMultiplier > 3f),
        Capture("launch"),
        S("ship leaves over the top", 3f, () => SceneManager.GetActiveScene().name == "Stage1" &&
            Find<PlayerController>().transform.position.y > Playfield.Top),
        S("Stage2 loads", 5f, () => SceneManager.GetActiveScene().name == "Stage2" && Find<PlayerHealth>() != null),
        S("ship flies in again", 5f, () => RoundIntroManager.IsPlaying &&
            Find<PlayerController>().transform.position.y > Playfield.Bottom + 0.8f),
        Wait(0.35f),
        Capture("round2"),
        WaitGameplayStart(),
        CheckHearts("the next round starts with full hearts", 3),
        Check("the new weapon carries over", () => Find<PlayerShooting>().Weapon == (WeaponType)vars["picked"] && Find<PlayerShooting>().Mark == 1, () => Find<PlayerShooting>().Weapon.ToString()),
        Wait(1.5f),
        Capture("round2_play"),
        S("game over", 5f, () => GameOverManager.IsShowing, () => Find<PlayerHealth>().Kill()),
        S("RETRY restarts Stage2", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null,
            () => { vars.Remove("keepAlive"); Find<GameOverManager>().Retry(); }),
        WaitGameplayStart(),
        CheckHearts("RETRY goes back to 3 hearts", 3),
        Check("RETRY keeps the weapon", () => Find<PlayerShooting>().Weapon == (WeaponType)vars["picked"], () => Find<PlayerShooting>().Weapon.ToString()),
    };

    /// <summary>새 적 3종의 움직임과 부딪힘, 총 강화 단계, 점수·콤보 (Stage2에서 원래 적은 꺼 두고 하나씩)</summary>
    static List<Step> EnemiesScenario() => new List<Step>
    {
        S("scene ready", 10f, () => Find<GameManager>() != null && Find<PlayerHealth>() != null),
        WaitGameplayStart(),
        CheckMusic("Round2"),
        CheckVoice("round2"),
        S("setup", 1f, () =>
        {
            Find<EnemySpawner2D>().enabled = false;
            Find<ItemSpawner2D>().enabled = false;
            Find<PlayerShooting>().enabled = false;
            GameManager.instance.totalEnemies = 1000;
            ClearEnemies();
            // 이미 쏜 총알이 남아 있으면 곧 나올 체력 1짜리 편대기를 맞힘
            foreach (PlayerBulletController2D b in Object.FindObjectsByType<PlayerBulletController2D>()) Pool.Despawn(b.gameObject);
            Find<PlayerController>().transform.position = Playfield.FromNormalized(0.5f, 0.13f);
            return true;
        }),

        // 편대형
        S("swarm wave comes in one line", 4f, () =>
        {
            SwarmEnemy[] swarm = Object.FindObjectsByType<SwarmEnemy>();
            int inside = 0;
            foreach (SwarmEnemy e in swarm) if (!e.IsEntering) inside++;
            if (swarm.Length > 0 && swarm.Length < 6 && !vars.ContainsKey("swarmLost"))
            {
                vars["swarmLost"] = true;
                Log($"lost a drone after {StepTime:F2}s, player bullets in flight: {Object.FindObjectsByType<PlayerBulletController2D>().Length}");
            }
            return swarm.Length == 6 && inside >= 5;
        }, () =>
        {
            // 앞장선 기체와 부딪혀 수가 줄지 않도록 구석에서 기다림
            Find<PlayerController>().transform.position = new Vector3(Playfield.Left + 0.5f, Playfield.Bottom + 0.5f, 0f);
            EnemySpawner2D spawner = Find<EnemySpawner2D>();
            spawner.enabled = true;
            spawner.waves = new[] { new EnemyWave { prefab = LoadPrefab("EnemySwarm"), count = 6, delay = 0f } };
            typeof(EnemySpawner2D).GetField("waveIndex", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(spawner, 0);
            typeof(EnemySpawner2D).GetField("spawnedInWave", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(spawner, 0);
            typeof(EnemySpawner2D).GetField("timer", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(spawner, 0f);
        }),
        S("drones shoot on the way down", 4f, () => CountBullets("DotBlue") >= 3),
        Capture("enemy_swarm"),
        S("swarm comes back after leaving below", 10f, () =>
        {
            bool top = false;
            foreach (SwarmEnemy e in Object.FindObjectsByType<SwarmEnemy>())
            {
                if (e.transform.position.y < Playfield.Bounds.center.y) vars["swarmLow"] = true;
                if (e.transform.position.y > Playfield.Bounds.center.y + 3f) top = true;
            }
            return vars.ContainsKey("swarmLow") && top && Object.FindObjectsByType<SwarmEnemy>().Length >= 5;
        }, () => Find<PlayerController>().transform.position = new Vector3(Playfield.Left + 0.5f, Playfield.Bottom + 0.5f, 0f)),
        S("ramming a drone costs one heart and destroys it", 5f, () =>
        {
            var drone = (SwarmEnemy)vars["drone"];
            if (drone && drone.transform.position.y < Playfield.Top - 1f) Find<PlayerController>().transform.position = drone.transform.position + Vector3.down * 0.2f;
            return !drone && Find<PlayerHealth>().Hearts == (int)vars["hearts"] - 1;
        }, () =>
        {
            ClearEnemies();
            vars["hearts"] = Find<PlayerHealth>().Hearts;
            vars["drone"] = Spawn<SwarmEnemy>("EnemySwarm", 0.5f, 1.1f);
        }),
        CheckVoice("round2", 0.5f),

        // 돌진형
        S("charger warns with an aim line", 6f, () => ((ChargerEnemy)vars["charger"]).aimLine.enabled, () =>
        {
            ClearEnemies();
            Find<PlayerController>().transform.position = Playfield.FromNormalized(0.62f, 0.15f);
            vars["charger"] = Spawn<ChargerEnemy>("EnemyCharger", 0.4f, 1.1f);
        }),
        Wait(0.3f),
        Capture("enemy_charger"),
        S("charger dashes down fast", 2f, () =>
        {
            float y = ((ChargerEnemy)vars["charger"]).transform.position.y;
            // 부딪히면 화면의 탄이 지워지므로 돌진하는 동안 가장 많았던 수를 기억
            vars["trail"] = Mathf.Max((int)vars["trail"], CountBullets("DotGreen"));
            if (y > Playfield.Bounds.center.y) { vars["dashStart"] = Time.time; return false; }
            return y < Playfield.Bottom + 1f && Time.time - (float)vars["dashStart"] < 0.8f;
        }, () => { vars["dashStart"] = Time.time; vars["trail"] = 0; }),
        Capture("enemy_charger_dash"),
        Check("charger leaves bullets along its path", () => (int)vars["trail"] >= 6, () => vars["trail"].ToString()),
        S("charger returns to the top", 4f, () => ((ChargerEnemy)vars["charger"]).transform.position.y > Playfield.Top - 2.6f),

        // 중장갑형
        S("heavy fires a fan", 8f, () => CountBullets("RiceViolet") >= 9, () =>
        {
            ClearEnemies();
            Find<PlayerController>().transform.position = new Vector3(Playfield.Left + 0.5f, Playfield.Bottom + 0.5f, 0f);
            vars["heavy"] = Spawn<HeavyEnemy>("EnemyHeavy", 0.5f, 1.12f);
            ShieldPlayer(60f);   // 서 있기만 하는 기체가 쓰러져 게임이 멈추지 않게, 적의 공격만 보는 동안 보호
        }),
        S("heavy fires a ring", 8f, () => CountBullets("DotPink") >= 30),
        Wait(0.5f),
        Capture("enemy_heavy"),
        S("heavy drops a weapon item", 2f, () =>
        {
            foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>())
                if (item.type == SpecialItem.ItemType.WeaponUp) { Object.Destroy(item.gameObject); return true; }
            return false;
        }, () => ((HeavyEnemy)vars["heavy"]).TakeDamage(999)),
        S("clear", 2f, () => Object.FindObjectsByType<SpecialItem>().Length == 0 && EnemyBulletController2D.ActiveCount == 0, ClearEnemies),

        // 기본 적의 탄막
        S("fighter fires aimed bursts", 6f, () => CountBullets("RiceRed") >= 5, () => Spawn<Enemy>("Enemy", 0.5f, 1.1f)),
        S("bomber fires rings", 6f, () => CountBullets("DotCyan") >= BulletPatterns.Scale(((Enemy)vars["bomber"]).shotCount), () => { ClearEnemies(); vars["bomber"] = Spawn<Enemy>("Enemy2_0", 0.5f, 1.1f); }),
        S("clear bullets", 2f, () => EnemyBulletController2D.ActiveCount == 0, () => { ClearEnemies(); ShieldPlayer(0f); }),

        // 탄 스치기
        S("grazing a bullet gives score without a hit", 3f, () => ScoreKeeper.Graze == (int)vars["graze"] + 1 && EnemyBulletController2D.ActiveCount == 0, () =>
        {
            Find<PlayerController>().transform.position = Playfield.FromNormalized(0.5f, 0.15f);
            vars["graze"] = ScoreKeeper.Graze;
            vars["hearts"] = Find<PlayerHealth>().Hearts;
            vars["score"] = ScoreKeeper.Score;
            BulletPatterns.Fire(LoadPrefab("DotPink"), Find<PlayerController>().transform.position + new Vector3(0.45f, 4f, 0f), BulletPatterns.Down, 6f);
        }),
        Check("graze did not cost a heart", () => Find<PlayerHealth>().Hearts == (int)vars["hearts"] && ScoreKeeper.Score > (int)vars["score"]),

        // 총 강화
        S("weapon back to level 1", 6f, () => !Find<PlayerHealth>().IsInvulnerable && Find<PlayerShooting>().WeaponLevel == 1, () =>
        {
            Find<PlayerController>().transform.position = Playfield.FromNormalized(0.5f, 0.15f);
            Find<PlayerHealth>().GainHeart();
            Find<PlayerHealth>().GainHeart();
        }),
        PickWeapon("weapon level 2", () => Find<PlayerShooting>().WeaponLevel == 2),
        PickWeapon("weapon level 3", () => Find<PlayerShooting>().WeaponLevel == 3),
        CheckVoice("weapon_max"),
        S("start shooting", 1f, () => { Find<PlayerShooting>().enabled = true; return true; }),
        Wait(0.5f),
        Capture("weapon3"),
        S("extra weapon item becomes score", 4f, () => ScoreKeeper.Score == (int)vars["score"] + 500, () =>
        {
            vars["score"] = ScoreKeeper.Score;
            Object.Instantiate(Find<ItemSpawner2D>().weaponItemPrefab, Find<PlayerController>().transform.position, Quaternion.identity);
        }),

        // 점수와 콤보
        S("combo raises the multiplier", 3f, () =>
        {
            foreach (Enemy e in Object.FindObjectsByType<Enemy>()) if (e.IsAlive) e.TakeDamage(999);
            return ScoreKeeper.Combo == 13 && ScoreKeeper.Multiplier == 3;
        }, () =>
        {
            Find<PlayerShooting>().enabled = false;
            ScoreKeeper.BeginStage(keepCombo: false);
            vars["score"] = ScoreKeeper.Score;
            for (int i = 0; i < 13; i++) Spawn<Enemy>("Enemy", 0.12f + 0.063f * i, 0.45f + 0.12f * (i % 3));
        }),
        // 100점 × (1배 4대 + 2배 7대 + 3배 2대)
        Check("score uses the multiplier", () => ScoreKeeper.Score - (int)vars["score"] == 100 * (4 + 7 * 2 + 2 * 3),
            () => (ScoreKeeper.Score - (int)vars["score"]).ToString()),
        S("popups and combo are visible", 2f, () => Object.FindObjectsByType<ScorePopup>().Length > 0 && Find<ScoreHud>().comboGroup.alpha > 0.9f),
        Capture("combo"),
        S("combo does not run out while the screen is empty", 6f, () => StepTime > 3.5f && ScoreKeeper.Combo == 13),
        S("combo runs out while enemies are alive", 6f, () => ScoreKeeper.Combo == 0, () =>
        {
            Find<PlayerController>().transform.position = Playfield.FromNormalized(0.5f, 0.15f);
            HeavyEnemy heavy = Spawn<HeavyEnemy>("EnemyHeavy", 0.5f, 1.12f);
            heavy.bulletPrefab = heavy.ringBullet = null;
        }),
        S("a hit breaks the combo", 2f, () => ScoreKeeper.Combo == 0 && StepTime > 0.5f, () =>
        {
            ClearEnemies();
            ScoreKeeper.AddKill(100, Vector3.zero);
            Find<PlayerHealth>().TakeDamage(1);
        }),
        Check("the hit takes one weapon level away and says so", () => Find<PlayerShooting>().WeaponLevel == 2 && PopupSays("POWER DOWN"), () => $"level {Find<PlayerShooting>().WeaponLevel}"),
        Capture("power_down"),
        PickWeapon("the weapon item gives the level back", () => Find<PlayerShooting>().WeaponLevel == 3),
        S("one more hit so the next round starts at level 2", 3f, () => Find<PlayerShooting>().WeaponLevel == 2 && StepTime > 0.5f, () =>
        {
            SetSpecial(false);
            InvincibleField.SetValue(Find<PlayerHealth>(), 0f);
            Find<PlayerHealth>().TakeDamage(1);
        }),
        Check("HUD shows the score", () => Find<ScoreHud>().bestText.text.Contains("BEST"), () => Find<ScoreHud>().scoreText.text),

        // 다음 라운드로 이어지고, 게임 오버 때 최고 점수가 저장되고, 다시 시작하면 되돌아감
        S("round clear adds the bonus", 8f, () =>
        {
            foreach (Enemy e in Object.FindObjectsByType<Enemy>()) if (e.IsAlive) e.TakeDamage(999);
            return GameManager.IsStageCleared && ScoreKeeper.Score > (int)vars["score"] + 200;
        }, () =>
        {
            vars["score"] = ScoreKeeper.Score;
            GameManager gm = GameManager.instance;
            gm.totalEnemies = gm.totalEnemies - gm.RemainingEnemies + 1;
            Spawn<Enemy>("Enemy", 0.5f, 0.6f);
        }),
        Wait(0.9f),
        Capture("round_bonus"),
        S("the middle card gives the next grade of the same weapon", 6f, () => WeaponSelect.Current == null && vars.ContainsKey("offers") &&
            Find<PlayerShooting>().Weapon == WeaponType.Vulcan && Find<PlayerShooting>().Mark == 2, () => vars["pick"] = 1),
        S("Stage3 keeps score and weapon", 15f, () => SceneManager.GetActiveScene().name == "Stage3" && Find<PlayerShooting>() != null &&
            Find<PlayerShooting>().WeaponLevel == 2 && Find<PlayerShooting>().Mark == 2 && ScoreKeeper.Score > (int)vars["score"] && (int)(vars["stageScore"] = ScoreKeeper.Score) > 0),
        Check("HUD shows the grade", () => Find<WeaponHud>().nameText.text == "VULCAN II", () => Find<WeaponHud>().nameText.text),
        WaitGameplayStart(),
        CheckMusic("Round3"),
        Capture("round3_bg"),
        S("game over saves the best score", 6f, () => GameOverManager.IsShowing && ScoreKeeper.BestFor(Difficulty.Current) == ScoreKeeper.Score && ScoreKeeper.Score > 0, () =>
        {
            ScoreKeeper.AddKill(100, Vector3.zero);
            Find<PlayerHealth>().Kill();
        }),
        CheckVoice("gameover"),
        CheckVoice("record", 8f),
        Wait(0.5f),
        Capture("gameover_score"),
        S("RETRY goes back to the score at the start of the round", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null &&
            ScoreKeeper.Score == (int)vars["stageScore"] && Find<PlayerShooting>().WeaponLevel == 2 && Find<PlayerShooting>().Mark == 2, () => Find<GameOverManager>().Retry()),
    };

    /// <summary>무기 6종 × 강화 3단계: 보스 아래에서 쏴서 초당 피해를 잰다</summary>
    static List<Step> WeaponsScenario(int from, int to)
    {
        const float seconds = 6f, speed = 3f;
        var health = typeof(Boss).GetField("currentHealth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var level = typeof(PlayerShooting).GetMethod("SetWeaponLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<Boss>() != null && Find<PlayerHealth>() != null && Find<EnemySpawner2D>() != null),
            WaitGameplayStart(),
            S("boss enters", 30f, () => Find<Boss>().HasEntered(), () =>
            {
                Find<EnemySpawner2D>().enabled = false;
                Find<ItemSpawner2D>().enabled = false;
                vars["dealt"] = 0f;
                Find<Boss>().Damaged += damage => vars["dealt"] = (float)vars["dealt"] + damage;
            }),
            S("stop the boss from attacking", 1f, () => { Find<Boss>().StopAllCoroutines(); EnemyBulletController2D.DespawnAll(); return true; }),
        };
        foreach (WeaponType type in (WeaponType[])Enum.GetValues(typeof(WeaponType)))
        {
            // 등급 I은 강화 1~3단계, 등급 II~IV는 강화 2단계에서, 마지막은 등급 IV 강화 3단계 (무한 모드의 기준)
            for (int l = 1; l <= PlayerShooting.MaxWeaponLevel + 4; l++)
            {
                if ((int)type < from || (int)type >= to) continue;
                WeaponType weapon = type;
                int mark = l <= 3 ? 1 : Mathf.Min(l - 2, 4);
                int gunLevel = l <= 3 ? l : l == 7 ? 3 : 2;
                list.Add(S($"{weapon} {mark} level {gunLevel}", 12f, () =>
                {
                    Boss boss = Find<Boss>();
                    health.SetValue(boss, (float)boss.maxHealth);
                    if (SpellCard.Current != null) SetSpellTime(30f);   // 시간 초과로 페이즈가 넘어가지 않게
                    float t = Time.time - (float)vars["t0"];
                    if (t < 0f) { vars["dealt"] = 0f; return false; }
                    string shot = $"weapon_{weapon}{mark}";
                    if ((gunLevel == 3 || mark > 1) && t > 0.4f && !vars.ContainsKey(shot)) { vars[shot] = true; TestCapture.Save(shot); }
                    if (t < seconds) return false;
                    Time.timeScale = 1f;
                    float dps = (float)vars["dealt"] / seconds;
                    Log($"DPS {weapon} {mark} L{gunLevel}: {dps:F1}");
                    if (dps < 3f) throw new Exception("weapon does almost no damage");
                    return true;
                }, () =>
                {
                    PlayerShooting gun = Find<PlayerShooting>();
                    gun.SetWeapon(weapon, mark);
                    level.Invoke(gun, new object[] { gunLevel });
                    gun.transform.position = Playfield.FromNormalized(0.5f, 0.2f);
                    foreach (PlayerBulletController2D b in Object.FindObjectsByType<PlayerBulletController2D>()) Pool.Despawn(b.gameObject);
                    vars["t0"] = Time.time + 1f;   // 첫 총알이 닿을 때까지는 빼고 잼
                    Time.timeScale = speed;
                }));
            }
        }
        return list;
    }

    static List<Step> ClearScenario(int from, int to)
    {
        const int rounds = 6;
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<PlayerHealth>() != null),
            WaitGameplayStart(),
            S("stop the endless waves", 1f, () => { Find<EndlessManager>().StopAllCoroutines(); Find<ItemSpawner2D>().enabled = false; ClearEnemies(); Endless.SetWave(20); return true; }),
        };
        var level = typeof(PlayerShooting).GetMethod("SetWeaponLevel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        for (int i = from * rounds; i < to * rounds; i++)
        {
            var weapon = (WeaponType)(i / rounds);
            int round = i % rounds;
            list.Add(S($"{weapon} round {round + 1}", 40f, () =>
            {
                SteerPlayerUnderEnemy();
                if (!Find<EnemySpawner2D>().Finished || Enemy.AliveCount > 0) return false;
                float time = Time.time - (float)vars["t0"];
                float total = round == 0 ? time : (float)vars["total"] + time;
                vars["total"] = total;
                Time.timeScale = 1f;
                if (round == rounds - 1) Log($"CLEAR {weapon}: {total / rounds:F1}s");
                return true;
            }, () =>
            {
                PlayerShooting gun = Find<PlayerShooting>();
                gun.SetWeapon(weapon, global::Weapons.MarkCount);
                level.Invoke(gun, new object[] { global::Weapons.LevelCount });
                gun.transform.position = Playfield.FromNormalized(0.5f, 0.14f);
                ShieldPlayer(999f);
                UnityEngine.Random.InitState(100 + round);
                EnemyWave Group(string prefab, int count) => new EnemyWave { prefab = LoadPrefab(prefab), count = count, interval = 0.1f, delay = 0.05f };
                Find<EnemySpawner2D>().Play(new[] { Group("Enemy", 5), Group("EnemySwarm", 8), Group("Enemy2_0", 4), Group("EnemyHeavy", 2), Group("Enemy", 5) }, 14);
                vars["t0"] = Time.time;
                Time.timeScale = 4f;
            }));
        }
        return list;
    }

    /// <summary>주무기 없이 보조 무기 하나로 적 무리를 정리하는 시간 (보조 무기끼리의 균형 확인용)</summary>
    static List<Step> SupportScenario(int from, int to)
    {
        const int rounds = 3;
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<Arsenal>() != null),
            WaitGameplayStart(),
            S("stop the endless waves", 1f, () => { Find<EndlessManager>().StopAllCoroutines(); Find<ItemSpawner2D>().enabled = false; Find<PlayerShooting>().enabled = false; ClearEnemies(); vars["holdAbility"] = true; return true; }),
        };
        // SUPPORT 환경 변수가 있으면 그 무기들만 (예: Drone,Saw)
        string only = Environment.GetEnvironmentVariable("SUPPORT");
        if (!string.IsNullOrEmpty(only)) { from = 0; to = Abilities.WeaponCount; }
        // 단계마다 그때쯤의 웨이브 체력으로
        foreach (var (rank, wave) in new[] { (1, 3), (3, 9), (5, 16), (6, 24) })
        for (int i = from * rounds; i < to * rounds; i++)
        {
            var id = (AbilityId)(i / rounds);
            int round = i % rounds;
            if (!string.IsNullOrEmpty(only) && Array.IndexOf(only.Split(','), id.ToString()) < 0) continue;
            list.Add(S($"{id} {rank} round {round + 1}", 30f, () =>
            {
                SteerPlayerUnderEnemy();
                float time = Time.time - (float)vars["t0"];
                if (time < 45f && (!Find<EnemySpawner2D>().Finished || Enemy.AliveCount > 0)) return false;
                vars["total"] = round == 0 ? time : (float)vars["total"] + time;
                Time.timeScale = 1f;
                if (round == rounds - 1) Log($"ENDLESS support {(rank == 6 ? "evo" : "lv" + rank)} {id}: {(float)vars["total"] / rounds:F1}s");
                return true;
            }, () =>
            {
                foreach (AbilityShot s in Object.FindObjectsByType<AbilityShot>()) if (s.isActiveAndEnabled) s.Despawn();
                ClearEnemies();
                Object.DestroyImmediate(Find<Arsenal>());
                Abilities.BeginRun();
                Endless.SetWave(wave);
                Abilities.AddXp(-1e6f);   // 재는 동안 카드가 뜨지 않게
                Find<PlayerController>().gameObject.AddComponent<Arsenal>();
                Gain(id, Mathf.Min(rank, 5));
                if (rank == 6) Evolve(id);
                Find<PlayerController>().transform.position = Playfield.FromNormalized(0.5f, 0.14f);
                ShieldPlayer(999f);
                UnityEngine.Random.InitState(100 + round);
                EnemyWave Group(string prefab, int count) => new EnemyWave { prefab = LoadPrefab(prefab), count = count, interval = 0.1f, delay = 0.05f };
                Find<EnemySpawner2D>().Play(new[] { Group("Enemy", 3), Group("EnemySwarm", 6), Group("Enemy2_0", 2), Group("EnemyHeavy", 1), Group("Enemy", 3) }, 10);
                vars["t0"] = Time.time;
                Time.timeScale = 6f;
            }));
        }
        return list;
    }

    static List<Step> LaserScenario() => new List<Step>
    {
        S("scene ready", 10f, () => Find<Boss>() != null && Find<PlayerHealth>() != null && Find<EnemySpawner2D>() != null),
        WaitGameplayStart(),
        S("boss enters", 30f, () => Find<Boss>().HasEntered(), MakePlayerTough),
        Wait(3f),
        S("laser sequence", 90f, () =>
        {
            if ((int)vars["frame"] == Time.frameCount) return false;
            vars["frame"] = Time.frameCount;
            int n = (int)vars["n"];
            vars["n"] = n + 1;
            if (n == 38) { vars["stay1"] = LeftBullets(); vars["gems"] = ScoreGem.ActiveCount; }
            if (n == 90) vars["stay2"] = LeftBullets();
            // 뒤쪽 절반은 옆으로 움직이며 쏴서 기체를 잘 따라가는지 봄
            CheckLaserFrame();
            Transform player = Find<PlayerController>().transform;
            if (n > 40) player.position += Vector3.right * (2.5f * Time.deltaTime);
            if (n % 2 == 0) TestCapture.Save($"laser_{n:000}");
            return n >= 100;
        }, () =>
        {
            Time.captureDeltaTime = 1f / 60f;
            vars["frame"] = -1;
            vars["n"] = 0;
            vars["head"] = 0f;
            vars["shots"] = 0;
            vars["bossHits"] = 0;
            vars["bossDamage"] = 0f;
            vars["problem"] = "";
            Find<PlayerShooting>().Fired += _ =>
            {
                LaserBeam laser = Object.FindAnyObjectByType<LaserBeam>();
                if (laser != null && laser.IsFiring) vars["shots"] = (int)vars["shots"] + 1;
            };
            Find<Boss>().Damaged += damage =>
            {
                if (damage < 1f) return;   // 기본 총알
                vars["bossHits"] = (int)vars["bossHits"] + 1;
                vars["bossDamage"] = (float)vars["bossDamage"] + damage;
            };
            Find<PlayerShooting>().EnableSpecialAttack();
            // 멈춰 있는 탄: 광선 한가운데와 가장자리, 왼쪽 옆(끝까지 안 닿음), 오른쪽(기체가 움직이면 닿음)
            Vector3 at = Find<PlayerController>().transform.position;
            var dot = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DotBlue.prefab");
            string[] names = { "middle", "edge", "left", "farLeft", "right" };
            float[] offsets = { 0f, 0.55f, -1f, -2.6f, 1.2f };
            for (int i = 0; i < names.Length; i++)
            {
                GameObject b = Pool.Spawn(dot, at + new Vector3(offsets[i], 4.5f), Quaternion.identity);
                b.GetComponent<EnemyBulletController2D>().Launch(Vector2.down, 0f);
                vars["b_" + names[i]] = b;
            }
            Press(Key.Space);
        }),
        S("restore time", 1f, () => { Time.captureDeltaTime = 0f; return true; }),
        Check("laser stays on the ship and grows from the nose", () => (string)vars["problem"] == "" && (float)vars["head"] > 8f,
            () => $"reach={vars["head"]:F1} {vars["problem"]}"),
        Check("normal fire pauses during the laser", () => (int)vars["shots"] == 0, () => $"shots={vars["shots"]}"),
        Check("only bullets the laser touches are cleared", () => (string)vars["stay1"] == "left farLeft right" && (string)vars["stay2"] == "left farLeft",
            () => $"left after firing: {vars["stay1"]}; after sweeping right: {vars["stay2"]}"),
        Check("cleared bullets become score pieces", () => (int)vars["gems"] > 0, () => $"pieces {vars["gems"]}"),
        Check("boss is hurt gradually", () => (int)vars["bossHits"] >= 3 && (float)vars["bossDamage"] <= 32.1f,
            () => $"hits={vars["bossHits"]}, damage={vars["bossDamage"]}"),
        Check("laser is gone and recoil is released", () => Object.FindAnyObjectByType<LaserBeam>() == null && Find<PlayerFeel>().Recoil == 0f),
        S("normal fire resumes", 2f, () => Object.FindObjectsByType<PlayerBulletController2D>().Length > 0),
    };

    static string LeftBullets() => string.Join(" ", Array.FindAll(new[] { "middle", "edge", "left", "farLeft", "right" }, n => ((GameObject)vars["b_" + n]).activeInHierarchy));

    /// <summary>레이저가 나가는 매 프레임: 기체에 붙어 있는지, 갑자기 나타나지 않고 이어서 뻗는지</summary>
    static void CheckLaserFrame()
    {
        LaserBeam laser = Object.FindAnyObjectByType<LaserBeam>();
        if (laser == null || !laser.IsFiring) return;
        Transform ship = Find<PlayerController>().transform;
        float head = (float)vars["head"];
        if (Mathf.Abs(laser.transform.position.x - ship.position.x) > 0.06f) vars["problem"] = $"x offset at head {laser.Head:F1}";
        if (laser.transform.position.y - ship.position.y > 0.7f) vars["problem"] = "gap at the nose";
        if (laser.Head < head - 0.6f || laser.Head > head + 4f) vars["problem"] = $"head jumped {head:F1} -> {laser.Head:F1}";
        vars["head"] = laser.Head;
    }

    static List<Step> RoundsScenario()
    {
        var list = new List<Step> { S("scene ready", 10f, () => Find<GameManager>() != null && Find<PlayerHealth>() != null) };
        void Clear(string from, string to)
        {
            list.Add(WaitGameplayStart());
            list.Add(S($"{from} cleared", 60f, () =>
            {
                if (GameManager.IsStageCleared) return true;
                Rush(Find<EnemySpawner2D>());
                foreach (Enemy e in Object.FindObjectsByType<Enemy>())
                    if (e.IsAlive) e.TakeDamage(999);
                return false;
            }, () => { MakePlayerTough(); vars["pick"] = 1; vars["mark"] = Find<PlayerShooting>().Mark; }));
            list.Add(S($"ship flies on to {to}", 10f, () => SceneManager.GetActiveScene().name == to && Find<PlayerHealth>() != null));
            list.Add(Check("the upgrade was offered again and carried over", () => Find<PlayerShooting>().Weapon == WeaponType.Vulcan && Find<PlayerShooting>().Mark == (int)vars["mark"] + 1,
                () => $"offered {vars["offers"]}, now {Find<PlayerShooting>().Weapon} {Find<PlayerShooting>().Mark}"));
            list.Add(S($"{to} title shows", 6f, () => Find<RoundBanner>() != null && Find<RoundBanner>().GetComponent<CanvasGroup>().alpha > 0.99f));
            list.Add(Wait(0.3f));
            list.Add(Capture("title_" + to));
        }
        Clear("Stage2", "Stage3");
        Clear("Stage3", "BossStage");
        list.Add(S("BOSS title ends before the warning", 5f, () => Find<RoundBanner>() == null && !RoundIntroManager.IsPlaying));
        list.Add(S("boss enters after the title", 12f, () => Find<Boss>().HasEntered()));
        return list;
    }

    /// <summary>중간 보스 3종을 하나씩: 보너스 받기, 맞아서 놓치기, 시간 초과. 마지막에 익스텐드</summary>
    static List<Step> MidBossScenario()
    {
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<GameManager>() != null && Find<PlayerHealth>() != null),
            WaitGameplayStart(),
            S("setup", 1f, () =>
            {
                Find<EnemySpawner2D>().enabled = false;
                Find<ItemSpawner2D>().enabled = false;
                Find<PlayerShooting>().enabled = false;
                GameManager.instance.totalEnemies = 1000;
                ClearEnemies();
                return true;
            }),
        };
        string[] names = { "SCARLET HORNS", "VIOLET ORBIT", "GOLDEN CAGE" };
        for (int i = 1; i <= 3; i++)
        {
            int n = i;
            MidBoss Mid() => (MidBoss)vars["mid"];
            list.Add(S($"mid-boss {n} takes no damage while entering", 3f, () =>
            {
                Mid().TakeDamage(50);
                return Mid().IsEntering && StepTime > 0.4f && Mid().HealthRatio == 1f;
            }, () =>
            {
                ClearEnemies();
                ShieldPlayer(60f);
                Find<PlayerController>().transform.position = Playfield.FromNormalized(0.5f, 0.12f);
                vars["mid"] = Spawn<MidBoss>("EnemyMid" + n, 0.5f, 1.2f);
            }));
            list.Add(S($"spell {names[n - 1]} starts", 4f, () => !Mid().IsEntering && SpellCard.Current != null && SpellCard.Current.name == names[n - 1] && Find<SpellHud>().nameText.text == names[n - 1]));
            list.Add(S("bullets fill the screen", 12f, () => EnemyBulletController2D.ActiveCount > 45));
            list.Add(Wait(n == 1 ? 1.2f : 3.2f));
            list.Add(Capture("midboss" + n));
            if (n == 1)
            {
                list.Add(S("laser does not kill it at once", 4f, () => !Find<PlayerShooting>().IsLaserFiring && StepTime > 1f && Mid().IsAlive && Mid().HealthRatio < 1f, () =>
                {
                    Find<PlayerShooting>().enabled = true;
                    Find<PlayerController>().transform.position = new Vector3(Mid().transform.position.x, Find<PlayerController>().transform.position.y, 0f);
                    SetSpecial(true);
                    Press(Key.Space);
                }));
                list.Add(Check("using the laser gives up the bonus", () => SpellCard.Current.Failed && SpellCard.Current.Bonus == 0));
                list.Add(S("beaten: no bonus, bullets become score, weapon item drops", 2f, () => ScoreKeeper.SpellsFaced == 1 && ScoreKeeper.SpellsCaptured == 0 &&
                    ScoreGem.ActiveCount >= 16 && SpecialItem.ActiveCount > 0 && EnemyBulletController2D.ActiveCount == 0, () => { Find<PlayerShooting>().enabled = false; Mid().TakeDamage(999); }));
                list.Add(Wait(0.3f));
                list.Add(Capture("midboss_break"));
            }
            else if (n == 2)
            {
                list.Add(S("captured: bonus is added", 2f, () => ScoreKeeper.SpellsCaptured == 1 && ScoreKeeper.Score - (int)vars["score"] >= 700 + 2000, () =>
                {
                    vars["score"] = ScoreKeeper.Score;
                    Mid().TakeDamage(999);
                }));
                list.Add(Wait(0.35f));
                list.Add(Capture("midboss_bonus"));
            }
            else
            {
                list.Add(S("time out: it flies away and counts as cleared", 5f, () => !Mid() && GameManager.instance.RemainingEnemies == (int)vars["left"] - 1 && ScoreKeeper.SpellsCaptured == 1, () =>
                {
                    vars["left"] = GameManager.instance.RemainingEnemies;
                    SetSpellTime(0.2f);
                }));
            }
            list.Add(S("clear", 4f, () => SpecialItem.ActiveCount == 0, () =>
            {
                ClearEnemies();
                foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>()) Object.Destroy(item.gameObject);
            }));
        }
        list.Add(S("extend gives a lost heart back", 3f, () => Find<PlayerHealth>().Hearts == 3, () =>
        {
            HeartsField.SetValue(Find<PlayerHealth>(), 2);
            foreach (int line in ScoreKeeper.ExtendScores)
                if (line > ScoreKeeper.Score) { ScoreKeeper.AddBonus(line - ScoreKeeper.Score); break; }
        }));
        list.Add(Wait(0.4f));
        list.Add(Capture("extend"));
        list.Add(S("extend at full life gives a laser", 3f, () => Find<PlayerHealth>().Hearts == 3 && Find<PlayerShooting>().IsSpecialReady, () =>
        {
            SetSpecial(false);
            foreach (int line in ScoreKeeper.ExtendScores)
                if (line > ScoreKeeper.Score) { ScoreKeeper.AddBonus(line - ScoreKeeper.Score); break; }
        }));
        // 실제 라운드 흐름: 앞선 적을 모두 잡아야 중간 보스가 나옴
        list.Add(S("the mid-boss waits until the screen is clear", 25f, () =>
        {
            bool mid = Find<MidBoss>() != null;
            if (mid && Enemy.AliveCount > 1) throw new Exception("mid-boss came with other enemies alive");
            foreach (Enemy e in Object.FindObjectsByType<Enemy>())
                if (e.IsAlive && !mid) e.TakeDamage(999);
            if (StepTime > 20f)
                throw new Exception($"{Enemy.AliveCount} enemies left: " + string.Join(", ", System.Linq.Enumerable.Select(Object.FindObjectsByType<Enemy>(), e => $"{e.name} at {e.transform.position} entering {e.IsEntering}")));
            return mid;
        }, () =>
        {
            ShieldPlayer(60f);
            EnemySpawner2D spawner = Find<EnemySpawner2D>();
            Rush(spawner);
            spawner.enabled = true;
        }));
        return list;
    }

    static List<Step> PracticeScenario() => new List<Step>
    {
        Wait(1f),
        S("open the round list", 3f, () => SelectedName() == "Round1", () => Find<MainMenuManager>().OnPracticeButton()),
        S("down arrow selects round 2", 3f, () => SelectedName() == "Round2", () => Press(Key.DownArrow)),
        Wait(0.2f),
        S("Enter opens difficulty select", 3f, () => Find<MainMenuManager>().difficultyPanel.activeSelf && SelectedName() == "NormalCard", () => Press(Key.Enter)),
        Wait(0.5f),
        Capture("practice_difficulty"),
        S("Esc goes back to the round list only", 3f, () => !Find<MainMenuManager>().difficultyPanel.activeSelf && Find<MainMenuManager>().practicePanel.activeSelf && SelectedName() == "Round2", () => Press(Key.Escape)),
        Wait(0.2f),
        S("choose again", 3f, () => SelectedName() == "NormalCard", () => Press(Key.Enter)),
        Wait(0.3f),
        S("Stage2 starts without the story", 15f, () => SceneManager.GetActiveScene().name == "Stage2" && Find<PlayerShooting>() != null, () => Press(Key.Enter)),
        S("a weapon is chosen first", 6f, () => WeaponSelect.Current != null && WeaponSelect.Current.CanPick && StepTime > 1f),
        Capture("practice_weapon"),
        S("pick the upgrade", 4f, () => WeaponSelect.Current == null && Find<PlayerShooting>().Mark == 2, () => vars["pick"] = 1),
        WaitGameplayStart(),
        Check("starts with the gun level of that round", () => Find<PlayerShooting>().WeaponLevel == 2 && Find<PlayerShooting>().Mark == 2),
        Check("HUD says PRACTICE", () => Find<DifficultyLabel>().caption.text == "PRACTICE"),
        Capture("practice_play"),
        S("game over", 5f, () => GameOverManager.IsShowing, () => { ScoreKeeper.AddKill(100, Vector3.zero); Find<PlayerHealth>().Kill(); }),
        Check("best score is not saved in practice", () => ScoreKeeper.BestFor(Difficulty.Current) == 0),
        Check("and nothing goes to the ranking", () => PlayerId.HasId && !PlayerPrefs.HasKey("RankPending_Endless3")),
        S("RETRY keeps the weapon without choosing again", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null && Find<PlayerShooting>().Mark == 2, () => Find<GameOverManager>().Retry()),
        WaitGameplayStart(),
        Check("still in practice", () => Practice.Active && WeaponSelect.Current == null),
        S("clearing the round goes back to the menu", 60f, () =>
        {
            if (SceneManager.GetActiveScene().name == "MainMenu") return true;
            Rush(Find<EnemySpawner2D>());
            foreach (Enemy e in Object.FindObjectsByType<Enemy>())
                if (e.IsAlive) e.TakeDamage(999);
            return false;
        }, MakePlayerTough),
        Check("practice is over", () => !Practice.Active && Time.timeScale == 1f),
        Check("best score is still not saved", () => ScoreKeeper.BestFor(Difficulty.Current) == 0),
    };

    /// <summary>모드 선택에서 아이디 입력 → 순위표 → 무한 모드 게임 오버에서 내 순위 → 끊겼을 때 저장해 두었다가 올리기</summary>
    static List<Step> RankingScenario()
    {
        string server = RankingService.Url;
        MainMenuManager Main() => Find<MainMenuManager>();
        RankingService.Board Shown() => RankingScreen.Current != null ? RankingScreen.Current.Shown : null;
        Step Type(Key key, string expected) => S($"type {key}", 2f, () => IdEntry.Current.Typed == expected && StepTime > 0.1f, () => Press(key));
        Step Load(string name, string url, Func<bool> done) => S(name, 5f, () => done() && StepTime > 0.6f, () =>
        {
            RankingService.Url = url;
            RankingScreen.Current.Load();
        });
        Step PlayEndless(string name, Action before = null) => S(name, 15f, () => SceneManager.GetActiveScene().name == "Endless" && Find<PlayerHealth>() != null, () =>
        {
            before?.Invoke();
            PlayerId.Skipped = true;
            Main().ChooseEndless();
        });
        return new List<Step>
        {
            Wait(1f),
            Check("a test server is set", () => server.StartsWith("http://127.0.0.1"), () => server),
            S("START opens the mode screen", 3f, () => Main().modePanel.activeSelf && SelectedName() == "StoryCard" && StepTime > 0.5f, () => Press(Key.Enter)),
            S("right arrow selects ENDLESS", 3f, () => SelectedName() == "EndlessCard" && StepTime > 0.2f, () => Press(Key.RightArrow)),
            S("ENDLESS asks for an ID first", 3f, () => IdEntry.Current != null && SelectedName() == "KeyQ" && StepTime > 0.6f, () => Press(Key.Enter)),
            Capture("id_empty"),
            S("Esc goes back to the mode screen only", 3f, () => IdEntry.Current == null && Main().modePanel.activeSelf && StepTime > 0.3f, () => Press(Key.Escape)),
            S("ENDLESS again", 3f, () => IdEntry.Current != null && SelectedName() == "KeyQ" && StepTime > 0.2f, () => Main().ChooseEndless()),
            S("arrow keys stay on the keyboard", 3f, () => SelectedName() == "Key1" && StepTime > 0.2f, () => Press(Key.UpArrow)),
            S("even past its edge", 3f, () => StepTime > 0.3f && SelectedName() == "Key1", () => Press(Key.UpArrow)),
            Type(Key.K, "K"),
            Check("typing selects OK", () => SelectedName() == "OkButton", SelectedName),
            S("one letter is too short", 2f, () => IdEntry.Current != null && IdEntry.Current.message.sprite == IdEntry.Current.shortSprite, () => Press(Key.Enter)),
            Wait(0.2f),
            Type(Key.I, "KI"),
            Type(Key.M, "KIM"),
            S("an ID already in the ranking gives a notice", 4f, () => IdEntry.Current != null && IdEntry.Current.message.sprite == IdEntry.Current.takenSprite, () => Press(Key.Enter)),
            Wait(0.3f),
            Capture("id_taken"),
            Type(Key.Backspace, "KI"),
            Type(Key.Digit7, "KI7"),
            S("a free ID is accepted and the game starts", 15f, () => PlayerId.Current == "KI7" && SceneManager.GetActiveScene().name == "Endless" && Find<PlayerHealth>() != null, () => Press(Key.Enter)),
            WaitGameplayStart(),
            S("quitting without points sends nothing", 15f, () => SceneManager.GetActiveScene().name == "MainMenu" && StepTime > 1.5f && !PlayerPrefs.HasKey("RankPending_Endless3"), () =>
            {
                typeof(ScoreKeeper).GetProperty("Score").SetValue(null, 0);
                Find<PauseManager>().PauseGame();
                Find<PauseManager>().QuitToMainMenu();
            }),
            S("the mode screen shows the ID", 3f, () => Main().modePanel.activeSelf && Find<PlayerIdButton>() != null && Find<PlayerIdButton>().label.text.Contains("KI7") && StepTime > 0.6f, () => Main().OnStartButton()),
            S("the ID can be changed there", 3f, () => IdEntry.Current != null && IdEntry.Current.Typed == "KI7" && StepTime > 0.3f, () => Find<PlayerIdButton>().GetComponent<UnityEngine.UI.Button>().onClick.Invoke()),
            S("Esc closes only the ID screen", 3f, () => IdEntry.Current == null && Main().modePanel.activeSelf && StepTime > 0.2f, () => Press(Key.Escape)),
            S("Esc closes the mode screen", 3f, () => !Main().modePanel.activeSelf && StepTime > 0.2f, () => Press(Key.Escape)),

            S("open the ranking", 5f, () => Shown() != null && StepTime > 1.2f, () => Main().OnRankingButton()),
            Check("top of the list", () => Shown().top[0].id == "MINJUN" && Shown().top[0].place == 1 && Shown().top[0].wave == 27 && Shown().total == 11 && !Shown().HasMe
                && RankingScreen.Current.rows[0].idText.text == "MINJUN" && RankingScreen.Current.rows[0].detailText.text == "WAVE 27"),
            Check("play times are shown", () => Shown().top[0].time == 754 && RankingScreen.Current.rows[0].timeText.text == "12:34" && RankingScreen.Current.rows[2].timeText.text == "1:02:05",
                () => RankingScreen.Current.rows[0].timeText.text + " " + RankingScreen.Current.rows[2].timeText.text),
            Capture("ranking"),
            Check("this season is written on the screen", () => RankingScreen.Current.Season == 3 && RankingScreen.Current.modeText.text.Contains("SEASON 3"), () => RankingScreen.Current.modeText.text),
            S("up arrow from CHANGE ID reaches the season button", 2f, () => SelectedName() == "SeasonButton" && StepTime > 0.2f, () => { RankingScreen.Current.changeIdButton.Select(); Press(Key.UpArrow); }),
            S("it goes back to season 2", 5f, () => Shown() != null && RankingScreen.Current.Season == 2 && StepTime > 1.2f, () => Press(Key.Enter)),
            Check("old records are listed, swear words masked", () => Shown().total == 4 && RankingScreen.Current.rows[0].idText.text == "N***" && Shown().top[0].score == 12082830 && RankingScreen.Current.rows[0].detailText.text == "WAVE 345"
                && RankingScreen.Current.rows[0].timeText.text == "" && RankingScreen.Current.rows[3].idText.text == "F***YOU" && RankingScreen.Current.bestText.text == "-" && RankingScreen.Current.modeText.text.Contains("SEASON 2"), () => JsonUtility.ToJson(Shown())),
            Capture("ranking_season2"),
            S("then season 1", 5f, () => Shown() != null && RankingScreen.Current.Season == 1 && StepTime > 1.2f, () => Press(Key.Enter)),
            Check("the button now leads back", () => Shown().top[0].id == "OLDKING" && ((UnityEngine.UI.Image)RankingScreen.Current.seasonButton.targetGraphic).sprite == RankingScreen.Current.nowSprite),
            Capture("ranking_season1"),
            S("and this season again", 5f, () => Shown() != null && RankingScreen.Current.Season == 3 && Shown().top[0].id == "MINJUN" && StepTime > 1.2f, () => Press(Key.Enter)),
            S("my masked ID in an old season", 5f, () => Shown() != null && RankingScreen.Current.Season == 2 && StepTime > 1.2f, () => { PlayerId.Current = "FUCKYOU"; RankingScreen.Current.seasonButton.onClick.Invoke(); }),
            Check("is still marked as mine, once", () => Shown().top[3].mine && !Shown().top[0].mine && Shown().me.place == 4 && RankingScreen.Current.bestText.text == "119140" && RankingScreen.Current.bestWaveText.text == "WAVE 18"
                && RankingScreen.Current.myRow.GetComponent<CanvasGroup>().alpha == 0f, () => JsonUtility.ToJson(Shown())),
            Capture("ranking_season2_me"),
            S("two quick presses end at this season", 5f, () => Shown() != null && RankingScreen.Current.Season == 3 && Shown().top[0].id == "MINJUN" && StepTime > 1.2f, () =>
            {
                PlayerId.Current = "KI7";
                RankingScreen.Current.seasonButton.onClick.Invoke();
                RankingScreen.Current.seasonButton.onClick.Invoke();
            }),
            Load("no connection", "http://127.0.0.1:9/api/endless", () => RankingScreen.Current.message.sprite == RankingScreen.Current.offlineSprite),
            Capture("ranking_offline"),
            Load("storage is not connected yet", server.Replace("/api/", "/notready/"), () => RankingScreen.Current.message.sprite == RankingScreen.Current.notReadySprite),
            Capture("ranking_not_ready"),
            S("Esc closes the ranking", 3f, () => RankingScreen.Current == null && StepTime > 0.2f, () => { RankingService.Url = server; Press(Key.Escape); }),

            S("play the story", 15f, () => SceneManager.GetActiveScene().name == "Stage1" && Find<PlayerHealth>() != null, () => { Main().StartGame(1); GameManager.isRetry = true; }),
            WaitGameplayStart(),
            S("game over in the story", 6f, () => GameOverManager.IsShowing && Find<ResultPanel>() != null && StepTime > 3f, () => { ScoreKeeper.AddBonus(150000 - ScoreKeeper.Score); Find<PlayerHealth>().Kill(); }),
            Check("a story score is not ranked", () => !Find<ResultPanel>().bestText.text.Contains("RANKING") && !PlayerPrefs.HasKey("RankPending_Endless3") && !OnScreen("RankingButton")),
            Capture("gameover_story"),
            S("back to the menu", 15f, () => SceneManager.GetActiveScene().name == "MainMenu" && StepTime > 1f, () => { Time.timeScale = 1f; SceneManager.LoadScene("MainMenu"); }),

            PlayEndless("play endless"),
            WaitGameplayStart(),
            S("play for a moment", 6f, () => PlayTime.Seconds >= 2),
            S("game over", 6f, () => GameOverManager.IsShowing && Find<ResultPanel>() != null, () => { ScoreKeeper.AddBonus(20000 - ScoreKeeper.Score); Find<PlayerHealth>().Kill(); }),
            S("my place appears", 6f, () => Find<ResultPanel>().bestText.text.Contains("RANKING  9 / 12") && StepTime > 2.5f),
            Check("the wave is shown", () => Find<ResultPanel>().detailText.text.Contains("WAVE  1"), () => Find<ResultPanel>().detailText.text),
            Check("and the play time", () => PlayTime.Seconds > 0 && Find<ResultPanel>().detailText.text.Contains("TIME  " + PlayTime.Text(PlayTime.Seconds)), () => Find<ResultPanel>().detailText.text),
            Capture("gameover_place"),
            Check("nothing is left to send", () => !PlayerPrefs.HasKey("RankPending_Endless3")),
            S("open the ranking from here", 5f, () => Shown() != null && StepTime > 1.2f, () => Find<ResultPanel>().OpenRanking()),
            Check("my play time is listed", () => Shown().me.time == Mathf.Max(1, PlayTime.Seconds) && ScoreKeeper.BestEndlessTime == Shown().me.time, () => $"{Shown().me.time} {PlayTime.Seconds} {ScoreKeeper.BestEndlessTime}"),
            Check("my row is marked", () => Shown().me.place == 9 && Shown().me.wave == 1 && RankingScreen.Current.rows[8].idText.text == "KI7" && RankingScreen.Current.myRow.GetComponent<CanvasGroup>().alpha == 0f),
            Check("my best is shown", () => RankingScreen.Current.bestText.text == ScoreKeeper.BestEndless.ToString() && RankingScreen.Current.bestWaveText.text.StartsWith("WAVE 1\n") && RankingScreen.Current.bestWaveText.text.Contains(PlayTime.Text(PlayTime.Seconds)) && ScoreKeeper.BestEndless >= 20000,
                () => RankingScreen.Current.bestWaveText.text),
            Capture("ranking_me"),
            S("Esc goes back to game over", 3f, () => RankingScreen.Current == null && GameOverManager.IsShowing && StepTime > 0.3f, () => Press(Key.Escape)),

            S("RETRY", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null, () => Find<GameOverManager>().Retry()),
            WaitGameplayStart(),
            Check("RETRY starts from nothing", () => ScoreKeeper.Score < 2000 && Endless.Wave == 1 && Endless.Active, () => $"{ScoreKeeper.Score}, wave {Endless.Wave}"),
            S("with a new ticket", 6f, () => RankingService.HasTicket),
            S("quit from the pause menu while the connection is lost", 15f, () => SceneManager.GetActiveScene().name == "MainMenu" && StepTime > 1.5f, () =>
            {
                RankingService.Url = "http://127.0.0.1:9/api/endless";
                ScoreKeeper.AddBonus(45000 - ScoreKeeper.Score);
                Find<PauseManager>().PauseGame();
                Find<PauseManager>().QuitToMainMenu();
            }),
            Check("the score waits on this device", () => PlayerPrefs.GetString("RankPending_Endless3").Contains($"\"score\":{ScoreKeeper.Score},") && ScoreKeeper.Score >= 45000, () => PlayerPrefs.GetString("RankPending_Endless3")),
            S("connected again: opening the ranking sends it", 6f, () => Shown() != null && StepTime > 1.2f, () => { RankingService.Url = server; Main().OnRankingButton(); }),
            Check("sent and listed", () => Shown().me.score == ScoreKeeper.Score && Shown().me.place == 7 && !PlayerPrefs.HasKey("RankPending_Endless3"), () => JsonUtility.ToJson(Shown().me)),

            PlayEndless("start without a connection", () => { RankingScreen.Current.Close(); RankingService.Url = "http://127.0.0.1:9/api/endless"; }),
            WaitGameplayStart(),
            S("game over", 6f, () => GameOverManager.IsShowing && Find<ResultPanel>() != null && StepTime > 2.5f, () => { ScoreKeeper.AddBonus(90000); Find<PlayerHealth>().Kill(); }),
            Check("a game without a ticket is not ranked, and says so", () => Find<ResultPanel>().bestText.text.Contains("OFFLINE  NOT RANKED") && !PlayerPrefs.HasKey("RankPending_Endless3"), () => Find<ResultPanel>().bestText.text),
            Capture("gameover_offline"),
            S("menu again", 15f, () => SceneManager.GetActiveScene().name == "MainMenu" && StepTime > 1.5f, () => { RankingService.Url = server; Find<GameOverManager>().GoToMainMenu(); }),

            PlayEndless("play without an ID", () => PlayerId.Current = ""),
            WaitGameplayStart(),
            S("game over without an ID", 6f, () => GameOverManager.IsShowing && Find<ResultPanel>() != null, () => { ScoreKeeper.AddBonus(5000); Find<PlayerHealth>().Kill(); }),
            S("nothing is sent", 5f, () => Shown() != null && StepTime > 0.5f, () => Find<ResultPanel>().OpenRanking()),
            Check("no place yet", () => !Shown().HasMe && Shown().total == 12),
            S("making an ID now", 3f, () => IdEntry.Current != null && StepTime > 0.3f, () => RankingScreen.Current.changeIdButton.onClick.Invoke()),
            Type(Key.Z, "Z"),
            Type(Key.Numpad9, "Z9"),
            S("sends the game just played", 6f, () => IdEntry.Current == null && Shown() != null, () => Press(Key.Enter)),
            Check("it is listed under the new ID", () => Shown().total == 13 && Shown().me.id == "Z9" && Shown().me.score == ScoreKeeper.Score, () => JsonUtility.ToJson(Shown().me)),
        };
    }

    /// <summary>핵: 메모리의 점수·하트를 고치기, 끝나지 않는 무적, 작아진 기체 → 그 판의 기록은 어디에도 남지 않음</summary>
    static List<Step> CheatScenario()
    {
        const System.Reflection.BindingFlags hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static;
        void Poke(object target, Type type, string field, object value) => type.GetField(field, hidden).SetValue(target, value);
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<PlayerHealth>() != null),
            Check("a test server is set", () => RankingService.Url.StartsWith("http://127.0.0.1"), () => RankingService.Url),
            Check("the build can sign", () => RankingKey.Ready),
        };
        void Try(string name, string reason, Action cheat)
        {
            list.Add(WaitGameplayStart());
            list.Add(S("a ticket", 8f, () => RankingService.HasTicket));
            list.Add(S("an honest game is not flagged", 6f, () => StepTime > 2f, () => vars["best"] = ScoreKeeper.BestEndless));
            list.Add(Check("not flagged", () => !FairPlay.Flagged, () => FairPlay.Reason));
            list.Add(S(name, 4f, () => FairPlay.Reason == reason, cheat));
            list.Add(S("game over", 8f, () => GameOverManager.IsShowing && StepTime > 2.5f && Find<ResultPanel>().bestText.text.Contains("NOT RANKED"), () => { ScoreKeeper.AddBonus(70000); Find<PlayerHealth>().Kill(); }));
            list.Add(Check("no best score, nothing waiting", () => ScoreKeeper.BestEndless == (int)vars["best"] && !PlayerPrefs.HasKey("RankPending_Endless3"), () => ScoreKeeper.BestEndless.ToString()));
        }
        void Again() => list.Add(S("again", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null, () => Find<GameOverManager>().Retry()));

        Try("a changed score", "memory", () => Poke(null, typeof(ScoreKeeper), "plainScore", 999999));
        list.Add(Capture("not_ranked"));
        Again();
        Try("a changed hidden score", "memory", () =>
        {
            object score = typeof(ScoreKeeper).GetField("score", hidden).GetValue(null);
            Poke(score, typeof(SafeInt), "mixed", 123456);
            Poke(null, typeof(ScoreKeeper), "score", score);
        });
        Again();
        Try("frozen hearts", "memory", () => Poke(Find<PlayerHealth>(), typeof(PlayerHealth), "plainHearts", 99));
        Again();
        Try("endless invincibility", "shield", () => ShieldPlayer(9999f));
        Again();
        Try("a ship that cannot be hit", "hitbox", () => typeof(PlayerHealth).GetProperty("HitRadius").SetValue(Find<PlayerHealth>(), 0f));
        Again();
        Try("hits that do nothing", "no damage", () => FairPlay.AfterHit(Find<PlayerHealth>()));
        Again();
        list.Add(WaitGameplayStart());
        list.Add(S("a ticket", 8f, () => RankingService.HasTicket));
        list.Add(S("an honest game is still ranked", 8f, () => GameOverManager.IsShowing && StepTime > 2.5f && Find<ResultPanel>().bestText.text.Contains("RANKING  "), () => { ScoreKeeper.AddBonus(6000); Find<PlayerHealth>().Kill(); }));
        return list;
    }

    /// <summary>탄의 목록을 읽어 피하는 프로그램만 걸리고, 화면에 보이는 탄만 보고 피하는 봇은 걸리지 않아야 함</summary>
    static List<Step> AutoplayScenario()
    {
        void Play(bool readsMemory)
        {
            PlayerHealth health = Find<PlayerHealth>();
            if (health == null) return;
            if (AbilitySelect.Current != null && AbilitySelect.Current.CanPick) AbilitySelect.Current.Pick(0);
            if (WeaponSelect.Current != null && WeaponSelect.Current.CanPick) WeaponSelect.Current.Pick(0);
            Time.timeScale = Time.timeScale > 0.5f ? 4f : Time.timeScale;
            DodgeBot.ReadsMemory = readsMemory;
            DodgeBot.Tick(Find<PlayerController>());
        }
        string Seen() => $"listed {BulletDrift.ListedTouches}, other {BulletDrift.OtherTouches}, evidence {BulletDrift.Evidence:F1}, [{FairPlay.Reason}], wave {Endless.Wave}, {StepTime:F0}s";
        float worst = 0f;
        return new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<PlayerHealth>() != null),
            WaitGameplayStart(),
            S("a player who only sees the screen", 60f, () =>
            {
                Play(false);
                worst = Mathf.Max(worst, BulletDrift.Evidence);
                return BulletDrift.ListedTouches + BulletDrift.OtherTouches >= 70 || StepTime > 50f;
            }, () => { DodgeBot.Reset(); MakePlayerTough(); }),
            Check("is not flagged and touches both alike", () =>
            {
                Log(Seen() + $", worst {worst:F1}");
                return !FairPlay.Flagged && worst < 9f && BulletDrift.ListedTouches > 12 && BulletDrift.OtherTouches > 12;
            }, Seen),
            S("unseen bullets never count as bullets", 10f, () =>
            {
                Play(false);
                int soft = 0, real = 0;
                foreach (EnemyBulletController2D b in Object.FindObjectsByType<EnemyBulletController2D>())
                    if (!b.Soft) real++;
                    else if (b.GetComponentInChildren<Renderer>().enabled) throw new Exception("an unseen bullet is drawn");
                    else soft++;
                return soft >= 3 && real == EnemyBulletController2D.ActiveCount;
            }),
            Capture("autoplay_unseen"),
            S("a program that reads the bullet list is flagged", 70f, () => { Play(true); return FairPlay.Reason == "autoplay"; }),
            Check("log", () => { Log(Seen()); Time.timeScale = 1f; DodgeBot.Reset(); return true; }),
            S("not ranked", 8f, () => GameOverManager.IsShowing && StepTime > 2.5f && Find<ResultPanel>().bestText.text.Contains("NOT RANKED"), () => { vars.Remove("keepAlive"); Find<PlayerHealth>().Kill(); }),
        };
    }

    // ───────────── 무한 모드 ─────────────

    /// <summary>나와 있는 적을 바로 잡음 (웨이브 넘기기)</summary>
    static void KillAll()
    {
        Rush(Find<EnemySpawner2D>());
        foreach (Enemy e in Object.FindObjectsByType<Enemy>())
            if (e.IsAlive) e.TakeDamage(9999);
    }

    /// <summary>웨이브 진행 → 난이도 상승 → 보스 웨이브 → 무기 선택과 다음 우주 → 시간 초과 → 게임 오버와 다시 시작</summary>
    static List<Step> EndlessScenario()
    {
        EndlessManager Run() => Find<EndlessManager>();
        Texture Sky() => Run().background.backgrounds[0].texture;
        float speed = 0f, health = 0f;
        return new List<Step>
        {
            S("scene ready", 10f, () => Run() != null && Find<PlayerHealth>() != null && Find<HeartBar>() != null),
            Check("endless mode is on, without a story", () => Endless.Active && Endless.Wave == 1 && !StoryIntroManager.IsPlaying),
            S("the ENDLESS title shows", 5f, () => Find<RoundBanner>() != null && Find<RoundBanner>().GetComponent<CanvasGroup>().alpha > 0.99f),
            Wait(0.2f),
            Capture("endless_title"),
            WaitGameplayStart(),
            CheckHearts("three hearts", 3),
            S("the wave banner shows", 3f, () => Run().waveBanner.GetComponent<CanvasGroup>().alpha > 0.99f, MakePlayerTough),
            Wait(0.3f),
            Capture("endless_wave1"),
            Check("HUD says WAVE 1, ENDLESS", () => Run().waveText.text == "1" && Find<DifficultyLabel>().GetComponent<TMPro.TMP_Text>().text == "ENDLESS" && int.Parse(Run().enemyCountText.text) > 0 && Run().waveText.transform.parent.Find("StageCaption").GetComponent<TMPro.TMP_Text>().text == "WAVE",
                () => $"{Run().waveText.text}, {Find<DifficultyLabel>().GetComponent<TMPro.TMP_Text>().text}, enemies {Run().enemyCountText.text}"),
            Check("wave 1 is as gentle as EASY", () =>
            {
                speed = Endless.Settings.bulletSpeed; health = Endless.Settings.enemyHealth;
                return Mathf.Approximately(speed, Difficulty.For(DifficultyLevel.Easy).bulletSpeed) && Difficulty.Settings == Endless.Settings;
            }),
            S("fight", 8f, () => { SteerPlayerUnderEnemy(); return StepTime > 6f; }),
            Capture("endless_fight"),
            S("killing everything brings wave 2", 12f, () => { KillAll(); return Endless.Wave == 2; }),
            Check("a little harder", () => Endless.Settings.bulletSpeed > speed && Endless.Settings.enemyHealth > health && Run().waveText.text == "2", () => $"{Endless.Settings.bulletSpeed:F3}, {Endless.Settings.enemyHealth:F2}"),
            Check("wave bonus was added", () => ScoreKeeper.Score >= 50),
            S("wave 3 comes when time runs out, enemies or not", 25f, () =>
            {
                // 적은 두고 시간만 흐르게 (다 나온 뒤 waveTime이 지나면)
                Rush(Find<EnemySpawner2D>());
                return Endless.Wave == 3 && Run().RemainingEnemies > 0;
            }, () => Run().waveTime = 5f),
            S("waves 3 and 4", 25f, () => { KillAll(); Run().waveTime = 24f; return Endless.Wave == 5; }),
            S("a mid boss comes on wave 5", 12f, () => { if (Find<MidBoss>() == null) KillAll(); return Find<MidBoss>() != null && !Find<MidBoss>().IsEntering; }),
            Wait(1.5f),
            Capture("endless_boss"),
            S("remember hearts and sky", 1f, () => { HeartsField.SetValue(Find<PlayerHealth>(), 2); vars["sky"] = Sky(); vars["music"] = MusicName; return true; }),
            S("beating it opens the weapon choice", 12f, () => { KillAll(); return Run().Travelling && WeaponSelect.Current != null && WeaponSelect.Current.CanPick && StepTime > 1f; }, () => vars.Remove("pick")),
            Check("one heart came back and nothing can hurt", () => Find<PlayerHealth>().Hearts == 3 && GameManager.IsStageCleared && EnemyBulletController2D.ActiveCount == 0),
            Capture("endless_weapon"),
            S("pick the upgrade", 3f, () => WeaponSelect.Current == null, () => WeaponSelect.Current.Pick(1)),
            S("the ship flies to another sky", 8f, () => Sky() != (Texture)vars["sky"] && MusicName != (string)vars["music"]),
            S("wave 6 starts there", 8f, () => Endless.Wave == 6 && !Run().Travelling && !GameManager.IsStageCleared && !Find<PlayerController>().Locked && Run().RemainingEnemies > 0),
            Check("the weapon was kept", () => Find<PlayerShooting>().Mark == 2),
            Capture("endless_wave6"),
            S("fight on", 6f, () => { SteerPlayerUnderEnemy(); return StepTime > 4f; }),
            Check("can shoot and be hurt again", () => Object.FindObjectsByType<PlayerBulletController2D>().Length > 0),
            S("waves up to 15", 90f, () => { vars["pick"] = 1; Time.timeScale = 3f; KillAll(); return Endless.Wave == 16; }),
            Check("three bosses were beaten and the weapon is at its best", () => Find<PlayerShooting>().Mark == 4, () => Find<PlayerShooting>().Mark.ToString()),
            S("at the best grade the choice offers boosts", 20f, () =>
            {
                KillAll();
                return WeaponSelect.Current != null && WeaponSelect.Current.CanPick;
            }, () => vars.Remove("pick")),
            Check("power, speed and one new weapon", () =>
            {
                WeaponSelect s = WeaponSelect.Current;
                var o = s.Offered;
                return o[0].kind == OfferKind.Power && o[1].kind == OfferKind.Speed && o[0].type == WeaponType.Vulcan && o[1].type == WeaponType.Vulcan && o[2].kind == OfferKind.New && o[2].type != WeaponType.Vulcan && o[2].mark == 4
                    && s.ribbons[0].sprite == s.boostRibbon && s.ribbons[1].sprite == s.boostRibbon && s.ribbons[2].sprite == s.newRibbon
                    && s.plateTexts[0].text.Contains("POWER +15%") && s.plateTexts[1].text.Contains("SPEED +15%") && !s.plates[2].activeSelf;
            }, () => string.Join(" / ", WeaponSelect.Current.Offered)),
            S("normal speed to look at it", 3f, () => StepTime > 0.6f, () => { Time.timeScale = 1f; ForgetAbilities(); MeasureGun(); }),   // 싸우며 얻은 카드가 섞이지 않게
            Capture("endless_boost"),
            S("take the power boost", 4f, () => WeaponSelect.Current == null, () => WeaponSelect.Current.Pick(0)),
            Check("bullets hit 15% harder", () => GunGrew(1.15f, 1f), () => (string)vars["gun"]),
            S("wave 21", 10f, () => Endless.Wave == 21 && Run().RemainingEnemies > 0),
            Check("harder than HARD now", () => Endless.Settings.bulletSpeed > Difficulty.For(DifficultyLevel.Hard).bulletSpeed && Endless.Settings.fireInterval < Difficulty.For(DifficultyLevel.Hard).fireInterval),
            S("fight there", 9f, () => { SteerPlayerUnderEnemy(); return StepTime > 7f; }),
            Check("the HUD shows the stronger gun", () => Find<WeaponHud>().nameText.text.Contains("VULCAN IV") && Find<WeaponHud>().nameText.text.Contains("x1.15"), () => Find<WeaponHud>().nameText.text),
            Capture("endless_wave21"),
            ToBossChoice("the next choice", 24),
            S("take the speed boost", 4f, () => WeaponSelect.Current == null, () => { Time.timeScale = 1f; ForgetAbilities(); MeasureGun(); WeaponSelect.Current.Pick(1); }),
            Check("it fires 15% faster", () => GunGrew(1f, 1.15f), () => (string)vars["gun"]),
            ToBossChoice("one more choice", 29),
            Check("a new weapon keeps most of the boosts", () =>
            {
                WeaponOffer o = WeaponSelect.Current.Offered[2];
                return o.kind == OfferKind.New && Mathf.Approximately(o.power, 0.15f * global::Weapons.BoostKept) && Mathf.Approximately(o.speed, 0.15f * global::Weapons.BoostKept) && WeaponSelect.Current.plateTexts[2].text.Contains("POWER +12%");
            }, () => string.Join(" / ", WeaponSelect.Current.Offered)),
            S("look at it", 3f, () => StepTime > 0.6f, () => { Time.timeScale = 1f; vars["new"] = WeaponSelect.Current.Offered[2].type; }),
            Capture("endless_boost2"),
            S("take the new weapon", 4f, () => WeaponSelect.Current == null, () => WeaponSelect.Current.Pick(2)),
            Check("it is at the best grade with the boosts", () => Find<PlayerShooting>().Weapon == (WeaponType)vars["new"] && Find<PlayerShooting>().Mark == 4 && Mathf.Approximately(Find<PlayerShooting>().BoostPower, 1.12f * 1.12f),
                () => $"{Find<PlayerShooting>().Weapon} {Find<PlayerShooting>().Mark} x{Find<PlayerShooting>().BoostPower:F3}"),
            S("game over", 6f, () => GameOverManager.IsShowing && StepTime > 3.5f, () => { vars.Remove("keepAlive"); Find<PlayerHealth>().Kill(); }),
            Check("best score and wave are saved", () => ScoreKeeper.BestEndless == ScoreKeeper.Score && Endless.BestWave == Endless.Wave && ScoreKeeper.BestFor(Difficulty.Current) == 0, () => $"{ScoreKeeper.BestEndless}, wave {Endless.BestWave}"),
            Capture("endless_gameover"),
            S("RETRY starts again from wave 1", 15f, () => !GameOverManager.IsShowing && Find<PlayerHealth>() != null && Endless.Wave == 1, () => Find<GameOverManager>().Retry()),
            WaitGameplayStart(),
            Check("with nothing carried over", () => ScoreKeeper.Score < 1000 && Find<PlayerShooting>().Mark == 1 && Find<PlayerShooting>().WeaponLevel == 1 && Find<PlayerShooting>().BoostPower == 1f, () => $"{ScoreKeeper.Score}, {Find<PlayerShooting>().Mark}"),
            S("back in the menu it is off", 15f, () => SceneManager.GetActiveScene().name == "MainMenu" && !Endless.Active && Find<BestScoreLabel>() == null, () => { Find<PauseManager>().PauseGame(); Find<PauseManager>().QuitToMainMenu(); }),
        };
    }

    /// <summary>카드 화면이 뜨고 잠깐 뒤까지 기다림</summary>
    static Step WaitCards(string name) => S(name, 8f, () => AbilitySelect.Current != null && AbilitySelect.Current.CanPick && Time.unscaledTime - (float)vars["shown"] > 0.7f,
        () => vars["shown"] = Time.unscaledTime);

    static Step PickCard(string name, Func<AbilityCard, bool> which) => S(name, 6f, () =>
    {
        AbilitySelect select = AbilitySelect.Current;
        if (select == null) return StepTime > 0.1f;
        if (select.CanPick)
            for (int i = 0; i < 3; i++) if (which(select.Offered[i])) { select.Pick(i); return false; }
        return false;
    });

    static void LevelUpNow() => Abilities.AddXp(Abilities.Need(Abilities.Level) - Abilities.Xp + 0.01f);

    /// <summary>열려 있던 카드를 마저 고르고, 다시 싸우는 상태가 될 때까지 (이때부터는 테스트가 직접 고름)</summary>
    static Step Quiet() => S("no cards left open", 8f, () =>
    {
        if (AbilitySelect.Current != null && AbilitySelect.Current.CanPick) AbilitySelect.Current.Pick(1);
        return AbilitySelect.Current == null && !Find<Arsenal>().Choosing && Abilities.Pending == 0 && Time.timeScale == 1f;
    }, () => vars["holdAbility"] = true);

    /// <summary>카드가 떠도 알아서 고르며 싸움</summary>
    static Step FightOn(string name, float seconds) => S(name, seconds * 3f + 6f, () =>
    {
        SteerPlayerUnderEnemy();
        if (AbilitySelect.Current != null || Find<Arsenal>().Choosing) return false;
        float time = Time.time - (float)vars["start"];
        return time > seconds && (Object.FindObjectsByType<Enemy>().Length > 2 || time > seconds * 2f);
    }, () => { vars.Remove("holdAbility"); vars["start"] = Time.time; });

    /// <summary>적을 여러 마리 세워 두고 보조 무기 하나만으로 싸움 (주무기는 멈춤)</summary>
    static IEnumerable<Step> TryWeapon(AbilityId id)
    {
        // 가만히 있으면 보조 무기가 느려지므로 계속 적 아래로 움직임
        yield return S($"{id} alone fights", 14f, () => { SteerPlayerUnderEnemy(); return Time.time - (float)vars["start"] > 4f && Abilities.Dealt[(int)id] > 0f; }, () =>
        {
            ForgetAbilities();
            Object.Destroy(Find<Arsenal>());
            Find<PlayerController>().gameObject.AddComponent<Arsenal>();
            Gain(id, 5);
            Abilities.AddXp(-1e6f);   // 보는 동안 카드가 뜨지 않게
            Endless.SetWave(21);   // 재는 동안 보스 웨이브까지 가지 않게
            vars["start"] = Time.time;
        });
        yield return Capture($"weapon_{id}");
        yield return S($"{id} evolves", 14f, () => { SteerPlayerUnderEnemy(); return Time.time - (float)vars["start"] > 4f && Abilities.Dealt[(int)id] > (float)vars["dealt"]; }, () => { Evolve(id); vars["start"] = Time.time; vars["dealt"] = Abilities.Dealt[(int)id]; });
        yield return Capture($"weapon_{id}_evolved");
    }

    static List<Step> AbilityCardsScenario()
    {
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<Arsenal>() != null),
            WaitGameplayStart(),
            Check("a new run has nothing", () => Abilities.Level == 1 && Abilities.Weapons.Count == 0 && Abilities.DamagePower == 1f && Abilities.Haste == 1f && Abilities.ExtraShots == 0),
            S("kills give experience", 12f, () => { KillAll(); return Abilities.Xp > 0f || Abilities.Level > 1; }, () => { MakePlayerTough(); vars["holdAbility"] = true; }),
            S("enough for a level", 1f, () => true, LevelUpNow),
            WaitCards("a level up opens the cards"),
            Check("the fight is frozen", () => Time.timeScale == 0f && !PauseManager.IsPaused && Find<Arsenal>().Choosing),
            Check("the first cards are all weapons", () => AbilitySelect.Current.Offered.Count == 3 && System.Linq.Enumerable.All(AbilitySelect.Current.Offered, c => c.kind == AbilityCardKind.Level && Abilities.Get(c.id).IsWeapon), () => string.Join(", ", AbilitySelect.Current.Offered)),
            Capture("cards_first"),
            S("rerolling changes the cards and uses it up", 3f, () => StepTime > 0.8f && Abilities.Rerolls == 0 && !AbilitySelect.Current.reroll.gameObject.activeSelf, () => { vars["count"] = Abilities.Rerolls; AbilitySelect.Current.Reroll(); }),
            PickCard("take the first", c => true),
            Check("a weapon joined", () => Abilities.Weapons.Count == 1 && Find<AbilityHud>().build.activeSelf, () => Owned()),
            S("time comes back", 3f, () => Time.timeScale == 1f && !Find<Arsenal>().Choosing),
            Quiet(),
            S("a set of three", 6f, () => AbilitySelect.Current != null && AbilitySelect.Current.CanPick && StepTime > 1.2f, () =>
            {
                ForgetAbilities();
                Gain(AbilityId.Drone, 5); Gain(AbilityId.Multi, 2); Gain(AbilityId.Saw, 3); Gain(AbilityId.Pierce, 1); Gain(AbilityId.Rocket, 2); Gain(AbilityId.Crit, 4);
                LevelUpNow();
            }),
            Check("TECH set of three with the VULCAN", () => Abilities.GunFamily == AbilityFamily.Tech && Abilities.FamilyCount(AbilityFamily.Tech) == 3 && Mathf.Approximately(Abilities.PowerOf(AbilityFamily.Tech), 1.45f) && Abilities.PowerOf(AbilityFamily.Blast) == 1f,
                () => $"{Abilities.GunFamily} {Abilities.FamilyCount(AbilityFamily.Tech)} {Abilities.PowerOf(AbilityFamily.Tech)}"),
            Check("an evolution is always offered", () => System.Linq.Enumerable.Any(AbilitySelect.Current.Offered, c => c.kind == AbilityCardKind.Evolve && c.id == AbilityId.Drone), () => string.Join(", ", AbilitySelect.Current.Offered)),
            Capture("cards_evolve"),
            S("remember the highlighted card", 1f, () => true, () =>
            {
                GameObject on = UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject;
                int at = System.Array.FindIndex(AbilitySelect.Current.cards, c => c.gameObject == on);
                vars["ahead"] = at >= 0 && AbilitySelect.Current.Offered[at].kind == AbilityCardKind.Evolve;
            }),
            PickCard("evolve", c => c.kind == AbilityCardKind.Evolve),
            Check("the drones became a squadron", () => Abilities.IsEvolved(AbilityId.Drone) && Abilities.LabelOf(AbilityId.Drone) == "SQUADRON"),
            S("time comes back again", 3f, () => Time.timeScale == 1f),
            Check("the evolved card was picked in advance", () => (bool)vars["ahead"]),
            FightOn("fight with the set", 7f),
            Capture("fight_set"),
            Quiet(),
            S("the shield takes a hit", 3f, () => StepTime > 0.4f, () => { Find<PlayerShooting>().UpgradeWeapon(); Find<PlayerShooting>().UpgradeWeapon(); Gain(AbilityId.Shield, 5); HeartsField.SetValue(Find<PlayerHealth>(), 2); vars.Remove("keepAlive"); vars["shieldUp"] = Find<Arsenal>().ShieldReady; }),
            Capture("shield"),
            S("nothing else protects the ship", 6f, () => !Find<PlayerHealth>().IsInvulnerable),
            S("no heart is lost", 2f, () => StepTime > 0.4f, () => Find<PlayerHealth>().TakeDamage(1)),
            Check("only the shield broke", () => (bool)vars["shieldUp"] && !Find<Arsenal>().ShieldReady && Find<PlayerHealth>().Hearts == 2 && Find<PlayerShooting>().WeaponLevel == 3, () => $"{vars["shieldUp"]} {Find<Arsenal>().ShieldReady} {Find<PlayerHealth>().Hearts}"),
            S("the next hit costs a heart", 2f, () => StepTime > 0.4f, () => { SetSpecial(false); InvincibleField.SetValue(Find<PlayerHealth>(), 0f); Find<PlayerHealth>().TakeDamage(1); }),
            Check("one heart less, and one weapon level less in endless too", () => Find<PlayerHealth>().Hearts == 1 && Find<PlayerShooting>().WeaponLevel == 2 && PopupSays("POWER DOWN"),
                () => $"hearts {Find<PlayerHealth>().Hearts} level {Find<PlayerShooting>().WeaponLevel}"),
            Capture("endless_power_down"),
            S("back to health", 1f, () => true, () => HeartsField.SetValue(Find<PlayerHealth>(), 3)),
            Quiet(),
            S("everything maxed: endless cards", 8f, () => AbilitySelect.Current != null && AbilitySelect.Current.CanPick && StepTime > 1.2f, () =>
            {
                MakePlayerTough();
                ForgetAbilities();
                foreach (AbilityId id in new[] { AbilityId.Meteor, AbilityId.Rocket, AbilityId.Thunder, AbilityId.Frost, AbilityId.Power, AbilityId.Split, AbilityId.Crit, AbilityId.Magnet, AbilityId.Acid, AbilityId.Rapid }) Gain(id, 5);
                foreach (AbilityId id in new[] { AbilityId.Meteor, AbilityId.Rocket, AbilityId.Thunder, AbilityId.Frost }) Evolve(id);
                HeartsField.SetValue(Find<PlayerHealth>(), 3); SetSpecial(true);
                Endless.SetWave(21);
                LevelUpNow();
            }),
            Check("OVERLOAD, OVERCLOCK and BOUNTY", () => string.Join(",", System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Select(AbilitySelect.Current.Offered, c => c.kind.ToString()), x => x)) == "Bounty,Overclock,Overload", () => string.Join(", ", AbilitySelect.Current.Offered)),
            Capture("cards_max"),
            S("power before", 1f, () => true, () => vars["power"] = Abilities.DamagePower),
            PickCard("take OVERLOAD", c => c.kind == AbilityCardKind.Overload),
            Check("everything hits harder", () => Abilities.DamagePower > (float)vars["power"], () => $"{vars["power"]} -> {Abilities.DamagePower}"),
            S("time runs", 3f, () => Time.timeScale == 1f),
            FightOn("fight with everything", 6f),
            Capture("fight_max"),
            Quiet(),
            S("only the support weapons from here", 2f, () => true, () =>
            {
                Find<PlayerShooting>().enabled = false;
            }),
        };
        for (int i = 0; i < Abilities.WeaponCount; i++) list.AddRange(TryWeapon((AbilityId)i));
        list.Add(Quiet());
        list.Add(S("a boss gives a reward card after the weapon", 30f, () =>
        {
            KillAll();
            return AbilitySelect.Current != null && AbilitySelect.Current.IsReward && AbilitySelect.Current.CanPick && Time.unscaledTime - (float)vars["shown"] > 1f;
        }, () => { vars["pick"] = 1; vars["shown"] = Time.unscaledTime; Find<PlayerShooting>().enabled = true; ForgetAbilities(); Gain(AbilityId.Drone, 1); Abilities.AddXp(-1e6f); Endless.SetWave(29); }));
        list.Add(Check("purple or better", () => System.Linq.Enumerable.All(AbilitySelect.Current.Offered, c => c.kind != AbilityCardKind.Level || c.gain >= 2 || Abilities.LevelOf(c.id) == 4), () => string.Join(", ", AbilitySelect.Current.Offered)));
        list.Add(Capture("cards_reward"));
        list.Add(PickCard("take it", c => true));
        list.Add(S("the next wave starts", 14f, () => { if (AbilitySelect.Current != null && AbilitySelect.Current.CanPick) AbilitySelect.Current.Pick(0); return !Find<EndlessManager>().Travelling && Endless.Wave == 31; }));
        return list;
    }

    /// <summary>능력 하나만 가진 상태로 바꿈 (적도 탄도 없이)</summary>
    static void Only(AbilityId id, int level)
    {
        ClearEnemies();
        ForgetAbilities();
        Object.DestroyImmediate(Find<Arsenal>());
        Find<PlayerController>().gameObject.AddComponent<Arsenal>();
        if (level > 0) Gain(id, level);
        Abilities.AddXp(-1e6f);
    }

    static float speedBefore;

    /// <summary>가만히 있으면 꺼지는 자동 조준, 정예와 되갚는 탄, 도망친 보스, 새 능력 7가지</summary>
    /// <summary>보조 무기는 탄을 하나도 지우지 않음 (진화해도), 플레이 시간은 싸우는 동안에만 흐름</summary>
    static List<Step> SkillBulletsScenario()
    {
        var list = new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<Arsenal>() != null),
            Check("no play time before the start", () => PlayTime.Seconds == 0, () => PlayTime.Milliseconds.ToString()),
            WaitGameplayStart(),
            S("an empty sky", 1f, () => true, () =>
            {
                Find<EndlessManager>().StopAllCoroutines();
                Find<ItemSpawner2D>().enabled = false;
                Find<PlayerShooting>().enabled = false;
                vars["holdAbility"] = true;
                ShieldPlayer(999f);
                Find<PlayerController>().MoveTo(Playfield.FromNormalized(0.5f, 0.25f));
            }),
            Wait(1f),
        };
        for (int k = 0; k < Abilities.WeaponCount; k++)
        {
            var id = (AbilityId)k;
            // 탄은 5초 뒤 저절로 사라지므로 그 전까지만
            list.Add(S($"{id} evolved, among still bullets", 12f, () => StepTime > 4.6f, () =>
            {
                Only(id, 5);
                Evolve(id);
                EnemyBulletController2D.DespawnAll();
                foreach (float x in new[] { 0.4f, 0.6f })
                {
                    Enemy e = Spawn<Enemy>("EnemyHeavy", x, 0.75f);
                    e.bulletPrefab = null;
                    e.maxHealth = 1000000;
                }
                var dot = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/DotBlue.prefab");
                var still = new List<GameObject>();
                for (int x = 0; x < 9; x++)
                    for (int y = 0; y < 11; y++)
                    {
                        Vector3 p = Playfield.FromNormalized(0.06f + 0.11f * x, 0.05f + 0.09f * y);
                        if (Vector2.Distance(p, Find<PlayerController>().transform.position) < 1f) continue;
                        GameObject b = Pool.Spawn(dot, p, Quaternion.identity);
                        b.GetComponent<EnemyBulletController2D>().Launch(Vector2.down, 0f);
                        still.Add(b);
                    }
                vars["still"] = still;
            }));
            if (id == AbilityId.Saw || id == AbilityId.Hole) list.Add(Capture($"bullets_{id}"));
            list.Add(Check("not one bullet is gone", () => ((List<GameObject>)vars["still"]).TrueForAll(b => b.activeInHierarchy), () => $"{((List<GameObject>)vars["still"]).FindAll(b => !b.activeInHierarchy).Count} of {((List<GameObject>)vars["still"]).Count} gone"));
            list.Add(Check("while it fought", () => Abilities.Dealt[(int)id] > 0f));
        }
        list.AddRange(new[]
        {
            Check("play time ran while fighting", () => PlayTime.Seconds > 45, () => PlayTime.Text(PlayTime.Seconds)),
            Check("and is on the screen", () => Find<PlayTimeLabel>().GetComponent<TMPro.TMP_Text>().text == "TIME " + PlayTime.Text(PlayTime.Seconds), () => Find<PlayTimeLabel>().GetComponent<TMPro.TMP_Text>().text),
            S("it stops in the pause menu", 4f, () => StepTime > 1.5f, () => { Find<PauseManager>().PauseGame(); vars["played"] = PlayTime.Milliseconds; }),
            Check("not a moment longer", () => PlayTime.Milliseconds == (int)vars["played"], () => $"{vars["played"]} -> {PlayTime.Milliseconds}"),
            S("goes on", 3f, () => PlayTime.Milliseconds > (int)vars["played"] + 200, () => Find<PauseManager>().ResumeGame()),
            S("it stops while cards are open", 6f, () => Find<Arsenal>().Choosing, () => { vars["holdAbility"] = true; LevelUpNow(); }),
            S("wait", 4f, () => StepTime > 1.5f, () => vars["played"] = PlayTime.Milliseconds),
            Check("not a moment longer", () => PlayTime.Milliseconds == (int)vars["played"], () => $"{vars["played"]} -> {PlayTime.Milliseconds}"),
        });
        return list;
    }

    static List<Step> NewSkillsScenario()
    {
        PlayerHealth Life() => Find<PlayerHealth>();
        Enemy Foe(string prefab, float x, float y, int health)
        {
            Enemy e = Spawn<Enemy>(prefab, x, y);
            e.bulletPrefab = null;
            e.maxHealth = health;
            return e;
        }
        void Put(float x, float y) => Find<PlayerController>().MoveTo(Playfield.FromNormalized(x, y));
        return new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<Arsenal>() != null),
            WaitGameplayStart(),
            S("an empty sky", 1f, () => true, () =>
            {
                Find<EndlessManager>().StopAllCoroutines();
                Find<ItemSpawner2D>().enabled = false;
                Find<PlayerShooting>().enabled = false;
                vars["holdAbility"] = true;
                Endless.SetWave(3);
                ShieldPlayer(999f);
                Only(AbilityId.Drone, 5);
                Put(0.5f, 0.2f);
            }),
            // 자동 조준
            S("staying still turns automatic aim off", 4f, () => Arsenal.IsIdle && StepTime > 2f, () => vars["foe"] = Foe("EnemyHeavy", 0.5f, 0.75f, 5000)),
            Capture("idle"),
            S("support weapons slow down", 6f, () => StepTime > 3f, () => vars["dealt"] = Abilities.Dealt[(int)AbilityId.Drone]),
            S("and wake up when the ship moves", 6f, () => { Put(0.5f + 0.1f * Mathf.Sin(Time.time * 4f), 0.2f); return StepTime > 3f; }, () => { vars["still"] = Abilities.Dealt[(int)AbilityId.Drone] - (float)vars["dealt"]; vars["dealt"] = Abilities.Dealt[(int)AbilityId.Drone]; }),
            Check("moving does far more damage", () => Abilities.Dealt[(int)AbilityId.Drone] - (float)vars["dealt"] > 1.8f * (float)vars["still"], () => $"still {vars["still"]:F0}, moving {Abilities.Dealt[(int)AbilityId.Drone] - (float)vars["dealt"]:F0}"),
            S("automatic aim ignores enemies far to the side", 3f, () => { Put(0.08f + 0.03f * Mathf.Sin(Time.time * 6f), 0.2f); return StepTime > 2.2f; }, () => { Only(AbilityId.Drone, 5); Foe("EnemyHeavy", 0.88f, 0.75f, 5000); }),
            Check("none of them was hit", () => Abilities.Dealt[(int)AbilityId.Drone] == 0f, () => Abilities.Dealt[(int)AbilityId.Drone].ToString("F1")),
            // 정예와 되갚는 탄
            S("an elite is tougher and glows", 3f, () => StepTime > 1.2f, () =>
            {
                Only(AbilityId.Drone, 0);
                Put(0.15f, 0.12f);
                Endless.SetWave(20);
                Enemy plain = Foe("Enemy2_0", 0.35f, 0.7f, 100), elite = Foe("Enemy2_0", 0.65f, 0.7f, 100);
                elite.Promote();
                vars["foe"] = elite; vars["plain"] = plain;
            }),
            Check("more health, bigger, worth more", () => ((Enemy)vars["foe"]).maxHealth > 2f * ((Enemy)vars["plain"]).maxHealth && ((Enemy)vars["foe"]).scoreValue == 2 * ((Enemy)vars["plain"]).scoreValue && ((Enemy)vars["foe"]).transform.localScale.x > ((Enemy)vars["plain"]).transform.localScale.x * 1.1f,
                () => $"{((Enemy)vars["foe"]).maxHealth} vs {((Enemy)vars["plain"]).maxHealth}"),
            Capture("elite"),
            S("a beaten elite fires back all around", 2f, () => EnemyBulletController2D.ActiveCount >= 8, () => { EnemyBulletController2D.DespawnAll(); ((Enemy)vars["foe"]).bulletPrefab = LoadPrefab("Enemy2_0").GetComponent<Enemy>().bulletPrefab; ((Enemy)vars["foe"]).TakeDamage(99999); }),
            Wait(0.25f),
            Capture("revenge"),
            // 능력
            S("CHAIN BLAST: a dying enemy hurts its neighbour", 6f, () =>
            {
                var a = (Enemy)vars["later"]; var b = (Enemy)vars["foe"];
                if (a && a.IsAlive && a.Targetable && b.Targetable) { b.transform.position = a.transform.position + Vector3.right; a.TakeDamage(99999); }
                return Abilities.Dealt[(int)AbilityId.Chain] > 0f;
            }, () =>
            {
                Only(AbilityId.Chain, 5);
                Endless.SetWave(3);
                Enemy a = Foe("Enemy", 0.45f, 0.7f, 200), b = Foe("Enemy", 0.56f, 0.7f, 200);
                vars["foe"] = b; vars["later"] = a;
            }),
            Check("by its own share", () => { var b = (Enemy)vars["foe"]; return b.IsAlive && Mathf.Abs(b.Health / b.maxHealth - (1f - Abilities.ChainShare)) < 0.05f; }, () => $"{((Enemy)vars["foe"]).Health:F0} of {((Enemy)vars["foe"]).maxHealth}"),
            S("FINISHER ends enemies that are almost gone", 6f, () =>
            {
                var a = (Enemy)vars["foe"];
                if (!a || !a.IsAlive) return Abilities.Dealt[(int)AbilityId.Finisher] > 0f;
                if (a.Targetable && a.Health > a.maxHealth * 0.99f) Arsenal.Strike(a, a.maxHealth * 0.85f, Abilities.Gun);   // 85%를 깎으면 나머지는 저절로
                return false;
            }, () =>
            {
                Only(AbilityId.Finisher, 5);
                vars["foe"] = Foe("Enemy", 0.5f, 0.7f, 200);
            }),
            S("SLOW FIELD slows bullets near the ship", 3f, () => StepTime > 0.5f, () =>
            {
                Only(AbilityId.Slow, 5);
                Put(0.5f, 0.3f);
            }),
            Capture("slow_field"),
            Check("by its share", () => Mathf.Approximately(Abilities.SlowShare, 0.38f), () => Abilities.SlowShare.ToString()),
            S("BERSERK grows with lost hearts", 1f, () => true, () => { Only(AbilityId.Berserk, 5); HeartsField.SetValue(Life(), 3); speedBefore = Abilities.DamagePower; HeartsField.SetValue(Life(), 1); }),
            Check("30% for each heart", () => speedBefore == 1f && Mathf.Approximately(Abilities.DamagePower, 1.6f), () => $"{speedBefore} -> {Abilities.DamagePower}"),
            S("REPAIR gives a heart back after enough kills", 4f, () => Life().Hearts == 2, () =>
            {
                Only(AbilityId.Repair, 5);
                HeartsField.SetValue(Life(), 1);
                Enemy a = Foe("Enemy", 0.5f, 0.7f, 10);
                for (int i = 0; i < Abilities.RepairKills; i++) Arsenal.OnKill(a);
            }),
            Capture("repair"),
            S("DRIFT is only for a moving ship", 4f, () => { if (StepTime < 1f) return false; speedBefore = Abilities.Haste; return true; }, () => { HeartsField.SetValue(Life(), 3); Only(AbilityId.Drift, 5); }),
            S("moving", 3f, () => { Put(0.5f + 0.25f * Mathf.Sin(Time.time * 3f), 0.2f); return StepTime > 0.8f && Abilities.Haste > 1.3f; }),
            Check("not while still", () => speedBefore == 1f, () => speedBefore.ToString()),
            S("NERVE grows with grazing", 2f, () => StepTime > 0.2f, () => { Only(AbilityId.Nerve, 5); speedBefore = Abilities.DamagePower; }),
            S("a dozen grazes", 2f, () => Abilities.DamagePower > 1.45f, () => typeof(ScoreKeeper).GetProperty("Graze").SetValue(null, ScoreKeeper.Graze + 12)),
            S("and fades away", 9f, () => Abilities.DamagePower == 1f),
            // 도망친 보스
            S("a boss wave", 25f, () => Find<MidBoss>() != null && !Find<MidBoss>().IsEntering, () =>
            {
                Only(AbilityId.Drone, 1);
                Object.DestroyImmediate(Find<Arsenal>());
                Find<EndlessManager>().StopAllCoroutines();
                typeof(GameManager).GetField("killedEnemies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(GameManager.instance, GameManager.instance.totalEnemies);
                Endless.SetWave(5);
                Find<EndlessManager>().StartCoroutine("Run");
            }),
            S("it runs away when time is up", 8f, () => Find<EndlessManager>().Travelling, () => { vars["score"] = ScoreKeeper.Score; HeartsField.SetValue(Life(), 2); SetSpellTime(0.2f); }),
            Wait(0.8f),
            Capture("boss_escaped"),
            S("no reward: straight to the next sky", 14f, () => { if (WeaponSelect.Current != null || AbilitySelect.Current != null) throw new Exception("a fled boss gave a reward"); return Endless.Wave == 6 && !Find<EndlessManager>().Travelling; }),
            Check("and no heart", () => Life().Hearts == 2, () => Life().Hearts.ToString()),
        };
    }

    /// <summary>첫 판의 조작 안내: 적이 기다리고, 움직여 보면 사라지고, 다시는 나오지 않음</summary>
    static List<Step> GuideScenario(bool phone)
    {
        var list = new List<Step>();
        if (phone)
        {
            list.Add(BecomePhone());
            list.Add(S("touch", 1f, () => TouchControls.Active, () => Finger(1, new Vector2(500, 300))));
            list.Add(S("lift", 1f, () => true, () => Lift(1, new Vector2(500, 300))));
        }
        list.Add(S("the guide shows on the first run", 40f, () => { if (StoryIntroManager.IsPlaying) Press(Key.Escape); return ControlGuide.IsShowing; }));
        list.Add(Wait(1f));
        list.Add(Check("for this device", () => Find<ControlGuide>().picture.sprite == (phone ? Find<ControlGuide>().touch : Find<ControlGuide>().keyboard)));
        list.Add(Capture("guide"));
        list.Add(S("enemies wait", 3f, () => StepTime > 1.5f));
        list.Add(Check("none came", () => Enemy.AliveCount == 0 && PlayerPrefs.GetInt(phone ? "GuideTouch" : "GuideKeys", 0) == 1));
        list.Add(S("moving around closes it", 4f, () => { Find<PlayerController>().transform.position += Vector3.right * (Mathf.Cos(Time.time * 3f) * 8f * Time.deltaTime); return !ControlGuide.IsShowing; }));
        list.Add(S("then they come", 8f, () => Enemy.AliveCount > 0));
        list.Add(S("the next run starts right away", 30f, () => Enemy.AliveCount > 0 && StepTime > 2f, () => { GameManager.isRetry = true; SceneManager.LoadScene(SceneManager.GetActiveScene().name); }));
        list.Add(Check("without the guide", () => !ControlGuide.IsShowing));
        if (phone)
        {
            // 폰을 돌리면 멈춤
            list.Add(S("turning the phone pauses the game", 3f, () => PauseManager.IsPaused, () => { Playfield.ScreenSizeOverride = new Vector2Int(Playfield.ScreenSizeOverride.y, Playfield.ScreenSizeOverride.x); Playfield.RefreshLayout(); }));
            list.Add(Wait(0.3f));
            list.Add(Check("the wave banner does not cover the menu", () => Find<WaveBanner>().GetComponent<CanvasGroup>().alpha == 0f));
            list.Add(Capture("turned"));
        }
        return list;
    }

    /// <summary>폰 세로 화면의 카드와 무기 칸, 손가락으로 고르기</summary>
    static List<Step> PhoneAbilityScenario() => new List<Step>
    {
        BecomePhone(),
        S("touch", 1f, () => TouchControls.Active, () => Finger(1, new Vector2(500, 300))),
        S("scene ready", 10f, () => Find<Arsenal>() != null, () => { vars["holdAbility"] = true; Lift(1, new Vector2(500, 300)); }),
        WaitGameplayStart(),
        S("experience", 5f, () => AbilitySelect.Current != null && AbilitySelect.Current.CanPick && StepTime > 1.5f, () => { MakePlayerTough(); LevelUpNow(); }),
        Capture("cards_first"),
        S("tap the second card", 5f, () => AbilitySelect.Current == null && Abilities.Weapons.Count == 1, () => TapButton("Card2")),
        S("time comes back", 3f, () => Time.timeScale == 1f),
        S("a steering finger is not a tap", 4f, () => AbilitySelect.Current != null && StepTime > 2f, () => { Finger(5, new Vector2(540, 700)); LevelUpNow(); }),
        Check("the cards wait until it is lifted", () => !AbilitySelect.Current.CanPick),
        S("lifting it picks nothing", 2f, () => StepTime > 0.6f, () => Lift(5, new Vector2(540, 700))),
        Check("still open", () => AbilitySelect.Current != null && AbilitySelect.Current.CanPick && Abilities.Weapons.Count == 1),
        S("pick one", 3f, () => AbilitySelect.Current == null, () => TapButton("Card1")),
        S("a rich build", 8f, () => AbilitySelect.Current != null && AbilitySelect.Current.CanPick && StepTime > 1.5f, () =>
        {
            ForgetAbilities();
            Gain(AbilityId.Thunder, 5); Gain(AbilityId.Crit, 3); Gain(AbilityId.Beam, 3); Gain(AbilityId.Frost, 2); Gain(AbilityId.Mine, 4); Gain(AbilityId.Acid, 2); Gain(AbilityId.Shield, 1); Gain(AbilityId.Rapid, 5);
            LevelUpNow();
        }),
        Capture("cards_evolve"),
        PickCard("evolve", c => c.kind == AbilityCardKind.Evolve),
        S("time comes back again", 3f, () => Time.timeScale == 1f),
        FightOn("fight with it", 7f),
        Capture("fight_set"),
    };

    /// <summary>무한 모드를 wave웨이브로 건너뛰고, 다음 보스를 잡아 무기 선택 화면까지 감</summary>
    static Step ToBossChoice(string name, int wave) => S(name, 30f, () =>
    {
        KillAll();
        return WeaponSelect.Current != null && WeaponSelect.Current.CanPick;
    }, () => { vars.Remove("pick"); Time.timeScale = 3f; Endless.SetWave(wave); });

    /// <summary>강화 단계를 3으로 맞춘 총의 한 발 피해와 발사 간격을 재서 적어 둠 (강화 전후 비교용)</summary>
    static void MeasureGun() => vars["before"] = GunNow();

    static Vector2 GunNow()
    {
        PlayerShooting gun = Find<PlayerShooting>();
        const System.Reflection.BindingFlags inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        typeof(PlayerShooting).GetMethod("SetWeaponLevel", inside).Invoke(gun, new object[] { global::Weapons.LevelCount });
        var next = typeof(PlayerShooting).GetField("nextFireTime", inside);
        foreach (PlayerBulletController2D b in Object.FindObjectsByType<PlayerBulletController2D>()) Pool.Despawn(b.gameObject);
        next.SetValue(gun, Time.time);
        typeof(PlayerShooting).GetMethod("HandleNormalFire", inside).Invoke(gun, null);
        float damage = 0f;
        foreach (PlayerBulletController2D b in Object.FindObjectsByType<PlayerBulletController2D>()) damage = Mathf.Max(damage, b.damage);
        return new Vector2(damage, (float)next.GetValue(gun) - Time.time);
    }

    /// <summary>MeasureGun 뒤로 한 발이 power배 세지고 speed배 빨라졌는지</summary>
    static bool GunGrew(float power, float speed)
    {
        Vector2 before = (Vector2)vars["before"], now = GunNow();
        vars["gun"] = $"damage {before.x:F3} -> {now.x:F3}, interval {before.y:F4} -> {now.y:F4}";
        return Mathf.Abs(now.x / before.x - power) < 0.01f && Mathf.Abs(before.y / now.y - speed) < 0.02f;
    }

    /// <summary>폰으로 하는 무한 모드: 왼쪽 필살기 버튼, 위쪽 막대의 WAVE, 결과 화면</summary>
    static List<Step> PhoneEndlessScenario() => new List<Step>
    {
        BecomePhone(),
        S("touch", 1f, () => TouchControls.Active, () => Finger(1, new Vector2(500, 300))),
        WaitGameplayStart(),
        S("the wave banner shows", 3f, () => Find<WaveBanner>().GetComponent<CanvasGroup>().alpha > 0.99f, MakePlayerTough),
        Wait(0.3f),
        Capture("wave"),
        Check("the bar says WAVE 1", () => Find<EndlessManager>().waveText.text == "WAVE 1", () => Find<EndlessManager>().waveText.text),
        Check("the special button is on the left", () => ButtonPosition(TouchButton.Kind.Special).x < Playfield.ScreenSize.x * 0.3f, () => ButtonPosition(TouchButton.Kind.Special).ToString()),
        S("fight", 9f, () => { SteerPlayerUnderEnemy(); return StepTime > 7f; }),
        Capture("fight"),
        S("no card in the way", 6f, () => { if (AbilitySelect.Current != null && AbilitySelect.Current.CanPick) AbilitySelect.Current.Pick(1); return StepTime > 0.5f && AbilitySelect.Current == null && !Find<Arsenal>().Choosing && Abilities.Pending == 0 && Time.timeScale == 1f; }, () => Lift(1, new Vector2(500, 300))),
        S("special with the left thumb", 2f, () => Find<PlayerShooting>().IsLaserFiring, () => { SetSpecial(true); Tap(TouchButton.Kind.Special, 6); }),
        Wait(0.5f),
        Capture("laser"),
        S("a fully upgraded gun", 1f, () => true, () => Find<PlayerShooting>().SetWeapon(WeaponType.Gatling, 4, 0.3f, 0.15f)),
        ToBossChoice("the boost choice", 24),
        S("look at it", 3f, () => StepTime > 0.6f, () => Time.timeScale = 1f),
        Capture("boost"),
        S("tap the speed card", 5f, () => WeaponSelect.Current == null && Mathf.Approximately(Find<PlayerShooting>().SpeedBoost, 0.3f), () => TapButton("Card2")),
        S("the next wave", 12f, () => !Find<EndlessManager>().Travelling && Find<EndlessManager>().RemainingEnemies > 0),
        S("fight with it", 6f, () => { SteerPlayerUnderEnemy(); return StepTime > 4f; }),
        Capture("boosted"),
        S("game over", 7f, () => GameOverManager.IsShowing && StepTime > 4f, () => { vars.Remove("keepAlive"); ScoreKeeper.AddBonus(25000); Find<PlayerHealth>().Kill(); }),
        Check("my place appears", () => Find<ResultPanel>().bestText.text.Contains("RANKING"), () => Find<ResultPanel>().bestText.text),
        Capture("gameover"),
        S("tap RANKING", 5f, () => RankingScreen.Current != null && RankingScreen.Current.Shown != null && StepTime > 1f, () => TapButton("RankingButton")),
        Capture("ranking"),
    };

    static string Owned()
    {
        string s = "";
        foreach (AbilityId id in Abilities.Weapons) s += $"{id}{(Abilities.IsEvolved(id) ? "*" : Abilities.LevelOf(id).ToString())} ";
        s += "+ ";
        foreach (AbilityId id in Abilities.Passives) s += $"{id}{Abilities.LevelOf(id)} ";
        return s;
    }

    /// <summary>지난번에 물어본 뒤로 무기마다 준 피해의 비율</summary>
    static string DealtShare()
    {
        float total = 0f;
        foreach (float d in Abilities.Dealt) total += d;
        var parts = new List<(float d, string s)>();
        for (int i = 0; i < Abilities.Dealt.Length; i++)
            if (Abilities.Dealt[i] > 0f) parts.Add((Abilities.Dealt[i], $"{(i == Abilities.Gun ? "Gun" : ((AbilityId)i).ToString())} {Abilities.Dealt[i] / total:P0}"));
        parts.Sort((a, b) => b.d.CompareTo(a.d));
        Array.Clear(Abilities.Dealt, 0, Abilities.Dealt.Length);
        return $"{total:F0}hp " + string.Join(" ", parts.ConvertAll(p => p.s));
    }

    /// <summary>능력을 바로 얻음 (카드를 고른 것처럼)</summary>
    static void Gain(AbilityId id, int level) => Abilities.Apply(new AbilityCard(AbilityCardKind.Level, id, level));
    /// <summary>아무 능력도 없는 상태로 (지금 든 총의 계열은 그대로 셈)</summary>
    static void ForgetAbilities()
    {
        Abilities.BeginRun();
        Abilities.SetGun(Find<PlayerShooting>().Weapon);
    }
    /// <summary>무거운 장면을 몇 번에 나눠 그리는지 (적을수록 폰에서 빠름). 그리는 순서를 로그에 적음</summary>
    static List<Step> DrawCallsScenario(bool phone)
    {
        var list = new List<Step>();
        if (phone) list.Add(BecomePhone());
        list.Add(WaitGameplayStart());
        list.Add(S("a full set of weapons", 3f, () => StepTime > 1f, () =>
        {
            MakePlayerTough();
            ForgetAbilities();
            Object.DestroyImmediate(Find<Arsenal>());
            Find<PlayerController>().gameObject.AddComponent<Arsenal>();
            foreach (AbilityId id in new[] { AbilityId.Drone, AbilityId.Saw, AbilityId.Rocket, AbilityId.Thunder }) { Gain(id, 5); Evolve(id); }
            foreach (AbilityId id in new[] { AbilityId.Multi, AbilityId.Split, AbilityId.Pierce, AbilityId.Chain, AbilityId.Rapid, AbilityId.Crit }) Gain(id, 5);
            Abilities.AddXp(-1e6f);
            Endless.SetWave(21);
        }));
        list.Add(S("fight", 12f, () => { SteerPlayerUnderEnemy(); KeepPlayerAlive(); Abilities.AddXp(-1e6f); return StepTime > 3f; }));
        list.Add(S("time every script", 20f, () => { SteerPlayerUnderEnemy(); KeepPlayerAlive(); Abilities.AddXp(-1e6f); SampleProfile(); return StepTime > 6f && Enemy.AliveCount >= 3 && EnemyBulletController2D.ActiveCount > 20; }, StartProfile));
        list.Add(S("report the times", 1f, () => { ReportProfile(); return true; }));
        list.Add(Capture("drawcalls"));
        list.Add(S("list what is drawn", 60f, DumpFrame, () => Time.timeScale = 0f));
        list.Add(S("go on", 1f, () => true, () => Time.timeScale = 1f));
        return list;
    }

    static readonly Dictionary<string, int> dirtied = new Dictionary<string, int>();
    static readonly List<(string name, RectTransform rect)> watched = new List<(string, RectTransform)>();
    static int profileFrames;

    /// <summary>프로파일러를 켜고 (60프레임으로 맞춰 5초쯤 담김), 화면 글자·그림이 얼마나 자주 다시 짜이는지도 셈</summary>
    static void StartProfile()
    {
        dirtied.Clear(); watched.Clear();
        profileFrames = 0;
        Application.targetFrameRate = 60;
        UnityEditorInternal.ProfilerDriver.ClearAllFrames();
        UnityEditorInternal.ProfilerDriver.profileEditor = false;
        UnityEditorInternal.ProfilerDriver.enabled = true;
        UnityEngine.Profiling.Profiler.enabled = true;

        foreach (UnityEngine.UI.Graphic g in Object.FindObjectsByType<UnityEngine.UI.Graphic>(FindObjectsInactive.Include))
        {
            string name = g.name + " <" + (g.transform.parent != null ? g.transform.parent.name : "") + ">";
            void Count(string kind) { string key = kind + " " + name; dirtied[key] = dirtied.TryGetValue(key, out int n) ? n + 1 : 1; }
            g.RegisterDirtyVerticesCallback(() => Count("verts"));
            g.RegisterDirtyLayoutCallback(() => Count("layout"));
            g.RegisterDirtyMaterialCallback(() => Count("material"));
        }
        foreach (RectTransform rect in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include))
        {
            rect.hasChanged = false;
            watched.Add((rect.name + " <" + (rect.parent != null ? rect.parent.name : "") + ">", rect));
        }
    }

    static int lastSampled = -1;
    static void SampleProfile()
    {
        if (Time.frameCount == lastSampled) return;
        lastSampled = Time.frameCount;
        profileFrames++;
        foreach (var (name, rect) in watched)
        {
            if (rect == null || !rect.hasChanged) continue;
            rect.hasChanged = false;
            if (!rect.gameObject.activeInHierarchy) continue;
            string key = "moved " + name;
            dirtied[key] = dirtied.TryGetValue(key, out int n) ? n + 1 : 1;
        }
    }

    static void ReportProfile()
    {
        UnityEngine.Profiling.Profiler.enabled = false;
        UnityEditorInternal.ProfilerDriver.enabled = false;
        Application.targetFrameRate = -1;
        var self = new Dictionary<string, (double ms, double bytes, double calls)>();
        var children = new List<int>();
        int frames = 0;
        for (int f = UnityEditorInternal.ProfilerDriver.firstFrameIndex; f <= UnityEditorInternal.ProfilerDriver.lastFrameIndex; f++)
        {
            using var view = UnityEditorInternal.ProfilerDriver.GetHierarchyFrameDataView(f, 0, UnityEditor.Profiling.HierarchyFrameDataView.ViewModes.MergeSamplesWithTheSameName, UnityEditor.Profiling.HierarchyFrameDataView.columnDontSort, false);
            if (view == null || !view.valid) continue;
            frames++;
            var stack = new Stack<int>();
            stack.Push(view.GetRootItemID());
            while (stack.Count > 0)
            {
                int id = stack.Pop();
                string name = view.GetItemName(id);
                var now = self.TryGetValue(name, out var old) ? old : (0, 0, 0);
                self[name] = (now.Item1 + view.GetItemColumnDataAsFloat(id, UnityEditor.Profiling.HierarchyFrameDataView.columnSelfTime),
                              now.Item2 + view.GetItemColumnDataAsFloat(id, UnityEditor.Profiling.HierarchyFrameDataView.columnGcMemory),
                              now.Item3 + view.GetItemColumnDataAsFloat(id, UnityEditor.Profiling.HierarchyFrameDataView.columnCalls));
                view.GetItemChildren(id, children);
                foreach (int child in children) stack.Push(child);
            }
        }
        if (frames == 0) throw new Exception("the profiler kept no frames");
        var names = new List<string>(self.Keys);
        names.Sort((a, b) => self[b].ms.CompareTo(self[a].ms));
        for (int i = 0; i < names.Count && i < 70; i++)
            Debug.Log($"[TIME] {self[names[i]].ms / frames,7:F4} ms  x{self[names[i]].calls / frames,6:F1}  {names[i]}");
        names.Sort((a, b) => self[b].bytes.CompareTo(self[a].bytes));
        for (int i = 0; i < names.Count && i < 25 && self[names[i]].bytes > 0; i++)
            Debug.Log($"[ALLOC] {self[names[i]].bytes / frames,8:F1} B/frame  {names[i]}");
        Debug.Log($"[TIME] frames {frames}");

        var most = new List<string>(dirtied.Keys);
        most.Sort((a, b) => dirtied[b].CompareTo(dirtied[a]));
        for (int i = 0; i < most.Count && i < 40; i++) Debug.Log($"[DIRTY] {dirtied[most[i]],4} of {profileFrames}  {most[i]}");
    }

    /// <summary>화면에 있는 것들을 그리는 순서대로 늘어놓고, 그림이나 재질이 바뀌는 곳(= 따로 그려야 하는 곳)을 셈</summary>
    static bool DumpFrame()
    {
        var items = new List<(int layer, int order, float z, string key, string name)>();
        foreach (Renderer r in Object.FindObjectsByType<Renderer>())
        {
            if (!r.enabled || !r.gameObject.activeInHierarchy || !r.isVisible && !(r is SpriteRenderer)) continue;
            string texture = r is SpriteRenderer s ? (s.sprite != null ? s.sprite.texture.name : "(none)") : r.sharedMaterial != null && r.sharedMaterial.mainTexture != null ? r.sharedMaterial.mainTexture.name : "(none)";
            if (r is SpriteRenderer hidden && (hidden.sprite == null || hidden.color.a <= 0f)) continue;
            string material = r.sharedMaterial != null ? r.sharedMaterial.name + "#" + (uint)r.sharedMaterial.GetHashCode() % 1000 : "(none)";
            string key = $"{r.GetType().Name} tex={texture} mat={material}{(r.HasPropertyBlock() ? " +block" : "")}";
            items.Add((SortingLayer.GetLayerValueFromID(r.sortingLayerID), r.sortingOrder, r.transform.position.z, key, r.name));
        }
        items.Sort((a, b) => a.layer != b.layer ? a.layer.CompareTo(b.layer) : a.order != b.order ? a.order.CompareTo(b.order) : b.z.CompareTo(a.z));
        int breaks = 0;
        string last = null;
        var run = new List<string>();
        void Flush()
        {
            if (last == null) return;
            Debug.Log($"[DRAW] world {breaks,3}: x{run.Count,3} {last}  e.g. {run[0]}");
            run.Clear();
        }
        foreach (var item in items)
        {
            string key = $"L{item.layer} o{item.order} | {item.key}";
            if (key != last) { Flush(); breaks++; last = key; }
            run.Add(item.name);
        }
        Flush();
        Debug.Log($"[DRAW] world renderers {items.Count}, groups {breaks}");

        int uiTotal = 0;
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>())
        {
            if (!canvas.isActiveAndEnabled) continue;
            string previous = null;
            int changes = 0, shown = 0;
            var kinds = new Dictionary<string, int>();
            foreach (UnityEngine.UI.Graphic g in canvas.GetComponentsInChildren<UnityEngine.UI.Graphic>(false))
            {
                if (!g.isActiveAndEnabled || g.canvas != canvas || g.canvasRenderer.cull || g.canvasRenderer.GetInheritedAlpha() <= 0f || g.color.a <= 0f) continue;
                if (g is UnityEngine.UI.Image image && image.sprite == null && image.color.a <= 0f) continue;
                string key = $"tex={(g.mainTexture != null ? g.mainTexture.name : "(none)")} mat={g.materialForRendering.name}";
                shown++;
                kinds[key] = kinds.TryGetValue(key, out int n) ? n + 1 : 1;
                if (key != previous) { changes++; previous = key; }
            }
            if (shown == 0) continue;
            uiTotal += kinds.Count;
            Debug.Log($"[DRAW] canvas {canvas.name} (order {canvas.sortingOrder}, {(canvas.isRootCanvas ? "root" : "nested")}): {shown} graphics, {kinds.Count} kinds, {changes} changes in order");
            foreach (var kind in kinds) Debug.Log($"[DRAW]     x{kind.Value,3} {kind.Key}");
        }
        Debug.Log($"[DRAW] ui kinds in all {uiTotal}");
        return true;
    }

    static void Evolve(AbilityId id) => Abilities.Apply(new AbilityCard(AbilityCardKind.Evolve, id, 1));

    /// <summary>나온 적 = 쓰러뜨린 적 + 살아 있는 적. 어긋나면 보스 웨이브가 보스를 두고 끝나거나 영영 안 끝남</summary>
    static void CheckEnemyCount()
    {
        int made = Find<EnemySpawner2D>().SpawnedCount, alive = Enemy.AliveCount;
        int killed = (int)typeof(GameManager).GetField("killedEnemies", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(GameManager.instance);
        if (made > GameManager.instance.totalEnemies || made != killed + alive)
            throw new Exception($"enemy count is off in wave {Endless.Wave}: total {GameManager.instance.totalEnemies}, made {made}, killed {killed}, alive {alive}");
    }

    /// <summary>봇이 무한 모드를 죽지 않고 계속하며 웨이브마다 걸린 시간과 맞은 횟수를 잰다 (난이도 곡선 확인용)</summary>
    /// <remarks>
    /// PLAY_WEAPON: 그 무기로 시작 / PLAY_FROM: 그 웨이브부터 최고 등급 무기로 시작
    /// PLAY_CARDS: smart(조합을 노림, 기본)·random / PLAY_MISS: 적에게서 벗어나 있는 시간의 비율 (0~1)
    /// PLAY_BUILD: 처음부터 갖고 있을 능력들 (쉼표로, 모두 최고 레벨) / PLAY_PICK: power·speed(한쪽만 강화), new(최고 등급 뒤에는 매번 새 무기로 바꿈), 없으면 번갈아 강화
    /// </remarks>
    static List<Step> PlayEndlessScenario()
    {
        string picks = Environment.GetEnvironmentVariable("PLAY_PICK") ?? "";
        int from = int.Parse(Environment.GetEnvironmentVariable("PLAY_FROM") ?? "1");
        int last = int.Parse(Environment.GetEnvironmentVariable("PLAY_WAVES") ?? "25");
        return new List<Step>
        {
            S("scene ready", 10f, () => Find<EndlessManager>() != null && Find<PlayerHealth>() != null),
            WaitGameplayStart(),
            S("play endless", 500f, () =>
            {
                PlayerController player = Find<PlayerController>();
                if (player == null) return false;
                if (Time.timeScale == 1f) Time.timeScale = PlaySpeed;
                vars["most"] = Mathf.Max((int)vars["most"], EnemyBulletController2D.ActiveCount);
                if (Find<PlayerHealth>().IsInvulnerable) vars["safe"] = (float)vars["safe"] + Time.deltaTime;
                CheckEnemyCount();
                bool shield = Find<Arsenal>().ShieldReady;
                if ((bool)vars["shield"] && !shield) vars["blocked"] = (int)vars["blocked"] + 1;
                vars["shield"] = shield;
                if ((int)vars["wave"] != Endless.Wave)
                {
                    PlayerShooting shooting = player.GetComponent<PlayerShooting>();
                    if (shooting.Mark == global::Weapons.MarkCount) vars["pick"] = picks == "new" ? 2 : picks == "power" ? 0 : picks == "speed" ? 1 : shooting.PowerBoost <= shooting.SpeedBoost ? 0 : 1;
                    Log($"ENDLESS w{vars["wave"]}: {Time.time - (float)vars["t1"]:F0}s hits {vars["hits"]}+{vars["blocked"]} safe {(float)vars["safe"] / Mathf.Max(0.1f, Time.time - (float)vars["t1"]):P0} bul {vars["most"]} left {Find<EndlessManager>().RemainingEnemies} {shooting.Weapon} {shooting.Mark}/{shooting.WeaponLevel} lv{Abilities.Level} {Owned()} | {DealtShare()}");
                    vars["wave"] = Endless.Wave; vars["t1"] = Time.time; vars["hits"] = 0; vars["most"] = 0; vars["safe"] = 0f; vars["blocked"] = 0;
                    if (Endless.Wave % 4 == 0) TestCapture.Save($"endless_{Endless.Wave}");
                }
                // 하트는 마음대로 줄어들되 0이 되기 전에 되돌림: 실제로는 언제 끝났을지 함께 적음
                if (Find<PlayerHealth>().Hearts == 1)
                {
                    if (!vars.ContainsKey("dead")) { vars["dead"] = true; Log($"ENDLESS would be on the last heart: wave {Endless.Wave}, {Time.time - (float)vars["t0"]:F0}s, score {ScoreKeeper.Score}"); }
                }
                if (!GameManager.IsStageCleared) PlayStep(player);
                if (Endless.Wave <= last) return false;
                Time.timeScale = 1f;
                return true;
            }, () =>
            {
                vars["safe"] = 0f; vars["blocked"] = 0; vars["shield"] = false;
                vars["cards"] = Environment.GetEnvironmentVariable("PLAY_CARDS") ?? "smart";
                string missing = Environment.GetEnvironmentVariable("PLAY_MISS");
                if (!string.IsNullOrEmpty(missing)) { vars["miss"] = float.Parse(missing, System.Globalization.CultureInfo.InvariantCulture); vars["missUntil"] = 0f; vars["missBy"] = 0f; }
                vars["pick"] = 1; vars["hits"] = 0; vars["most"] = 0; vars["wave"] = 1; vars["t0"] = vars["t1"] = Time.time; vars["special"] = 0f;
                DodgeBot.Reset();
                string gun = Environment.GetEnvironmentVariable("PLAY_WEAPON");
                if (!string.IsNullOrEmpty(gun)) Find<PlayerShooting>().SetWeapon(Enum.Parse<WeaponType>(gun), from > 15 ? global::Weapons.MarkCount : 1);
                string build = Environment.GetEnvironmentVariable("PLAY_BUILD");
                if (!string.IsNullOrEmpty(build))
                    foreach (string one in build.Split(','))
                    {
                        AbilityId id = Enum.Parse<AbilityId>(one);
                        Gain(id, Abilities.MaxLevel);
                        if (Abilities.CanEvolve(id)) Evolve(id);
                    }
                else if (from > 1) SkipCards(from);
                if (from > 1) { Endless.SetWave(from - 1); vars["wave"] = from - 1; Find<PlayerShooting>().UpgradeWeapon(); }
                Find<PlayerHealth>().Damaged += _ => vars["hits"] = (int)vars["hits"] + 1;
                MakePlayerTough();
                Time.timeScale = PlaySpeed;
            }),
        };
    }

    static List<Step> BossScenario() => new List<Step>
    {
        WaitGameplayStart(),
        CheckMusic("Boss"),
        CheckVoice("boss"),
        Wait(0.8f),
        Capture("warning"),
        S("boss enters", 30f, () => Find<Boss>() != null && Find<Boss>().HasEntered(), MakePlayerTough),
        S("boss fires", 15f, () => EnemyBulletController2D.ActiveCount > 0),
        Check("boss faces down", () => Find<Boss>().transform.right.y < -0.95f || Mathf.Abs(Find<Boss>().transform.eulerAngles.z - 90f) < 1f),
        Check("spell card name, time and bonus are shown", () =>
        {
            SpellHud hud = Find<SpellHud>();
            vars["hud"] = $"{hud.nameText.text}, {hud.timeText.text}s, {hud.bonusText.text}";
            return hud.nameText.text == "SCARLET FAN" && hud.card.alpha > 0f && SpellCard.Current != null && SpellCard.Current.TimeLeft < 45f;
        }, () => (string)vars["hud"]),
        S("boss marker follows below", 3f, () => Find<EnemyMarker>() != null && Find<EnemyMarker>().sprite.color.a > 0.4f &&
            Mathf.Abs(Find<EnemyMarker>().transform.position.x - Find<Boss>().transform.position.x) < 0.2f && Find<EnemyMarker>().transform.position.y < Playfield.Bottom + 0.5f),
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
        Check("phase change drops a weapon item", () => Object.FindObjectsByType<SpecialItem>().Length > 0),
        Check("bullets turn into score pieces", () => ScoreGem.ActiveCount > 10, () => ScoreGem.ActiveCount.ToString()),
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
        // 맞으면 "위험" 음성이 끼어들어 마지막 페이즈 음성을 확인할 수 없으므로, 그때까지 맞지 않게 함
        S("phase 2 attacks after transition", 8f, () => !Find<Boss>().IsInvulnerable && EnemyBulletController2D.ActiveCount > 40, () => ShieldPlayer(5f)),
        Wait(1.5f),
        Capture("phase2"),
        S("phase 3 starts below 33%", 8f, () =>
        {
            Boss boss = Find<Boss>();
            vars["p3x"] = boss.transform.position.x;
            return boss.PhaseIndex == 2;
        }, () =>
        {
            foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>()) Object.Destroy(item.gameObject);
            HeartsField.SetValue(Find<PlayerHealth>(), 2);
            DamageBossTo(0.3f);
        }),
        Check("phase 3 drops a heart because one is missing", () =>
        {
            foreach (SpecialItem item in Object.FindObjectsByType<SpecialItem>()) if (item.type == SpecialItem.ItemType.Heart) return true;
            return false;
        }),
        CheckVoice("boss_final"),
        CheckMusic("BossFinal"),
        Wait(1.2f),
        S("phase 3 flower blooms", 6f, () => CountBullets("DotPink") > 60),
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
        CheckVoice("ending1"),
        CheckMusic("Story_Sound"),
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
        CheckVoice("victory"),
        CheckMusic("Result"),
        S("result counts up to the score", 5f, () => Find<ClearUIManager>().clearPanel.GetComponent<ResultPanel>().scoreText.text == ScoreKeeper.Score.ToString()),
        S("rank is shown", 3f, () =>
        {
            ResultPanel result = Find<ClearUIManager>().clearPanel.GetComponent<ResultPanel>();
            return result.rankGroup.alpha > 0.99f && result.rankText.text == ScoreKeeper.Grade.Letter;
        }),
        Check("all three spell cards were counted", () => ScoreKeeper.SpellsFaced == 3, () => $"{ScoreKeeper.SpellsCaptured}/{ScoreKeeper.SpellsFaced}"),
        Wait(0.6f),
        CheckGrade(),
        Capture("clear"),
        S("an S clear", 6f, () => Find<ResultPanel>().rankText.text == "S" && StepTime > 3.5f, () => ShowClear(0, 3, 3, 0, 212)),
        Check("S needs nothing more", () => !Find<GradePanel>().nextGroup.gameObject.activeSelf && Find<GradePanel>().tip.sprite == Find<GradePanel>().tipPerfect),
        Capture("clear_s"),
        S("a C clear with retries", 6f, () => Find<ResultPanel>().rankText.text == "C" && StepTime > 3.5f, () => ShowClear(10, 1, 3, 6, 95)),
        Check("the biggest loss is explained", () => Find<GradePanel>().tip.sprite == Find<GradePanel>().tipRetries && Find<GradePanel>().Shown.Total == 49 && Find<GradePanel>().nextText.text == "B   +7", () => $"{Find<GradePanel>().Shown.Total}, {Find<GradePanel>().nextText.text}"),
        Capture("clear_c"),
    };
}
