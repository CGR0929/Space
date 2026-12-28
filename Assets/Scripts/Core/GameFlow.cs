/// <summary>
/// 지금 게임이 어떤 상태인지 한곳에서 확인한다 (연출 중에는 조작·사격·적 등장을 멈추기 위함).
/// </summary>
public static class GameFlow
{
    /// <summary>스토리·ROUND 등장·라운드 클리어 비행처럼 플레이어가 조작하지 않는 시간인지</summary>
    public static bool InCutscene =>
        StoryIntroManager.IsPlaying || EndingStoryManager.IsPlaying || RoundIntroManager.IsPlaying || GameManager.IsStageCleared;
}
