using UnityEngine;

/// <summary>
/// 마우스 커서의 표시 여부와 잠금 상태를 관리한다.
/// 정적 함수 SetVisible은 인스턴스가 없어도 동작한다.
/// </summary>
public class CursorManager : MonoBehaviour
{
    public static CursorManager Instance;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>true: 커서 표시, false: 커서 숨김 + 화면 중앙에 잠금</summary>
    public static void SetVisible(bool isVisible)
    {
        Cursor.visible = isVisible;
#if !UNITY_WEBGL || UNITY_EDITOR
        // 웹에서는 잠그지 않음 (브라우저가 Esc를 잠금 해제에 써 버려서 일시정지가 안 됨)
        Cursor.lockState = isVisible ? CursorLockMode.None : CursorLockMode.Locked;
#endif
    }

    /// <summary>예전 코드 호환용 (인스턴스 호출)</summary>
    public void SetCursorVisible(bool isVisible) => SetVisible(isVisible);
}
