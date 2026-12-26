using UnityEngine;

/// <summary>
/// 게임이 시작될 때 Resources/Systems 프리팹(BGM·커서·설정 매니저)을 한 번 만들어 둔다.
/// 어느 씬에서 플레이를 시작해도 매니저가 항상 존재하므로 null 오류가 생기지 않는다.
/// </summary>
public static class SystemsBootstrap
{
    private const string PrefabPath = "Systems";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void CreateSystems()
    {
        if (BGMManager.Instance != null) return;

        GameObject prefab = Resources.Load<GameObject>(PrefabPath);
        if (prefab == null)
        {
            GameLog.Warn("Resources/Systems 프리팹이 없어 매니저를 만들지 못했습니다.");
            return;
        }

        GameObject systems = Object.Instantiate(prefab);
        systems.name = prefab.name;
        Object.DontDestroyOnLoad(systems);
    }
}
