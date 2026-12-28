using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 코루틴용 간단한 트윈: 0→1로 변하는 진행도를 매 프레임 콜백에 넘겨준다.
/// unscaled=true면 일시정지(timeScale 0) 중에도 움직인다 (UI 연출용).
/// </summary>
public static class Tween
{
    /// <summary>로딩 등으로 한 프레임이 길게 끊겨도 연출이 건너뛰어지지 않게 한 프레임에 진행할 최대 시간</summary>
    private const float MaxStep = 1f / 15f;

    public static IEnumerator Run(float duration, Action<float> apply, bool unscaled = false)
    {
        if (duration <= 0f)
        {
            apply(1f);
            yield break;
        }

        float t = 0f;
        while (t < duration)
        {
            apply(t / duration);
            yield return null;
            t += Mathf.Min(unscaled ? Time.unscaledDeltaTime : Time.deltaTime, MaxStep);
        }
        apply(1f);
    }
}

/// <summary>이징 함수 모음 (입력·출력 모두 0~1)</summary>
public static class Ease
{
    public static float Linear(float t) => t;
    public static float InQuad(float t) => t * t;
    public static float OutQuad(float t) => 1f - (1f - t) * (1f - t);
    public static float InCubic(float t) => t * t * t;
    public static float OutCubic(float t) { float u = 1f - t; return 1f - u * u * u; }
    public static float InOutCubic(float t) => t < 0.5f ? 4f * t * t * t : 1f - Mathf.Pow(-2f * t + 2f, 3f) * 0.5f;
    public static float InOutSine(float t) => -(Mathf.Cos(Mathf.PI * t) - 1f) * 0.5f;

    /// <summary>목표를 살짝 지나쳤다가 돌아오는 느낌</summary>
    public static float OutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }

    /// <summary>통통 튀며 멈추는 느낌</summary>
    public static float OutElastic(float t)
    {
        if (t <= 0f) return 0f;
        if (t >= 1f) return 1f;
        const float c4 = 2f * Mathf.PI / 3f;
        return Mathf.Pow(2f, -10f * t) * Mathf.Sin((t * 10f - 0.75f) * c4) + 1f;
    }
}
