#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>웹 페이지에서 자동 플레이 프로그램의 흔적을 봄 (Plugins/WebGL/PageGuard.jslib). 웹이 아니면 늘 깨끗함</summary>
public static class PageGuard
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int PageGuard_Fakes();
    [DllImport("__Internal")] private static extern int PageGuard_Hooked();
    /// <summary>페이지가 열린 뒤로 버린 가짜 입력의 수</summary>
    public static int Fakes => PageGuard_Fakes();
    /// <summary>게임을 불러오는 길목에 다른 스크립트가 끼어들었는지</summary>
    public static bool Hooked => PageGuard_Hooked() != 0;
#else
    public static int Fakes => 0;
    public static bool Hooked => false;
#endif
}
