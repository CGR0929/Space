using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 무한 모드 진행: 웨이브를 만들어 스포너에 넘기고, 다 잡거나 시간이 지나면 다음 웨이브를 부른다.
/// 웨이브가 오르면 적이 몇 대 남았을 때 다음 웨이브가 겹쳐 온다.
/// 다섯 웨이브마다 중간 보스가 나오고, 잡으면 무기와 보상 카드를 고른 뒤 다른 우주로 날아가 이어서 싸운다. 놓치면 보상이 없다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class EndlessManager : GameManager
{
    /// <summary>무리로 나올 수 있는 적 한 종류</summary>
    [System.Serializable]
    public class Foe
    {
        public GameObject prefab;
        [Tooltip("처음 나올 수 있는 웨이브")]
        public int fromWave = 1;
        [Tooltip("한 무리의 수")]
        public int count = 2;
        [Tooltip("이만큼 웨이브가 지날 때마다 한 대씩 늘어남")]
        public float growEvery = 5f;
        public int maxCount = 6;
        public float interval = 0.7f;
        [Tooltip("뽑힐 가능성 (다른 적과의 비율)")]
        public float weight = 1f;
    }

    [Header("무한 모드: 적")]
    public Foe[] foes;
    [Tooltip("다섯 웨이브마다 차례로 나오는 중간 보스")]
    public GameObject[] bosses;
    [Tooltip("보스와 함께 나오는 편대")]
    public GameObject guard;
    [Tooltip("중간 보스가 한 바퀴 돌 때마다 더 단단해지는 비율")]
    public float bossGrowth = 0.45f;
    [Tooltip("적을 다 잡지 못해도 이 시간이 지나면 다음 웨이브가 옴 (초)")]
    public float waveTime = 24f;
    [Tooltip("웨이브 사이의 쉬는 시간 (초)")]
    public float waveGap = 0.7f;

    [Header("무한 모드: 화면")]
    public WaveBanner waveBanner;
    [Tooltip("지금 웨이브 번호")]
    public TMP_Text waveText;
    [Tooltip("보스를 넘길 때마다 바뀌는 배경 (첫 번째부터 차례로)")]
    public MultiBackgroundScroll background;
    public Texture[] skies;
    [Header("무한 모드: 보너스")]
    [Tooltip("웨이브를 넘길 때마다 웨이브 번호에 곱해서 받는 점수")]
    public int waveBonus = 50;

    private readonly List<EnemyWave> groups = new List<EnemyWave>();
    private EnemySpawner2D spawner;
    private Foe lastFoe;
    private Arsenal arsenal;

    /// <summary>보스를 넘기고 다음 우주로 가는 중인지 (테스트용)</summary>
    public bool Travelling { get; private set; }

    protected override void Awake()
    {
        base.Awake();
        if (!Endless.Active) Endless.Begin();   // 씬을 바로 열었을 때
    }

    protected override void Start()
    {
        spawner = FindAnyObjectByType<EnemySpawner2D>();
        spawner.Play(System.Array.Empty<EnemyWave>(), 0);   // 씬에 적힌 무리는 쓰지 않음 (첫 웨이브 전에 하나라도 나오면 적 수가 어긋남)
        base.Start();
        totalEnemies = 0;
        UpdateEnemyCountUI();
        ShowWave();
        SetSky(0);
        foreach (Foe foe in foes) EnemySpawner2D.Prewarm(foe.prefab);
        arsenal = player.gameObject.AddComponent<Arsenal>();
        FairPlay.Watch(gameObject, player);
        RankingService.BeginRun();
        StartCoroutine(Run());
    }

    protected override void OnAllKilled() { }   // 다음 웨이브는 Run이 부름

    private IEnumerator Run()
    {
        yield return null;
        while (RoundIntroManager.IsPlaying || ControlGuide.IsShowing) yield return null;

        while (true)
        {
            bool boss = Endless.IsBossWave(Endless.Wave);
            ShowWave();
            if (waveBanner != null) waveBanner.Show(Endless.Wave, boss);
            BGMManager.Instance?.PlaySFX(boss ? ProceduralSfx.SpellStart : ProceduralSfx.WeaponSelect, 0.35f);

            BuildWave(Endless.Wave);
            totalEnemies += CountGroups();
            UpdateEnemyCountUI();
            spawner.Play(groups.ToArray(), Mathf.Min(16, 6 + Endless.Wave / 3));
            int fled = MidBoss.Escapes;

            // 다음이 보스 웨이브면 다 잡아야 넘어가고, 아니면 조금 남았을 때 겹쳐서 옴
            int left = boss || Endless.IsBossWave(Endless.Wave + 1) ? 0 : Endless.OverlapAt(Endless.Wave);
            for (float time = 0f; !(spawner.Finished && RemainingEnemies <= left) && (boss || time < waveTime || !spawner.Finished); time += Time.deltaTime)
                yield return null;
            if (!PlayerAlive) yield break;

            ScoreKeeper.AddBonus(waveBonus * Endless.Wave);
            if (boss) yield return Travel(MidBoss.Escapes == fled);
            else yield return new WaitForSeconds(RemainingEnemies == 0 ? waveGap : 0f);
            if (!PlayerAlive) yield break;
            Endless.SetWave(Endless.Wave + 1);
            RankingService.Mark();
        }
    }

    private bool PlayerAlive => player != null && player.IsAlive;

    private void OnEnable() => Playfield.LayoutChanged += ShowWave;
    private void OnDisable() => Playfield.LayoutChanged -= ShowWave;

    /// <summary>세로 화면에는 "WAVE" 제목이 따로 없어 글에 함께 씀</summary>
    private void ShowWave()
    {
        if (waveText != null) waveText.SetText(Playfield.IsPortrait ? "WAVE {0}" : "{0}", Endless.Wave);
    }

    // ───────────── 웨이브 만들기 ─────────────

    private int CountGroups()
    {
        int n = 0;
        foreach (EnemyWave g in groups) n += g.count;
        return n;
    }

    private void BuildWave(int wave)
    {
        groups.Clear();
        float pace = Mathf.Max(0.5f, 1f - wave * 0.025f);
        if (Endless.IsBossWave(wave))
        {
            // 처음 두 보스는 혼자, 그 뒤로는 편대를 거느리고, 20웨이브부터는 둘이 이어서 나옴
            int turn = wave / Endless.BossEvery - 1;
            int guards = wave < 15 ? 0 : Mathf.Min(3, wave / 10);
            for (int i = 0; i < (wave >= Endless.TwinBossWave ? 2 : 1); i++)
            {
                groups.Add(new EnemyWave
                {
                    prefab = bosses[(turn + i) % bosses.Length], count = 1, delay = i == 0 ? 1.4f : 0.8f, waitClear = true,
                    // 보스는 시간 안에 못 잡으면 달아나므로 후반 체력 증가를 반만 받음
                    toughness = (1f + bossGrowth * (turn / bosses.Length)) / Mathf.Sqrt(Endless.SurgeAt(wave)),
                });
                for (int g = 0; g < guards; g++) groups.Add(new EnemyWave { prefab = guard, count = 5, interval = 0.1f, delay = 5.5f });
            }
            return;
        }

        int count = Mathf.Min(7, 3 + wave / 5);
        for (int i = 0; i < count; i++)
        {
            Foe foe = PickFoe(wave);
            groups.Add(new EnemyWave
            {
                prefab = foe.prefab, interval = foe.interval * pace,
                count = Mathf.Min(foe.maxCount, foe.count + Mathf.FloorToInt((wave - foe.fromWave) / Mathf.Max(0.5f, foe.growEvery))),
                delay = i == 0 ? 0.5f : 1.8f * pace,
            });
        }
        // 정예를 무리마다 한 대씩 나눠 줌
        for (int i = 0, elites = Endless.ElitesAt(wave); i < elites; i++)
        {
            EnemyWave group = groups[(i + wave) % groups.Count];
            if (group.elites < group.count) group.elites++;
        }
    }

    /// <summary>나올 수 있는 적 가운데 하나 (바로 앞 무리와는 다른 종류로)</summary>
    private Foe PickFoe(int wave)
    {
        float total = 0f;
        foreach (Foe f in foes)
            if (f.fromWave <= wave && f != lastFoe) total += f.weight;
        float roll = Random.value * total;
        Foe picked = foes[0];
        foreach (Foe f in foes)
        {
            if (f.fromWave > wave || f == lastFoe) continue;
            picked = f;
            roll -= f.weight;
            if (roll <= 0f) break;
        }
        return lastFoe = picked;
    }

    // ───────────── 다음 우주로 ─────────────

    /// <summary>보스를 넘긴 뒤: 잡았으면 하트 하나를 되찾고 무기와 보상 카드를 고른 다음, 위로 날아가 새 배경에서 다시 시작</summary>
    private IEnumerator Travel(bool beaten)
    {
        Travelling = true;
        IsStageCleared = true;
        EnemyBulletController2D.DespawnAll(withEffect: true);
        foreach (SpecialItem item in FindObjectsByType<SpecialItem>()) item.Collect(player.gameObject);

        if (beaten)
        {
            player.GainHeart();
            string bonus = AddClearBonus();
            // SPELL BREAK 글이 사라진 뒤에 WAVE CLEAR가 나오게
            yield return SpellHud.WaitMessages();
            BGMManager.Instance?.PlaySFX(ProceduralSfx.RoundClear, 0.6f);
            Narrator.Say("clear", interrupt: true, cooldown: 20f);
            if (banner != null && clearSprite != null) StartCoroutine(banner.Play(clearSprite, clearLineColor, clearHold, bonus));
            yield return new WaitForSeconds(selectDelay);

            yield return WeaponSelect.Choose(player.GetComponent<PlayerShooting>());
            Abilities.AddReroll();
            yield return arsenal.Reward();
        }
        else
        {
            // 놓친 보스는 아무것도 주지 않음
            SpellHud.Message("BOSS ESCAPED", "NO REWARD", new Color(1f, 0.5f, 0.45f));
            yield return SpellHud.WaitMessages(2.6f);
        }

        PlayerFlight flight = player.GetComponent<PlayerFlight>();
        yield return flight.FlyOut();
        yield return ScreenFader.Cover(() =>
        {
            SetSky(Endless.Wave / Endless.BossEvery);
            flight.PrepareFlyIn();
        }, playfieldOnly: true);
        yield return flight.FlyIn(Playfield.FromNormalized(0.5f, 0.14f));

        ScoreKeeper.BeginStage();   // 무피격·필살기 보너스를 다시 셈
        IsStageCleared = false;
        Travelling = false;
    }

    /// <summary>몇 번째 우주인지에 맞춰 배경과 음악을 바꿈</summary>
    private void SetSky(int sector)
    {
        if (background != null && skies != null && skies.Length > 0) background.SetTexture(skies[sector % skies.Length]);
        if (sector > 0) BGMManager.Instance?.PlayStage(sector);
    }
}
