using UnityEngine;

/// <summary>
/// 코드로 만든 효과음 (따로 음원 파일이 없는 소리).
/// </summary>
public static class ProceduralSfx
{
    private static AudioClip siren;

    /// <summary>보스 경고음: 두 음을 번갈아 내는 사이렌 (약 2.4초)</summary>
    public static AudioClip Siren
    {
        get
        {
            if (siren != null) return siren;

            const int rate = 44100;
            const float length = 2.4f;
            const float step = 0.3f;
            int count = (int)(rate * length);
            var data = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = i / (float)rate;
                int segment = (int)(t / step);
                float frequency = segment % 2 == 0 ? 740f : 554f;
                phase += 2f * Mathf.PI * frequency / rate;

                // 기본음 + 배음으로 조금 거친 경고음
                float wave = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) + 0.15f * Mathf.Sin(phase * 3f);
                float segT = (t - segment * step) / step;
                float envelope = Mathf.Clamp01(segT * 25f) * Mathf.Clamp01((1f - segT) * 10f);
                float fadeOut = Mathf.Clamp01((length - t) * 4f);
                data[i] = wave * 0.3f * envelope * fadeOut;
            }

            siren = AudioClip.Create("BossSiren", count, 1, rate, false);
            siren.SetData(data, 0);
            return siren;
        }
    }
}
