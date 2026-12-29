using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

/// <summary>BGM 종류 (InGame은 지금 씬에 맞는 라운드 음악)</summary>
public enum BGMType { MainMenu, InGame, BossFinal, Result }

/// <summary>음악 한 곡과 음량 보정 (곡마다 녹음 크기가 달라서)</summary>
[System.Serializable]
public class MusicTrack
{
    [Tooltip("이 음악을 쓰는 씬 (라운드 음악 목록에서만 사용)")]
    public string sceneName;
    public AudioClip clip;
    [Range(0f, 1f)] public float volume = 1f;
}

/// <summary>
/// BGM과 효과음을 한곳에서 재생하는 사운드 매니저 (Systems 프리팹에 포함, 씬이 바뀌어도 유지).
/// 곡이 바뀔 때는 앞 곡이 서서히 줄면서 다음 곡으로 이어지고, 내레이션이 나올 때는 음악이 잠깐 작아진다.
/// 스토리·엔딩 음악도 같은 채널로 재생하므로 BGM 볼륨 설정이 그대로 적용된다.
/// </summary>
public class BGMManager : MonoBehaviour
{
    public static BGMManager Instance;

    [Header("BGM")]
    public MusicTrack mainMenu;
    [Tooltip("라운드별 음악 (씬 이름으로 고름, 없으면 첫 번째)")]
    public MusicTrack[] stages;
    [Tooltip("보스 마지막 페이즈")]
    public MusicTrack bossFinal;
    [Tooltip("클리어 결과 화면")]
    public MusicTrack result;
    [Tooltip("곡이 바뀔 때 앞 곡이 사라지는 시간과 새 곡이 커지는 시간 (초)")]
    public float fadeOut = 0.9f;
    public float fadeIn = 0.35f;

    [Header("Audio 연결")]
    [Tooltip("BGM 재생용 AudioSource (출력: BGM Mixer Group)")]
    public AudioSource bgmSource;
    [Tooltip("효과음 재생용 AudioSource (출력: SFX Mixer Group)")]
    public AudioSource sfxSource;
    [Tooltip("볼륨 조절에 사용하는 Audio Mixer (SettingsManager가 사용)")]
    public AudioMixer audioMixer;

    /// <summary>음악을 잠시 줄이는 배율 (1 = 평소). 게임 오버 화면에서 낮춤</summary>
    public float Dim { get; set; } = 1f;

    private AudioSource previousSource;   // 사라지는 중인 앞 곡
    private float trackVolume = 1f;
    private float previousVolume;
    private float fade = 1f;
    private float previousFade;
    private float level = 1f;             // 내레이션·게임 오버로 줄어든 정도
    private float master = 1f;            // 설정의 BGM 볼륨 (웹에서만. PC에서는 AudioMixer가 처리)

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        if (bgmSource == null || sfxSource == null)
        {
            GameLog.Warn("BGMManager: AudioSource가 연결되지 않았습니다.");
            return;
        }
        previousSource = bgmSource.gameObject.AddComponent<AudioSource>();
        previousSource.outputAudioMixerGroup = bgmSource.outputAudioMixerGroup;
        previousSource.playOnAwake = false;
        previousSource.loop = true;
    }

    /// <summary>지정한 종류의 BGM을 반복 재생 (이미 재생 중이면 그대로 둠)</summary>
    public void PlayBGM(BGMType type)
    {
        MusicTrack track = type switch
        {
            BGMType.MainMenu => mainMenu,
            BGMType.BossFinal => bossFinal,
            BGMType.Result => result,
            _ => StageTrack(),
        };
        if (track != null) PlayMusic(track.clip, track.volume);
    }

    /// <summary>라운드 음악을 차례대로 (무한 모드: 우주를 옮길 때마다 다음 곡, 끝까지 가면 처음부터)</summary>
    public void PlayStage(int index)
    {
        if (stages == null || stages.Length == 0) return;
        MusicTrack track = stages[index % stages.Length];
        PlayMusic(track.clip, track.volume);
    }

    private MusicTrack StageTrack()
    {
        if (stages == null || stages.Length == 0) return null;
        string scene = SceneManager.GetActiveScene().name;
        foreach (MusicTrack track in stages)
            if (track.sceneName == scene) return track;
        return stages[0];
    }

    /// <summary>임의의 음악 클립을 BGM 채널로 반복 재생 (스토리·엔딩 음악)</summary>
    public void PlayMusic(AudioClip clip, float volume = 1f)
    {
        if (bgmSource == null || clip == null) return;
        Dim = 1f;
        if (bgmSource.clip == clip && bgmSource.isPlaying) return;

        FadeOutCurrent();
        trackVolume = volume;
        fade = previousSource.isPlaying ? 0f : 1f;
        bgmSource.clip = clip;
        bgmSource.loop = true;
        bgmSource.volume = 0f;
        bgmSource.Play();
        ApplyVolume();
    }

    public void StopBGM()
    {
        if (bgmSource != null) FadeOutCurrent();
    }

    /// <summary>지금 곡을 사라지는 채널로 넘김</summary>
    private void FadeOutCurrent()
    {
        if (!bgmSource.isPlaying) return;
        previousSource.Stop();
        (bgmSource, previousSource) = (previousSource, bgmSource);
        previousFade = fade;
        previousVolume = trackVolume;
    }

    private void Update()
    {
        if (bgmSource == null || previousSource == null) return;

        float dt = Time.unscaledDeltaTime;
        float target = Dim * (Narrator.IsSpeaking ? Narrator.MusicLevel : 1f);
        level = Mathf.MoveTowards(level, target, dt * (target < level ? 4f : 1.4f));
        fade = Mathf.MoveTowards(fade, 1f, dt / Mathf.Max(0.01f, fadeIn));
        if (previousSource.isPlaying)
        {
            previousFade = Mathf.MoveTowards(previousFade, 0f, dt / Mathf.Max(0.01f, fadeOut));
            if (previousFade <= 0f)
            {
                previousSource.Stop();
                previousSource.clip = null;
            }
        }
        ApplyVolume();
    }

    private void ApplyVolume()
    {
        bgmSource.volume = trackVolume * fade * level * master;
        previousSource.volume = previousVolume * previousFade * level * master;
    }

    /// <summary>AudioMixer 대신 AudioSource로 설정 볼륨을 적용 (웹)</summary>
    public void SetSourceVolume(bool music, float volume)
    {
        if (music) master = volume;
        else if (sfxSource != null) sfxSource.volume = volume;
    }

    /// <summary>효과음을 겹쳐서 재생</summary>
    public void PlaySFX(AudioClip clip, float volumeScale = 1f)
    {
        if (clip == null || sfxSource == null) return;
        sfxSource.PlayOneShot(clip, volumeScale);
    }
}
