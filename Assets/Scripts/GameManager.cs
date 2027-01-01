using System.Collections;
using UnityEngine;
using TMPro;

/// <summary>
/// 일반 스테이지 진행: 남은 적 수 표시. 모두 처치하면 다음 무기를 고르고, 기체가 날아가는 연출 뒤 다음 씬으로 이동.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    /// <summary>다시 시작(Retry)으로 씬을 불렀는지 (오프닝 스토리 건너뛰기용)</summary>
    public static bool isRetry = false;

    [Header("적 정보")]
    [Tooltip("스포너의 웨이브에서 자동으로 계산됨")]
    public int totalEnemies = 10;
    protected int killedEnemies = 0;

    [Header("다음 씬 설정")]
    public string nextSceneName = "Stage2";

    [Header("라운드 클리어 연출")]
    public RoundBanner banner;
    public Sprite clearSprite;
    public Color clearLineColor = new Color(0.31f, 0.85f, 0.96f);
    [Tooltip("ROUND CLEAR 글자가 머무는 시간 (초)")]
    public float clearHold = 0.75f;
    [Tooltip("마지막 폭발을 보여준 뒤 무기 선택 화면이 뜰 때까지 (초)")]
    public float selectDelay = 1.15f;
    [Header("라운드 클리어 보너스")]
    public int heartBonus = 300;
    public int noHitBonus = 1000;
    public int noLaserBonus = 500;
    [Tooltip("이번 라운드에서 탄을 스친 횟수에 곱하는 점수")]
    public int grazeBonus = 10;

    [Header("UI 설정")]
    [Tooltip("남은 적 수를 표시할 TextMeshPro")]
    public TextMeshProUGUI enemyCountText;

    /// <summary>적을 처치할 때마다 호출되는 이벤트</summary>
    public System.Action onEnemyKilled;

    public int RemainingEnemies => Mathf.Max(0, totalEnemies - killedEnemies);
    public int KilledEnemies => killedEnemies;
    public PlayerHealth Player => player;

    /// <summary>적을 모두 처치해 다음 라운드로 넘어가는 중인지 (무적, 사격·일시정지 막기)</summary>
    public static bool IsStageCleared { get; protected set; }

    protected PlayerHealth player;

    protected virtual void Awake()
    {
        IsStageCleared = false;
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        instance = null;
        IsStageCleared = false;
    }

    protected virtual void Start()
    {
        // 스토리 중에는 StoryIntroManager가, 그 뒤에는 RoundIntroManager가 음악을 관리
        if (!StoryIntroManager.IsPlaying)
            BGMManager.Instance?.PlayBGM(BGMType.InGame);

        player = FindAnyObjectByType<PlayerHealth>();
        EnemySpawner2D spawner = FindAnyObjectByType<EnemySpawner2D>();
        if (spawner != null && spawner.TotalCount > 0) totalEnemies = spawner.TotalCount;
        ScoreKeeper.BeginStage();
        CursorManager.SetVisible(false);
        UpdateEnemyCountUI();
    }

    public void OnEnemyKilled()
    {
        if (IsStageCleared) return;

        killedEnemies++;
        UpdateEnemyCountUI();
        onEnemyKilled?.Invoke();

        // 플레이어가 이미 쓰러졌다면 (남은 총알이 마지막 적을 맞힌 경우) 게임 오버가 우선
        if (killedEnemies >= totalEnemies && (player == null || player.IsAlive)) OnAllKilled();
    }

    /// <summary>마지막 적까지 처치함 (무한 모드에서는 EndlessManager가 다음 웨이브를 부름)</summary>
    protected virtual void OnAllKilled()
    {
        IsStageCleared = true;
        StartCoroutine(StageClearSequence());
    }

    /// <summary>탄 정리 → ROUND CLEAR → 무기 선택 → 기체가 위로 날아감 → 다음 라운드 (연습 모드는 메뉴로)</summary>
    private IEnumerator StageClearSequence()
    {
        EnemyBulletController2D.DespawnAll(withEffect: true);
        PlayerShooting shooting = player != null ? player.GetComponent<PlayerShooting>() : null;
        if (shooting != null)
        {
            // 화면에 남은 총 강화는 놓치지 않도록 자동으로 획득 (하트는 다음 라운드에서 어차피 가득 참)
            foreach (SpecialItem item in FindObjectsByType<SpecialItem>())
                if (item.type == SpecialItem.ItemType.WeaponUp) item.Collect(player.gameObject);
        }
        string bonus = AddClearBonus();
        // 중간 보스의 SPELL BREAK 글이 사라진 뒤에 ROUND CLEAR가 나오게
        yield return SpellHud.WaitMessages();
        BGMManager.Instance?.PlaySFX(ProceduralSfx.RoundClear, 0.6f);
        Narrator.Say("clear", interrupt: true);

        if (banner != null && clearSprite != null)
            StartCoroutine(banner.Play(clearSprite, clearLineColor, clearHold, bonus));
        yield return new WaitForSeconds(selectDelay);

        if (Practice.Active)
        {
            yield return new WaitForSeconds(1f);
            ScreenFader.LoadScene("MainMenu");
            yield break;
        }

        if (shooting != null)
        {
            yield return WeaponSelect.Choose(shooting);
            shooting.CarryToNextStage();
        }

        if (player != null && player.TryGetComponent(out PlayerFlight flight))
            yield return flight.FlyOut();

        ScreenFader.LoadScene(nextSceneName, playfieldOnly: true, coverTime: 0.25f);
    }

    /// <summary>남은 하트·스치기·무피격·필살기 절약 보너스를 더하고, 배너 아래에 보여줄 글을 돌려준다</summary>
    protected string AddClearBonus()
    {
        int hearts = player != null ? player.Hearts : 0;
        int graze = ScoreKeeper.StageGraze;
        int total = hearts * heartBonus + graze * grazeBonus;
        string text = $"LIFE x{hearts} +{hearts * heartBonus}   GRAZE x{graze} +{graze * grazeBonus}";
        string extra = "";
        if (ScoreKeeper.StageHits == 0)
        {
            if (!Practice.Active) Career.Add(CareerStat.CleanRounds);
            total += noHitBonus;
            extra = $"NO DAMAGE +{noHitBonus}";
        }
        if (ScoreKeeper.StageSpecials == 0)
        {
            total += noLaserBonus;
            extra += (extra.Length > 0 ? "   " : "") + $"NO LASER +{noLaserBonus}";
        }
        ScoreKeeper.AddBonus(total);
        return extra.Length > 0 ? text + "\n" + extra : text;
    }

    protected void UpdateEnemyCountUI()
    {
        if (enemyCountText != null)
            enemyCountText.SetText("{0}", RemainingEnemies);
    }
}
