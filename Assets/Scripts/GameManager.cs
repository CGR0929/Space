using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

/// <summary>
/// 일반 스테이지 진행: 남은 적 수 표시, 모두 처치하면 다음 씬으로 이동.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager instance;

    /// <summary>다시 시작(Retry)으로 씬을 불렀는지 (오프닝 스토리 건너뛰기용)</summary>
    public static bool isRetry = false;

    [Header("적 정보")]
    public int totalEnemies = 10;
    private int killedEnemies = 0;

    [Header("다음 씬 설정")]
    public string nextSceneName = "Stage2";

    [Header("UI 설정")]
    [Tooltip("남은 적 수를 표시할 TextMeshPro")]
    public TextMeshProUGUI enemyCountText;

    /// <summary>적을 처치할 때마다 호출되는 이벤트</summary>
    public System.Action onEnemyKilled;

    public int RemainingEnemies => Mathf.Max(0, totalEnemies - killedEnemies);

    private bool loadingNext;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void Start()
    {
        // 스토리 중에는 StoryIntroManager가, 그 뒤에는 RoundIntroManager가 음악을 관리
        if (!StoryIntroManager.IsPlaying)
            BGMManager.Instance?.PlayBGM(BGMType.InGame);

        CursorManager.SetVisible(false);
        UpdateEnemyCountUI();
    }

    public void OnEnemyKilled()
    {
        if (loadingNext) return;

        killedEnemies++;
        UpdateEnemyCountUI();
        onEnemyKilled?.Invoke();

        if (killedEnemies >= totalEnemies)
        {
            loadingNext = true;
            SceneManager.LoadScene(nextSceneName);
        }
    }

    private void UpdateEnemyCountUI()
    {
        if (enemyCountText != null)
            enemyCountText.SetText("{0}", RemainingEnemies);
    }
}
