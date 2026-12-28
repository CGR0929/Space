using System.Collections;
using UnityEngine;

/// <summary>
/// 보스 스테이지 진행 (싱글톤).
/// 보스를 쓰러뜨리면 폭발 연출 → 엔딩 스토리 → 클리어 화면 순서로 진행한다.
/// </summary>
public class BossGameManager : MonoBehaviour
{
    public static BossGameManager instance;

    /// <summary>보스를 쓰러뜨린 뒤인지 (일시정지 막기, 플레이어 무적 처리 등에 사용)</summary>
    public static bool IsBossDefeated => instance != null && instance.isBossDefeated;

    [Header("보스 오브젝트")]
    public GameObject boss;

    [Tooltip("보스를 쓰러뜨렸을 때 남은 하트 하나당 점수")]
    public int heartBonus = 1000;

    [Header("클리어 화면")]
    [Tooltip("보스 처치 시 활성화할 클리어 UI 패널")]
    public GameObject clearPanel;
    [Tooltip("클리어 화면 페이드인 담당 (비워두면 씬에서 자동으로 찾음)")]
    public ClearUIManager clearUIManager;

    [Header("엔딩 스토리")]
    [Tooltip("보스 처치 후 나올 엔딩 스토리 (비워두면 바로 클리어 화면)")]
    public EndingStoryManager endingStoryManager;
    [Tooltip("보스 폭발 연출을 보여준 뒤 엔딩을 시작하기까지의 시간 (초, 실제 시간)")]
    public float endingDelay = 1.5f;

    private bool isBossDefeated;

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
        BGMManager.Instance?.PlayBGM(BGMType.InGame);

        ScoreKeeper.BeginStage();
        if (clearPanel != null) clearPanel.SetActive(false);
        if (clearUIManager == null) clearUIManager = FindAnyObjectByType<ClearUIManager>();
    }

    /// <summary>보스가 쓰러졌을 때 Boss가 호출</summary>
    public void OnBossDefeated()
    {
        if (isBossDefeated) return;
        isBossDefeated = true;

        // 연출 중 플레이어가 맞지 않도록 남은 적 총알 정리
        EnemyBulletController2D.ConvertAll();
        PlayerHealth player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) ScoreKeeper.AddBonus(player.Hearts * heartBonus);
        StartCoroutine(EndingSequence());
    }

    private IEnumerator EndingSequence()
    {
        // 보스 폭발 연출(슬로 모션 포함)이 보이도록 실제 시간으로 기다림
        yield return new WaitForSecondsRealtime(endingDelay);

        if (endingStoryManager != null && !Practice.Active)
            endingStoryManager.StartEnding();
        else
            ShowClearUI();
    }

    /// <summary>클리어 UI 표시 (엔딩 스토리가 끝나면 EndingStoryManager가 호출)</summary>
    public void ShowClearUI()
    {
        // 엔딩 화면보다 위에 보이도록 클리어 패널을 맨 앞으로
        GameObject panel = clearPanel;
        if (panel == null && clearUIManager != null) panel = clearUIManager.clearPanel;
        if (panel != null) panel.transform.SetAsLastSibling();

        if (clearUIManager != null)
        {
            clearUIManager.ShowClear();
            return;
        }

        if (panel != null) panel.SetActive(true);
        Time.timeScale = 0f;
        CursorManager.SetVisible(true);
    }
}
