using UnityEngine;

/// <summary>
/// 창 크기나 폰 방향이 바뀌면 화면 배치를 다시 계산하게 한다 (게임이 켜질 때 하나 만들어져 계속 남음).
/// </summary>
public class LayoutWatcher : MonoBehaviour
{
    private Vector2 lastScreenSize;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create() => DontDestroyOnLoad(new GameObject("LayoutWatcher", typeof(LayoutWatcher)));

    private void Awake() => lastScreenSize = Playfield.ScreenSize;

    private void Update()
    {
        if (Playfield.ScreenSize == lastScreenSize) return;
        lastScreenSize = Playfield.ScreenSize;
        Playfield.RefreshLayout();
    }
}
