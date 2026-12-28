using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>
/// 볼륨과 해상도 설정을 저장하고 적용한다 (Systems 프리팹에 포함).
/// </summary>
public class SettingsManager : MonoBehaviour
{
    public static SettingsManager Instance;

    [Header("Audio Mixer 연결")]
    public AudioMixer audioMixer;

    public const string BGM_PARAM = "BackGroundVolume";
    public const string SFX_PARAM = "SFXVolume";
    private const string RES_WIDTH = "ResolutionWidth";
    private const string RES_HEIGHT = "ResolutionHeight";

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        // AudioMixer.SetFloat은 Awake에서 호출하면 적용되지 않으므로 Start에서 적용
        ApplySavedVolume();
        ApplySavedResolution();
    }

    /// <summary>저장된 볼륨 값 (0~1, 기본 1)</summary>
    public static float GetSavedVolume(string parameter) => PlayerPrefs.GetFloat(parameter, 1f);

    /// <summary>AudioMixer 볼륨 적용 (0~1 값을 dB로 변환). 웹에서는 믹서 조절을 믿을 수 없어서 AudioSource의 볼륨으로 대신함</summary>
    public void SetVolume(string parameter, float value)
    {
        if (Application.platform == RuntimePlatform.WebGLPlayer)
        {
            BGMManager.Instance?.SetSourceVolume(parameter == BGM_PARAM, Mathf.Clamp01(value));
            return;
        }
        if (audioMixer == null) return;
        float clamped = Mathf.Clamp(value, 0.0001f, 1f);
        audioMixer.SetFloat(parameter, Mathf.Log10(clamped) * 20f);
    }

    /// <summary>볼륨을 적용하고 저장 값도 갱신 (디스크 기록은 설정창을 닫을 때)</summary>
    public void SetAndStoreVolume(string parameter, float value)
    {
        SetVolume(parameter, value);
        PlayerPrefs.SetFloat(parameter, value);
    }

    private void ApplySavedVolume()
    {
        SetVolume(BGM_PARAM, GetSavedVolume(BGM_PARAM));
        SetVolume(SFX_PARAM, GetSavedVolume(SFX_PARAM));
    }

    /// <summary>해상도 변경 (현재 전체화면/창 모드는 그대로 유지) 후 저장</summary>
    public static void ApplyResolution(int width, int height)
    {
        Screen.SetResolution(width, height, Screen.fullScreenMode);
        PlayerPrefs.SetInt(RES_WIDTH, width);
        PlayerPrefs.SetInt(RES_HEIGHT, height);
        PlayerPrefs.Save();
    }

    private static void ApplySavedResolution()
    {
#if !UNITY_EDITOR && !UNITY_WEBGL
        if (!PlayerPrefs.HasKey(RES_WIDTH)) return;
        int width = PlayerPrefs.GetInt(RES_WIDTH);
        int height = PlayerPrefs.GetInt(RES_HEIGHT);
        if (width > 0 && height > 0 && (Screen.width != width || Screen.height != height))
            Screen.SetResolution(width, height, Screen.fullScreenMode);
#endif
    }

    public void GoToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene("MainMenu");
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void QuitGame() => Application.Quit();

    private void OnApplicationQuit() => PlayerPrefs.Save();
}
