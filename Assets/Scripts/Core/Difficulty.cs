using UnityEngine;

/// <summary>게임 난이도</summary>
public enum DifficultyLevel { Easy, Normal, Hard }

/// <summary>난이도별 목숨 수와 배율 (배율은 Normal = 원래 밸런스, 전부 1)</summary>
public class DifficultySettings
{
    /// <summary>시작할 때의 하트(목숨) 수</summary>
    public int hearts = 3;
    /// <summary>하트 아이템으로 늘릴 수 있는 최대치</summary>
    public int maxHearts = 5;
    /// <summary>아이템이 나올 때 하트일 확률</summary>
    public float heartChance = 0.2f;
    /// <summary>적·보스 탄 속도</summary>
    public float bulletSpeed = 1f;
    /// <summary>적 사격 간격 (클수록 느리게 쏨)</summary>
    public float fireInterval = 1f;
    public float enemyHealth = 1f;
    public float enemyMove = 1f;
    /// <summary>적 등장 간격</summary>
    public float spawnInterval = 1f;
    public float bossHealth = 1f;
    /// <summary>보스 탄막 한 번에 나오는 탄 수</summary>
    public float bossBullets = 1f;
    /// <summary>보스 패턴 사이 쉬는 시간</summary>
    public float bossPause = 1f;
    /// <summary>아이템 등장 간격</summary>
    public float itemInterval = 1f;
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
        // 쉬움: 탄이 느리고 적게, 적은 약하게, 아이템은 자주
        new DifficultySettings
        {
            hearts = 4, maxHearts = 6, heartChance = 0.25f,
            bulletSpeed = 0.75f, fireInterval = 1.4f, enemyHealth = 0.7f, enemyMove = 0.8f, spawnInterval = 1.15f,
            bossHealth = 0.7f, bossBullets = 0.7f, bossPause = 1.35f, itemInterval = 0.7f,
        },
        new DifficultySettings(),
        // 어려움: 탄이 빠르고 촘촘하게, 적은 단단하게
        new DifficultySettings
        {
            hearts = 2, maxHearts = 4, heartChance = 0.15f,
            bulletSpeed = 1.25f, fireInterval = 0.7f, enemyHealth = 1.35f, enemyMove = 1.25f, spawnInterval = 0.8f,
            bossHealth = 1.4f, bossBullets = 1.3f, bossPause = 0.75f, itemInterval = 1.25f,
        },
    };

    private static DifficultyLevel? current;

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

    public static DifficultySettings Settings => table[(int)Current];

    /// <summary>화면에 표시할 이름</summary>
    public static string Label => Current.ToString().ToUpperInvariant();

    /// <summary>난이도를 나타내는 색 (선택 카드와 같은 색)</summary>
    public static Color LabelColor => Current switch
    {
        DifficultyLevel.Easy => new Color(0.37f, 0.88f, 0.95f),
        DifficultyLevel.Hard => new Color(1f, 0.33f, 0.27f),
        _ => new Color(1f, 0.65f, 0.16f),
    };

    /// <summary>체력처럼 1 이상이어야 하는 정수에 배율 적용</summary>
    public static int Scale(int value, float multiplier) => Mathf.Max(1, Mathf.RoundToInt(value * multiplier));

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => current = null;
}
