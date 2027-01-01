using System;
using UnityEngine;

/// <summary>
/// 무한 모드의 기록이 정상 플레이인지 지켜본다: 고친 점수·하트, 끝나지 않는 무적, 맞아도 닳지 않는 하트, 바꾼 속도, 자동 플레이(BulletDrift, PageGuard).
/// 걸리면 게임은 그대로 이어지지만 그 판의 기록은 순위표와 최고 점수에 남지 않는다.
/// 게임 파일 자체를 고치면 여기는 건너뛸 수 있으므로, 순위표 서버가 자기 시계로 한 번 더 확인한다 (Server/api/endless.py).
/// 정상 플레이에서는 절대 넘을 수 없는 값만 본다.
/// </summary>
public class FairPlay : MonoBehaviour
{
    /// <summary>이 판에서 처음 걸린 까닭 (없으면 빈 글)</summary>
    public static string Reason { get; private set; } = "";
    public static bool Flagged => Reason.Length > 0;

    // 맞은 뒤 2초(장갑 강화를 끝까지 올리면 2.5초), 카드를 고른 뒤 1초가 가장 긴 무적
    private static readonly float LongestShield = Hangar.LongestSafeTime(2f) + 0.6f;
    // 시계를 견주는 간격 (초)과, 이만큼 이어서 어긋나면 걸리는 횟수
    private const float ClockStep = 5f;
    private const int ClockStrikes = 4;

    private PlayerHealth health;
    private float hitRadius;
    private float played, safe, slowed, nextLook;
    private double realFrom;
    private DateTime dateFrom;
    private int strikes;
    private int fakesBefore;
    // 이만큼은 다른 확장 프로그램이 어쩌다 보낸 것일 수 있음 (어차피 게임에는 전달되지 않음)
    private const int FakesAllowed = 12;

    /// <summary>싸운 시간 가운데 무적이었던 비율</summary>
    public static float SafeShare { get; private set; }

    public static void Flag(string reason)
    {
        if (!Endless.Active || Flagged) return;
        Reason = reason;
        GameLog.Warn("FairPlay: " + reason);
    }

    /// <summary>새 판을 지켜보기 시작함</summary>
    public static void Watch(GameObject host, PlayerHealth player)
    {
        Reason = "";
        SafeShare = 0f;
        FairPlay f = host.AddComponent<FairPlay>();
        f.health = player;
        f.hitRadius = player.HitRadius;
        f.MarkClock();
        f.fakesBefore = PageGuard.Fakes;
        BulletDrift.Begin();
    }

    /// <summary>탄에 맞은 직후: 하트가 닳거나, 보호막이 깨지거나, 되돌릴 기회가 열려 있어야 함</summary>
    public static void AfterHit(PlayerHealth player)
    {
        if (player.IsAlive && !player.IsInvulnerable) Flag("no damage");
    }

    private void Update()
    {
        if (Flagged || health == null) return;
        float dt = Mathf.Min(0.1f, Time.unscaledDeltaTime);   // 다른 앱에 다녀온 긴 틈은 세지 않음
        bool fighting = health.IsAlive && Time.timeScale > 0f && !GameManager.IsStageCleared && !GameFlow.InCutscene;
        if (fighting)
        {
            played += dt;
            if (health.IsInvulnerable) safe += dt;
            if (Time.timeScale < 0.9f) slowed += dt;
            SafeShare = safe / played;
        }

        if (health.ShieldLeft > LongestShield) Flag("shield");
        // 봇 시험만 빨리 돌림
        if (Time.timeScale > 1.01f && !Application.isBatchMode) Flag("speed");

        if (Time.unscaledTime < nextLook) return;
        nextLook = Time.unscaledTime + 0.5f;
        if (!ScoreKeeper.Untouched || !health.Untouched) Flag("memory");
        if (!Mathf.Approximately(health.HitRadius, hitRadius)) Flag("hitbox");
        if (played > 60f && safe > played * MaxSafeShare + 20f) Flag("always safe");
        if (played > 60f && slowed > played * 0.35f + 20f) Flag("slow motion");
        if (PageGuard.Fakes - fakesBefore > FakesAllowed) Flag("fake input");
        if (PageGuard.Hooked) Flag("page");
        LookAtClock();
    }

    /// <summary>필살기와 피격 무적을 다 합쳐도 이만큼은 넘지 않음</summary>
    private const float MaxSafeShare = 0.75f;

    /// <summary>게임의 시계와 컴퓨터의 시계가 같은 빠르기로 가는지 (컴퓨터 시각을 한 번 맞춘 것은 괜찮음)</summary>
    private void LookAtClock()
    {
        double real = Time.realtimeSinceStartupAsDouble - realFrom;
        double date = (DateTime.UtcNow - dateFrom).TotalSeconds;
        if (Math.Max(real, date) < ClockStep) return;
        strikes = date > 0 && real / date > 0.8 && real / date < 1.25 ? 0 : strikes + 1;
        if (strikes >= ClockStrikes) Flag("clock");
        MarkClock();
    }

    private void MarkClock()
    {
        realFrom = Time.realtimeSinceStartupAsDouble;
        dateFrom = DateTime.UtcNow;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        Reason = "";
        SafeShare = 0f;
    }
}
