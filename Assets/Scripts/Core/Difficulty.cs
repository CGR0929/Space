using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>게임 난이도</summary>
public enum DifficultyLevel { Easy, Normal, Hard }

/// <summary>난이도별 목숨 수와 배율 (배율 1 = 프리팹에 적힌 수치 그대로)</summary>
public class DifficultySettings
{
    /// <summary>하트(목숨) 수. 시작할 때의 수이자 최대치</summary>
    public int hearts = 3;
    /// <summary>하트를 잃은 상태에서 아이템이 나올 때 하트일 확률</summary>
    public float heartChance = 0.3f;
    /// <summary>적·보스 탄 속도</summary>
    public float bulletSpeed = 1f;
    /// <summary>적 사격 간격 (클수록 느리게 쏨)</summary>
    public float fireInterval = 1f;
    public float enemyHealth = 1f;
    public float enemyMove = 1f;
    /// <summary>적 등장 간격</summary>
    public float spawnInterval = 1f;
    public float bossHealth = 1f;
    /// <summary>적·보스가 한 번에 쏘는 탄 수</summary>
    public float bulletCount = 1f;
    /// <summary>보스 패턴 사이 쉬는 시간</summary>
    public float bossPause = 1f;
    /// <summary>아이템 등장 간격</summary>
    public float itemInterval = 1f;
    /// <summary>필살기 하나를 채우는 데 필요한 코인 수</summary>
    public int coinsForSpecial = 30;
}

/// <summary>
/// 현재 난이도. 메인 메뉴의 난이도 선택 화면에서 고르고, 다음 실행 때도 기억한다.
/// 적·보스·스포너는 시작할 때 Difficulty.Settings의 배율을 자기 수치에 곱한다.
/// </summary>
public static class Difficulty
{
    private const string PrefKey = "Difficulty";

    private static readonly DifficultySettings[] table =
    {
        // 탄이 느릴수록 화면에 오래 남아 빽빽해지므로, 탄 속도를 낮춘 만큼 쏘는 간격도 늘려 둔다
        // 쉬움: 탄이 느리고 적게, 적은 약하게, 아이템은 자주
        new DifficultySettings
        {
            hearts = 4, heartChance = 0.4f,
            bulletSpeed = 0.62f, fireInterval = 1.55f, enemyHealth = 0.7f, enemyMove = 0.8f, spawnInterval = 1.15f,
            bossHealth = 0.78f, bulletCount = 0.7f, bossPause = 1.55f, itemInterval = 0.7f, coinsForSpecial = 25,
        },
        // 보통: 쉬움과 어려움의 가운데
        new DifficultySettings
        {
            hearts = 3, heartChance = 0.45f,
            bulletSpeed = 0.72f, fireInterval = 1.42f, enemyHealth = 0.82f, enemyMove = 0.9f, spawnInterval = 1.1f,
            bossHealth = 0.8f, bulletCount = 0.76f, bossPause = 1.42f, itemInterval = 0.75f, coinsForSpecial = 28,
        },
        // 어려움: 탄이 가장 빠르고 촘촘하게, 적은 단단하게
        new DifficultySettings
        {
            hearts = 2, heartChance = 0.45f,
            bulletSpeed = 0.87f, fireInterval = 1.2f, enemyHealth = 1.1f, enemyMove = 1.15f, spawnInterval = 0.95f,
            bossHealth = 1.1f, bulletCount = 1f, bossPause = 1.2f, itemInterval = 0.95f, coinsForSpecial = 35,
        },
    };

    private static DifficultyLevel? current;
    private static Scene easeScene;
    private static float stageEase;

    /// <summary>현재 난이도 (바꾸면 저장됨, 기본은 Normal)</summary>
    public static DifficultyLevel Current
    {
        get
        {
            if (current == null)
                current = (DifficultyLevel)Mathf.Clamp(PlayerPrefs.GetInt(PrefKey, (int)DifficultyLevel.Normal), 0, table.Length - 1);
            return current.Value;
        }
        set
        {
            current = value;
            PlayerPrefs.SetInt(PrefKey, (int)value);
        }
    }

    /// <summary>지금 게임의 수치 (무한 모드에서는 웨이브에 따라 계속 바뀜)</summary>
    public static DifficultySettings Settings => Endless.Active ? Endless.Settings : table[(int)Current];
    public static DifficultySettings For(DifficultyLevel level) => table[(int)level];

    /// <summary>
    /// 스토리의 앞 스테이지를 쉽게: 사격 간격에 곱하는 값 (스테이지 1은 40%, 2는 25%, 3은 12% 느리게). 적의 체력은 그 절반쯤 줄어든다.
    /// 어려움은 하트가 둘뿐이라 조금 더 봐줌 (탄이 빠르고 많은 것은 그대로)
    /// </summary>
    public static float StageEase
    {
        get
        {
            if (Endless.Active) return 1f;
            // 씬 이름을 읽으면 그때마다 문자열이 새로 만들어지므로, 씬이 바뀔 때만 다시 읽음 (적이 나올 때마다 불림)
            Scene scene = SceneManager.GetActiveScene();
            if (scene != easeScene)
            {
                easeScene = scene;
                stageEase = scene.name switch
                {
                    "Stage1" => 0.4f,
                    "Stage2" => 0.25f,
                    "Stage3" => 0.12f,
                    _ => 0f,
                };
            }
            float ease = stageEase;
            return 1f + (Current == DifficultyLevel.Hard ? 1.6f : 1f) * ease;
        }
    }

    /// <summary>마지막 보스가 쏘는 간격과 쉬는 시간에 곱하는 값: 앞 스테이지에 견줘 갑자기 막히지 않게</summary>
    public static float BossEase => Current switch
    {
        DifficultyLevel.Easy => 1.2f,
        DifficultyLevel.Hard => 1.12f,
        _ => 1.3f,
    };

    /// <summary>화면에 표시할 이름</summary>
    public static string Label => Endless.Active ? "ENDLESS" : Current.ToString().ToUpperInvariant();

    /// <summary>난이도를 나타내는 색 (선택 카드와 같은 색)</summary>
    public static Color LabelColor => Endless.Active ? new Color(0.76f, 0.58f, 1f) : Current switch
    {
        DifficultyLevel.Easy => new Color(0.37f, 0.88f, 0.95f),
        DifficultyLevel.Hard => new Color(1f, 0.33f, 0.27f),
        _ => new Color(1f, 0.65f, 0.16f),
    };

    /// <summary>체력처럼 1 이상이어야 하는 정수에 배율 적용</summary>
    public static int Scale(int value, float multiplier) => Mathf.Max(1, Mathf.RoundToInt(value * multiplier));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        current = null;
        easeScene = default;
    }
}
