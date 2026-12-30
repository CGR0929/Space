using System;
using System.Security.Cryptography;
using System.Text;

/// <summary>
/// 순위표 서버와 나눠 가진 열쇠로 보내는 내용에 서명한다. 열쇠는 저장소에 올리지 않는 RankingKey.Local.cs에 있다
/// (Tools/ranking_key.py로 만듦). 그 파일이 없어도 게임은 되지만 기록을 올릴 수 없다.
/// </summary>
public static partial class RankingKey
{
    static partial void Load(ref byte[] a, ref byte[] b);

    private static byte[] key;

    private static byte[] Key
    {
        get
        {
            if (key != null) return key;
            byte[] a = null, b = null;
            Load(ref a, ref b);
            if (a == null) return key = Array.Empty<byte>();
            key = new byte[a.Length];
            for (int i = 0; i < a.Length; i++) key[i] = (byte)(a[i] ^ b[(i * 7 + 3) % b.Length]);
            return key;
        }
    }

    public static bool Ready => Key.Length > 0;

    /// <summary>HMAC-SHA256 (웹 빌드에서도 되도록 직접 계산)</summary>
    public static string Sign(string text)
    {
        const int block = 64;
        byte[] inner = new byte[block], outer = new byte[block];
        for (int i = 0; i < block; i++)
        {
            byte k = i < Key.Length ? Key[i] : (byte)0;
            inner[i] = (byte)(k ^ 0x36);
            outer[i] = (byte)(k ^ 0x5c);
        }
        using var sha = new SHA256Managed();
        byte[] hash = sha.ComputeHash(Join(outer, sha.ComputeHash(Join(inner, Encoding.UTF8.GetBytes(text)))));
        var hex = new StringBuilder(hash.Length * 2);
        foreach (byte b in hash) hex.Append(b.ToString("x2"));
        return hex.ToString();
    }

    private static byte[] Join(byte[] a, byte[] b)
    {
        byte[] all = new byte[a.Length + b.Length];
        a.CopyTo(all, 0);
        b.CopyTo(all, a.Length);
        return all;
    }
}
