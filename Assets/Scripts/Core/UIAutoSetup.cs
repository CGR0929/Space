using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬이 로드될 때마다 모든 버튼에 버튼 피드백(UIButtonSound)이 붙어 있는지 확인하고 없으면 붙인다.
/// 새 버튼을 만들어도 따로 설정할 필요가 없다.
/// </summary>
public static class UIAutoSetup
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        foreach (Button button in Object.FindObjectsByType<Button>(FindObjectsInactive.Include))
        {
            if (button.gameObject.scene != scene) continue;
            if (!button.TryGetComponent(out UIButtonSound _))
                button.gameObject.AddComponent<UIButtonSound>();
        }
    }
}
