using UnityEngine;

/// <summary>
/// 화면 흔들림 (trauma 방식: 충격이 쌓일수록 세게, 시간이 지나면 잦아듦).
/// 메인 카메라에 붙이고 CameraShake.Add(0~1)로 사용한다. 일시정지·슬로 모션 중에도 자연스럽게 움직이도록 실제 시간 기준.
/// </summary>
[DisallowMultipleComponent]
public class CameraShake : MonoBehaviour
{
    [Tooltip("최대 흔들림 거리 (월드 단위)")]
    public float maxOffset = 0.3f;
    [Tooltip("최대 회전 (도)")]
    public float maxAngle = 1.2f;
    [Tooltip("초당 줄어드는 양")]
    public float decay = 1.8f;
    public float frequency = 24f;

    private static CameraShake instance;

    /// <summary>현재 흔들림으로 카메라가 밀려난 양 (플레이 영역 계산에서 빼기 위함)</summary>
    public static Vector3 Offset { get; private set; }

    /// <summary>설정 화면의 SHAKE 슬라이더 (0 = 끔, 1 = 기본). 바꾸면 바로 적용됨</summary>
    public static float Intensity
    {
        get => PlayerPrefs.GetFloat("ScreenShake", 1f);
        set
        {
            PlayerPrefs.SetFloat("ScreenShake", Mathf.Clamp01(value));
            if (instance != null) instance.intensity = Mathf.Clamp01(value);
        }
    }

    private float trauma;
    private Vector3 basePosition;
    private Quaternion baseRotation;
    private float seed;
    private float intensity = 1f;

    private void Awake()
    {
        instance = this;
        basePosition = transform.localPosition;
        baseRotation = transform.localRotation;
        seed = Random.value * 100f;
        intensity = Intensity;
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
            Offset = Vector3.zero;
        }
    }

    /// <summary>흔들림 추가 (0~1). 작은 충격 0.1~0.2, 큰 폭발 0.5 이상</summary>
    public static void Add(float amount)
    {
        if (instance == null) return;
        instance.trauma = Mathf.Clamp01(instance.trauma + amount);
    }

    private void LateUpdate()
    {
        if (trauma <= 0f)
        {
            if (Offset != Vector3.zero)
            {
                transform.localPosition = basePosition;
                transform.localRotation = baseRotation;
                Offset = Vector3.zero;
            }
            return;
        }

        float shake = trauma * trauma * intensity;
        float t = Time.unscaledTime * frequency;
        Vector3 offset = new Vector3(
            (Mathf.PerlinNoise(seed, t) - 0.5f) * 2f,
            (Mathf.PerlinNoise(seed + 10f, t) - 0.5f) * 2f,
            0f) * (maxOffset * shake);
        float angle = (Mathf.PerlinNoise(seed + 20f, t) - 0.5f) * 2f * maxAngle * shake;

        transform.localPosition = basePosition + offset;
        transform.localRotation = baseRotation * Quaternion.Euler(0f, 0f, angle);
        Offset = offset;

        trauma = Mathf.Max(0f, trauma - decay * Time.unscaledDeltaTime);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        Offset = Vector3.zero;
    }
}
