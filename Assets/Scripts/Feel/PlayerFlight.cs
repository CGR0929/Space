using System.Collections;
using UnityEngine;

/// <summary>
/// 기체의 자동 비행 연출.
///   FlyIn  : 화면 아래에서 날아 들어와 시작 위치에 자리 잡음 (라운드 시작)
///   FlyOut : 가운데로 모인 뒤 살짝 물러났다가 위로 가속해 날아감 (라운드 클리어)
/// 비행하는 동안 조작은 잠기고, 엔진 불꽃과 배경 속도가 함께 변한다.
/// </summary>
[RequireComponent(typeof(PlayerController))]
public class PlayerFlight : MonoBehaviour
{
    [Header("등장")]
    public float flyInTime = 1.15f;
    [Tooltip("등장할 때 배경이 흐르는 속도 배율 (점점 1로)")]
    public float arriveScroll = 7f;

    [Header("떠나기")]
    [Tooltip("모이는 위치 (플레이 영역 비율 좌표)")]
    public Vector2 gatherPosition = new Vector2(0.5f, 0.24f);
    public float gatherTime = 0.6f;
    [Tooltip("출발 전에 뒤로 물러나는 거리와 시간")]
    public float chargeDistance = 0.7f;
    public float chargeTime = 0.5f;
    public float launchTime = 0.75f;
    [Tooltip("출발할 때 배경이 흐르는 속도 배율")]
    public float launchScroll = 12f;

    private struct Engine
    {
        public ParticleSystem system;
        public float rate, lifetime, size;
    }

    private PlayerController controller;
    private Engine[] engines;

    private void Awake()
    {
        controller = GetComponent<PlayerController>();
        ParticleSystem[] systems = GetComponentsInChildren<ParticleSystem>(true);
        engines = new Engine[systems.Length];
        for (int i = 0; i < systems.Length; i++)
        {
            engines[i] = new Engine
            {
                system = systems[i],
                rate = systems[i].emission.rateOverTimeMultiplier,
                lifetime = systems[i].main.startLifetimeMultiplier,
                size = systems[i].main.startSizeMultiplier,
            };
        }
    }

    private void OnDestroy()
    {
        MultiBackgroundScroll.SpeedMultiplier = 1f;
    }

    /// <summary>엔진 불꽃 세기 (1 = 평소)</summary>
    private void SetThrust(float power)
    {
        foreach (Engine e in engines)
        {
            var emission = e.system.emission;
            emission.rateOverTimeMultiplier = e.rate * power;
            var main = e.system.main;
            main.startLifetimeMultiplier = e.lifetime * Mathf.Lerp(1f, 2f, (power - 1f) / 5f);
            main.startSizeMultiplier = e.size * Mathf.Lerp(1f, 1.7f, (power - 1f) / 5f);
        }
    }

    /// <summary>화면 아래 바깥으로 옮기고 조작을 잠금 (FlyIn 전에 호출)</summary>
    public void PrepareFlyIn()
    {
        controller.Locked = true;
        MultiBackgroundScroll.SpeedMultiplier = arriveScroll;
        controller.MoveTo(new Vector2(transform.position.x, Playfield.Bottom - 2.2f));
    }

    public IEnumerator FlyIn(Vector2 target)
    {
        Vector2 from = new Vector2(target.x, Playfield.Bottom - 2.2f);
        yield return Tween.Run(flyInTime, t =>
        {
            // 빠르게 들어와 자리를 살짝 지나쳤다가 멈춤
            controller.MoveTo(Vector2.LerpUnclamped(from, target, Ease.OutBack(t)));
            SetThrust(Mathf.Lerp(6f, 1f, Ease.OutQuad(t)));
            MultiBackgroundScroll.SpeedMultiplier = Mathf.Lerp(arriveScroll, 1f, Ease.OutCubic(t));
        });
        SetThrust(1f);
        MultiBackgroundScroll.SpeedMultiplier = 1f;
        controller.Locked = false;
    }

    public IEnumerator FlyOut()
    {
        controller.Locked = true;

        // 가운데로 모이기 (멀수록 조금 더 오래)
        Vector2 start = transform.position;
        Vector2 gather = Playfield.FromNormalized(gatherPosition);
        float time = gatherTime * Mathf.Lerp(0.6f, 1.2f, Vector2.Distance(start, gather) / 6f);
        yield return Tween.Run(time, t => controller.MoveTo(Vector2.Lerp(start, gather, Ease.InOutCubic(t))));

        // 힘을 모으며 뒤로 물러남
        BGMManager.Instance?.PlaySFX(ProceduralSfx.Boost, 0.8f);
        Vector2 back = gather + Vector2.down * chargeDistance;
        yield return Tween.Run(chargeTime, t =>
        {
            Vector2 tremble = new Vector2(Mathf.Sin(Time.time * 70f) * 0.03f * t, 0f);
            controller.MoveTo(Vector2.Lerp(gather, back, Ease.OutCubic(t)) + tremble, bank: false);
            SetThrust(Mathf.Lerp(1f, 3f, t));
            MultiBackgroundScroll.SpeedMultiplier = Mathf.Lerp(1f, 2f, t);
        });

        // 출발!
        Vector3 tail = transform.position + Vector3.down * 0.6f;
        Effects.Shockwave(tail, 4.5f, new Color(0.5f, 0.9f, 1f, 0.9f), 0.45f);
        Effects.Glow(tail, 3f, new Color(0.6f, 0.95f, 1f), 0.3f);
        CameraShake.Add(0.35f);
        Vector2 exit = new Vector2(gather.x, Playfield.Top + 2.5f);
        yield return Tween.Run(launchTime, t =>
        {
            controller.MoveTo(Vector2.Lerp(back, exit, Ease.InCubic(t)), bank: false);
            SetThrust(6f);
            MultiBackgroundScroll.SpeedMultiplier = Mathf.Lerp(2f, launchScroll, Ease.InQuad(t));
        });
    }
}
