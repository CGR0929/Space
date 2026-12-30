using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// 폰과 웹 브라우저에서 끊기지 않게 하는 조절 (PC용 실행 파일에서는 만들어지지 않음).
/// - 프레임이 자주 늦으면 그리는 해상도를 한 단계씩 낮춘다. 낮춰도 빨라지지 않으면 되돌린다
///   (PC 브라우저도 포함: 4K 모니터나 내장 그래픽 노트북에서는 화면 전체를 그대로 그리는 것이 가장 큰 부담)
/// - 폰의 120Hz 화면에서는 60으로 맞춰 발열로 느려지는 것을 막는다
/// - 잠깐 멈췄을 때 탄이 한 번에 멀리 건너뛰지 않게 한다
/// </summary>
public class PhonePerformance : MonoBehaviour
{
    /// <summary>폰: 화면 1점을 몇 픽셀로 그릴지. 이 화면들에서는 2배면 도트가 충분히 또렷함</summary>
    public static readonly float[] Scales = { 2f, 1.5f, 1.25f, 1f };
    /// <summary>PC 브라우저: 모니터 해상도에 곱하는 값 (화면이 커서 낮춰도 폰보다 덜 흐려 보임)</summary>
    public static readonly float[] DesktopShares = { 1f, 0.8f, 0.65f, 0.5f };

    private const string Key = "RenderStep";
    private const int WindowFrames = 90;            // 이만큼의 프레임을 모아 판단 (약 1.5초)
    private const float SlowFrame = 1f / 45f;       // 이보다 오래 걸린 프레임은 늦은 것
    private const float SlowShare = 0.3f;           // 늦은 프레임이 이 비율을 넘으면 낮춤
    private const float LongestStep = 0.07f;        // 한 프레임에 흐를 수 있는 가장 긴 시간 (초)
    private const float RetryAfter = 60f;           // 낮춰도 소용없었을 때 다시 시도하기까지 (초)
    private const float SmoothFor = 90f;            // 이만큼 매끄러우면 다음에 켤 때 한 단계 올려 봄 (초)

    private float native = 2f;
    private bool desktop;
    private int frames, slow, skip = 60;
    private float sum, slowAverage, smooth, blockedUntil;
    private bool halved, halfTried;

    /// <summary>지금 단계 (0 = 가장 또렷함)</summary>
    public int Step { get; private set; }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void RenderScale_Set(float scale);
    [DllImport("__Internal")] private static extern float RenderScale_Native();
#else
    private static void RenderScale_Set(float scale) { }
    private static float RenderScale_Native() => 3f;
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        if (Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer)
            DontDestroyOnLoad(new GameObject("PhonePerformance", typeof(PhonePerformance)));
    }

    private void Awake()
    {
        native = RenderScale_Native();
        desktop = Application.platform == RuntimePlatform.WebGLPlayer && !Application.isMobilePlatform;
        halfTried = desktop;   // PC의 고주사율 모니터는 그대로 둠
        Time.maximumDeltaTime = LongestStep;
        Apply(PlayerPrefs.GetInt(Key, 0));
    }

    private void Update()
    {
        // 멈춘 화면과 씬을 불러오는 동안의 끊김은 세지 않음
        if (Time.timeScale == 0f || ScreenFader.IsBusy) skip = 20;
        else if (skip > 0) skip--;
        else Sample(Time.unscaledDeltaTime);
    }

    /// <summary>프레임 하나를 셈 (테스트에서 직접 부르기도 함)</summary>
    public void Sample(float seconds)
    {
        if (seconds > 0.25f) return;   // 다른 앱에 다녀온 경우
        frames++;
        sum += seconds;
        if (seconds > SlowFrame) slow++;
        if (frames < WindowFrames) return;

        float average = sum / frames;
        bool isSlow = slow > frames * SlowShare;
        frames = slow = 0;
        sum = 0f;
        Judge(average, isSlow);
    }

    private void Judge(float average, bool isSlow)
    {
        // 100Hz가 넘는 화면: 두 번에 한 번만 그림. 화면이 스스로 60Hz로 내려가 30이 되면 원래대로
        if (!halved && !halfTried && average < 0.0105f) { SetHalf(true); return; }
        if (halved && average > 0.0225f) { SetHalf(false); return; }

        if (!isSlow)
        {
            slowAverage = 0f;
            smooth += average * WindowFrames;
            if (smooth > SmoothFor && Step > 0) PlayerPrefs.SetInt(Key, Step - 1);
            return;
        }

        smooth = 0f;
        if (Time.unscaledTime < blockedUntil) return;
        if (slowAverage > 0f && average > slowAverage * 0.93f)
        {
            // 해상도가 원인이 아니었음 (절전 모드 등): 흐려지기만 하므로 되돌림
            slowAverage = 0f;
            blockedUntil = Time.unscaledTime + RetryAfter;
            Change(Step - 1);
            return;
        }
        if (Step >= Scales.Length - 1) return;
        slowAverage = average;
        Change(Step + 1);
    }

    private void SetHalf(bool half)
    {
        halved = half;
        halfTried = true;
        skip = 20;
        QualitySettings.vSyncCount = half ? 2 : 1;
    }

    private void Change(int step)
    {
        Apply(step);
        PlayerPrefs.SetInt(Key, Step);
        skip = 20;
    }

    /// <summary>그 단계에서 화면 1점을 몇 픽셀로 그리는지</summary>
    public float ScaleAt(int step) => desktop ? Mathf.Min(native, 2f) * DesktopShares[step] : Mathf.Min(native, Scales[step]);

    private void Apply(int step)
    {
        Step = Mathf.Clamp(step, 0, Scales.Length - 1);
        RenderScale_Set(ScaleAt(Step));
    }
}
