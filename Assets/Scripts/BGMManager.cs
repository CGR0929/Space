using UnityEngine;
using UnityEngine.Audio;

/// <summary>BGM 종류</summary>
public enum BGMType { MainMenu, InGame }

/// <summary>
/// BGM과 효과음을 한곳에서 재생하는 사운드 매니저 (Systems 프리팹에 포함, 씬이 바뀌어도 유지).
/// 스토리·엔딩 음악도 bgmSource로 재생하므로 BGM 볼륨 설정이 그대로 적용된다.
/// </summary>
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance;

    [Header("BGM 오디오 클립")]
    public AudioClip mainMenuClip;
    public AudioClip inGameClip;

    [Header("Audio 연결")]
    [Tooltip("BGM 재생용 AudioSource (출력: BGM Mixer Group)")]
    public AudioSource bgmSource;
    [Tooltip("효과음 재생용 AudioSource (출력: SFX Mixer Group)")]
    public AudioSource sfxSource;
    [Tooltip("볼륨 조절에 사용하는 Audio Mixer (SettingsManager가 사용)")]
    public AudioMixer audioMixer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (bgmSource == null) GameLog.Warn("BGMManager: BGM Source가 연결되지 않았습니다.");
        if (sfxSource == null) GameLog.Warn("BGMManager: SFX Source가 연결되지 않았습니다.");
    }

    /// <summary>지정한 종류의 BGM을 반복 재생 (이미 재생 중이면 그대로 둠)</summary>
    public void PlayBGM(BGMType type)
    {
        PlayMusic(type == BGMType.MainMenu ? mainMenuClip : inGameClip);
    }

    /// <summary>임의의 음악 클립을 BGM 채널로 반복 재생 (스토리·엔딩 음악)</summary>
    public void PlayMusic(AudioClip clip)
    {
        if (bgmSource == null || clip == null) return;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.Play();
    }

    public void StopBGM()
    {
        if (bgmSource != null) bgmSource.Stop();
    }

    /// <summary>효과음을 겹쳐서 재생</summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volumeScale);
    }
}
