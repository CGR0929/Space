using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 내레이션·교신 음성 (Resources/Voice의 파일 이름으로 재생). 한 번에 한 마디만 나오고, 나오는 동안 음악이 작아진다.
/// 같은 말이 자꾸 반복되지 않도록 말마다 쉬는 시간을 둘 수 있다.
/// </summary>
public class Narrator : MonoBehaviour
{
    /// <summary>말하는 동안의 음악 크기</summary>
    public const float MusicLevel = 0.38f;
    private const string VolumeKey = "VoiceVolume";

    private static Narrator instance;
    private static readonly Dictionary<string, float> lastSaid = new Dictionary<string, float>();

    private AudioSource source;

    public static bool IsSpeaking => instance != null && instance.source.isPlaying;
    /// <summary>마지막으로 재생한 말 (테스트용)</summary>
    public static string LastLine { get; private set; }

    /// <summary>음성 크기 (0~1, 설정에 저장됨)</summary>
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, 1f);
        set
        {
            PlayerPrefs.SetFloat(VolumeKey, Mathf.Clamp01(value));
            if (instance != null) instance.source.volume = Mathf.Clamp01(value);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        LastLine = null;
        lastSaid.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        instance = new GameObject("Narrator").AddComponent<Narrator>();
        DontDestroyOnLoad(instance.gameObject);
        instance.source = instance.gameObject.AddComponent<AudioSource>();
        instance.source.playOnAwake = false;
        instance.source.volume = Volume;
    }

    /// <summary>말하기. 재생한 길이(초)를 돌려주고, 재생하지 않았으면 0</summary>
    /// <param name="interrupt">지금 하던 말을 끊고 바로 말할지 (아니면 말하는 중에는 건너뜀)</param>
    /// <param name="cooldown">같은 말을 다시 하기까지 최소 시간 (초, 실제 시간)</param>
    public static float Say(string line, bool interrupt = false, float cooldown = 0f)
    {
        if (instance == null || string.IsNullOrEmpty(line)) return 0f;
        if (IsSpeaking && !interrupt) return 0f;
        if (cooldown > 0f && lastSaid.TryGetValue(line, out float last) && Time.unscaledTime - last < cooldown) return 0f;

        AudioClip clip = Resources.Load<AudioClip>("Voice/" + line);
        if (clip == null)
        {
            GameLog.Warn("Narrator: 음성이 없습니다 - " + line);
            return 0f;
        }
        lastSaid[line] = Time.unscaledTime;
        LastLine = line;
        instance.source.Stop();
        instance.source.clip = clip;
        instance.source.Play();
        return clip.length;
    }

    public static void Stop()
    {
        if (instance != null) instance.source.Stop();
    }
}
