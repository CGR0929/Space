using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 플레이 영역 전체를 잠깐 색으로 덮는 번쩍임 (큰 폭발·필살기·피격).
/// 씬의 UI에 하나 두고 ScreenFlash.Flash(색, 세기, 시간)로 사용한다.
/// </summary>
[RequireComponent(typeof(Image))]
public class ScreenFlash : MonoBehaviour
{
    private static ScreenFlash instance;

    private Image image;
    private Color color;
    private float strength;
    private float duration;
    private float time;

    private void Awake()
    {
        instance = this;
        image = GetComponent<Image>();
        image.raycastTarget = false;
        image.enabled = false;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    public static void Flash(Color color, float strength = 0.6f, float duration = 0.25f)
    {
        if (instance == null) return;
        // 더 센 번쩍임이 진행 중이면 덮어쓰지 않음
        float current = instance.image.enabled ? instance.CurrentAlpha : 0f;
        if (current > strength) return;

        instance.color = color;
        instance.strength = strength;
        instance.duration = Mathf.Max(0.01f, duration);
        instance.time = 0f;
        instance.image.enabled = true;
        instance.Apply();
    }

    private float CurrentAlpha => strength * (1f - Mathf.Clamp01(time / duration));

    private void Update()
    {
        if (!image.enabled) return;
        time += Time.unscaledDeltaTime;
        Apply();
        if (time >= duration) image.enabled = false;
    }

    private void Apply()
    {
        Color c = color;
        c.a = CurrentAlpha;
        image.color = c;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => instance = null;
}
