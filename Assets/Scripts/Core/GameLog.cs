using System.Diagnostics;

/// <summary>
/// 개발용 로그 래퍼.
/// Info는 에디터에서만 컴파일되어, 빌드에서는 호출과 문자열 생성 비용이 모두 사라진다.
/// </summary>
public static class GameLog
{
    [Conditional("UNITY_EDITOR")]
    public static void Info(string message) => UnityEngine.Debug.Log(message);

    /// <summary>설정 누락처럼 출시 빌드에서도 남겨야 하는 경고</summary>
    public static void Warn(string message) => UnityEngine.Debug.LogWarning(message);
}
