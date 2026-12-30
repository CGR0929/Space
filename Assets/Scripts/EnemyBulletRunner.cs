using UnityEngine;

/// <summary>
/// 화면의 적 총알을 매 프레임 한꺼번에 움직인다 (탄마다 Update를 부르는 것보다 훨씬 가벼움).
/// 첫 탄이 나올 때 하나 만들어져 계속 남는다. 기체가 움직인 뒤에 확인하도록 늦게 실행된다.
/// </summary>
[DefaultExecutionOrder(100)]
public class EnemyBulletRunner : MonoBehaviour
{
    private static EnemyBulletRunner instance;

    public static void Ensure()
    {
        if (instance != null) return;
        instance = new GameObject("EnemyBulletRunner").AddComponent<EnemyBulletRunner>();
        DontDestroyOnLoad(instance.gameObject);
    }

    private void Update()
    {
        if (Time.deltaTime <= 0f) return;
        EnemyBulletController2D.MoveAll(Time.deltaTime);
        BulletDrift.Step(Time.deltaTime);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
