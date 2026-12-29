using System.Text;
using UnityEngine;

/// <summary>순위표에 올릴 아이디 (영문 대문자와 숫자 2~10자). 이 기기에 저장해 두고 다음에도 쓴다</summary>
public static class PlayerId
{
    public const int MinLength = 2, MaxLength = 10;
    private const string PrefKey = "PlayerId";

    private static string current;

    /// <summary>아이디가 바뀌었을 때 호출</summary>
    public static event System.Action Changed;

    /// <summary>지금 아이디 (아직 정하지 않았으면 빈 글)</summary>
    public static string Current
    {
        get => current ??= Clean(PlayerPrefs.GetString(PrefKey, ""));
        set
        {
            current = Clean(value);
            PlayerPrefs.SetString(PrefKey, current);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    public static bool HasId => IsValid(Current);

    /// <summary>아이디 없이 하겠다고 한 적이 있는지 (게임을 껐다 켜기 전까지 다시 묻지 않음)</summary>
    public static bool Skipped { get; set; }

    public static bool IsValid(string id) => id != null && id.Length >= MinLength && id.Length <= MaxLength && Clean(id) == id;

    public static bool IsAllowed(char c) => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9';

    private static string Clean(string id)
    {
        var text = new StringBuilder();
        foreach (char c in (id ?? "").ToUpperInvariant())
            if (IsAllowed(c) && text.Length < MaxLength) text.Append(c);
        return text.ToString();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        current = null;
        Skipped = false;
        Changed = null;
    }
}
