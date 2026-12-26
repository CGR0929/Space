using System.Collections;
using UnityEngine;

/// <summary>
/// 보스 스테이지 전용 게임 매니저입니다. (싱글톤)
/// 보스를 쓰러뜨리면 폭발 연출 → 엔딩 스토리 → 클리어 화면 순서로 진행합니다.
/// </summary>
public class BossGameManager : MonoBehaviour
{
    // [추가] 싱글톤 인스턴스 (외부에서 쉽게 접근 가능)
    public static BossGameManager instance;

    /// <summary>
    /// 보스를 쓰러뜨린 뒤인지 여부 (일시정지 막기, 플레이어 무적 처리 등에 사용)
    /// </summary>
    public static bool IsBossDefeated => instance != null && instance.isBossDefeated;

    [Header("🎯 보스 오브젝트")]
    [Tooltip("씬에 있는 보스 오브젝트 (HP바 연동 등에 사용)")]
    public GameObject boss; // [수정] 주석 명확화 (현재 코드에서는 직접 사용되진 않음)

    [Header("🎉 클리어 화면")]
    [Tooltip("보스 처치 시 활성화할 클리어 UI 패널")]
    public GameObject clearPanel;
    [Tooltip("클리어 화면 페이드인을 담당하는 매니저 (비워두면 씬에서 자동으로 찾음)")]
    public ClearUIManager clearUIManager;

    [Header("🎬 엔딩 스토리")]
    [Tooltip("보스 처치 후 나올 엔딩 스토리 매니저 (비워두면 바로 클리어 화면)")]
    public EndingStoryManager endingStoryManager;
    [Tooltip("보스 폭발 연출을 보여준 뒤 엔딩을 시작하기까지의 시간 (초)")]
    public float endingDelay = 1.5f;

    private bool isBossDefeated = false; // 중복 호출 방지용

    private void Awake()
    {
        // [추가] 싱글톤 인스턴스 설정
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
        // [수정] BGM 매니저가 존재할 경우에만 인게임 BGM 재생
        BGMManager.Instance?.PlayBGM(BGMType.InGame);

        // [추가] 클리어 패널은 처음에 비활성화
        if (clearPanel != null)
            clearPanel.SetActive(false);

        if (clearUIManager == null)
            clearUIManager = FindAnyObjectByType<ClearUIManager>();
    }

    /// <summary>
    /// 보스가 쓰러졌을 때 호출되는 함수입니다. (Boss.cs의 Die()에서 호출)
    /// </summary>
    public void OnBossDefeated()
    {
        // [추가] 이미 패배 처리가 되었다면 중복 실행 방지
        if (isBossDefeated) return;
        isBossDefeated = true;

        Debug.Log("🎉 보스 처치! 폭발 연출 후 엔딩 스토리로 이동");

        // 남아 있는 적 총알 정리 (연출 중 플레이어가 맞지 않도록)
        EnemyBulletController2D.DestroyAll();

        StartCoroutine(EndingSequence());
    }

    private IEnumerator EndingSequence()
    {
        // 보스 폭발 이펙트가 보이도록 잠시 기다림
        yield return new WaitForSeconds(endingDelay);

        if (endingStoryManager != null)
        {
            endingStoryManager.StartEnding();
        }
        else
        {
            // 엔딩 스토리가 없으면 바로 클리어 UI 표시
            ShowClearUI();
        }
    }

    /// <summary>
    /// 클리어 UI를 표시합니다. (엔딩 스토리가 끝나면 EndingStoryManager가 호출)
    /// </summary>
    public void ShowClearUI()
    {
        Debug.Log("🏆 클리어 화면 표시");

        // 엔딩 화면보다 위에 보이도록 클리어 패널을 맨 앞으로
        GameObject panel = clearPanel;
        if (panel == null && clearUIManager != null)
            panel = clearUIManager.clearPanel;
        if (panel != null)
            panel.transform.SetAsLastSibling();

        // 페이드인 + 시간 정지 + 커서 표시는 ClearUIManager가 담당
        if (clearUIManager != null)
        {
            clearUIManager.ShowClear();
            return;
        }

        if (panel != null)
            panel.SetActive(true);

        // 클리어 시 커서 보이기
        CursorManager.Instance?.SetCursorVisible(true);
    }
}
