using System;
using UnityEngine;

/// <summary>
/// 코드로 만든 효과음 (따로 음원 파일이 없는 소리). 처음 쓸 때 한 번만 만들어 둔다.
/// </summary>
public static class ProceduralSfx
{
    private const int Rate = 44100;
    private static AudioClip siren, hurt, heartUp, boost, roundClear, laser, powerUp, powerDown, comboUp, alarm, dash;

    /// <summary>보스 경고음: 두 음을 번갈아 내는 사이렌 (약 2.4초)</summary>
    public static AudioClip Siren
    {
        get
        {
            if (siren != null) return siren;
            const float length = 2.4f, step = 0.3f;
            float phase = 0f;
            return siren = Create("BossSiren", length, t =>
            {
                int segment = (int)(t / step);
                phase += 2f * Mathf.PI * (segment % 2 == 0 ? 740f : 554f) / Rate;
                // 기본음 + 배음으로 조금 거친 경고음
                float wave = Mathf.Sin(phase) + 0.35f * Mathf.Sin(phase * 2f) + 0.15f * Mathf.Sin(phase * 3f);
                float segT = (t - segment * step) / step;
                float envelope = Mathf.Clamp01(segT * 25f) * Mathf.Clamp01((1f - segT) * 10f);
                return wave * 0.3f * envelope * Mathf.Clamp01((length - t) * 4f);
            });
        }
    }

    /// <summary>하트를 잃는 소리: 뚝 떨어지는 전자음</summary>
    public static AudioClip Hurt
    {
        get
        {
            if (hurt != null) return hurt;
            const float length = 0.38f;
            float phase = 0f;
            var random = new System.Random(3);
            return hurt = Create("PlayerHurt", length, t =>
            {
                float k = t / length;
                phase += 2f * Mathf.PI * Mathf.Lerp(520f, 95f, Mathf.Sqrt(k)) / Rate;
                float square = Mathf.Sin(phase) >= 0f ? 1f : -1f;
                float noise = (float)random.NextDouble() * 2f - 1f;
                return (square * 0.22f + noise * 0.25f * (1f - k)) * (1f - k) * (1f - k);
            });
        }
    }

    /// <summary>하트를 얻는 소리: 위로 올라가는 짧은 음</summary>
    public static AudioClip HeartUp =>
        heartUp != null ? heartUp : heartUp = Melody("HeartUp", 0.075f, 0.35f, 659.3f, 784f, 1046.5f, 1318.5f);

    /// <summary>총 강화: 묵직하게 두 번 올라가는 음</summary>
    public static AudioClip PowerUp =>
        powerUp != null ? powerUp : powerUp = Melody("PowerUp", 0.07f, 0.4f, 392f, 523.3f, 784f, 1046.5f, 1568f);

    /// <summary>맞아서 총 강화가 한 단계 풀릴 때: PowerUp을 거꾸로 내려가는 음</summary>
    public static AudioClip PowerDown =>
        powerDown != null ? powerDown : powerDown = Melody("PowerDown", 0.065f, 0.3f, 784f, 523.3f, 392f, 261.6f);

    /// <summary>콤보 배율이 오를 때: 짧고 높은 두 음</summary>
    public static AudioClip ComboUp =>
        comboUp != null ? comboUp : comboUp = Melody("ComboUp", 0.06f, 0.22f, 1174.7f, 1568f);

    /// <summary>돌진 경고: 빠르게 세 번 삑삑삑 (약 0.45초)</summary>
    public static AudioClip Alarm
    {
        get
        {
            if (alarm != null) return alarm;
            const float beep = 0.15f;
            return alarm = Create("ChargeAlarm", beep * 3f, t =>
            {
                float local = Mathf.Repeat(t, beep);
                float gate = Mathf.Clamp01(local * 300f) * Mathf.Clamp01((0.085f - local) * 200f);
                float f = 980f + 160f * Mathf.Floor(t / beep);
                float wave = Mathf.Sin(2f * Mathf.PI * f * t) >= 0f ? 1f : -1f;
                return wave * 0.16f * gate;
            });
        }
    }

    /// <summary>돌진: 휙 지나가는 바람 소리</summary>
    public static AudioClip Dash
    {
        get
        {
            if (dash != null) return dash;
            const float length = 0.55f;
            var random = new System.Random(17);
            float low = 0f, phase = 0f;
            return dash = Create("ChargeDash", length, t =>
            {
                float k = t / length;
                low += ((float)random.NextDouble() * 2f - 1f - low) * Mathf.Lerp(0.5f, 0.06f, k);
                phase += 2f * Mathf.PI * Mathf.Lerp(620f, 90f, Mathf.Sqrt(k)) / Rate;
                return (low * 0.9f + Mathf.Sin(phase) * 0.22f) * Mathf.Clamp01(t * 60f) * (1f - k) * (1f - k);
            });
        }
    }

    /// <summary>라운드 클리어: 짧은 팡파르</summary>
    public static AudioClip RoundClear =>
        roundClear != null ? roundClear : roundClear = Melody("RoundClear", 0.12f, 0.7f, 523.3f, 659.3f, 784f, 659.3f, 784f, 1046.5f);

    /// <summary>엔진 가속: 낮게 깔리다 치솟는 바람 소리 (약 1.5초, 0.5초에 출발)</summary>
    public static AudioClip Boost
    {
        get
        {
            if (boost != null) return boost;
            const float length = 1.5f, launch = 0.5f;
            var random = new System.Random(5);
            float low = 0f, phase = 0f;
            return boost = Create("EngineBoost", length, t =>
            {
                float charge = Mathf.Clamp01(t / launch);
                float after = Mathf.Clamp01((t - launch) / (length - launch));
                // 저역 필터를 점점 열어 바람 소리가 밝아지게
                float open = t < launch ? 0.02f + 0.05f * charge : Mathf.Lerp(0.3f, 0.08f, after);
                low += ((float)random.NextDouble() * 2f - 1f - low) * open;
                phase += 2f * Mathf.PI * (t < launch ? Mathf.Lerp(60f, 130f, charge) : Mathf.Lerp(190f, 70f, after)) / Rate;
                float gain = t < launch ? charge * 0.5f : (1f - after) * (1f - after);
                return (low * 1.3f + Mathf.Sin(phase) * 0.3f) * gain;
            });
        }
    }

    /// <summary>필살기 레이저: 빨려 올라가는 충전음(0.2초) → 묵직한 발사음 → 위로 빠지며 사라짐 (LaserBeam의 시간에 맞춤)</summary>
    public static AudioClip Laser
    {
        get
        {
            if (laser != null) return laser;
            const float fire = 0.2f, release = 1.05f, length = 1.5f;
            var random = new System.Random(11);
            float low = 0f, tone = 0f, sub = 0f;
            return laser = Create("LaserBeam", length, t =>
            {
                float noise = (float)random.NextDouble() * 2f - 1f;
                if (t < fire)
                {
                    float c = t / fire;
                    tone += 2f * Mathf.PI * Mathf.Lerp(260f, 1500f, c * c) / Rate;
                    low += (noise - low) * 0.25f;
                    return (Mathf.Sin(tone) * 0.16f + low * 0.12f) * c;
                }

                float k = t - fire;
                float hit = Mathf.Exp(-k * 9f);                                        // 쏘는 순간의 타격
                float end = Mathf.Clamp01((t - release) / (length - release));         // 빠져나가는 구간
                float gain = Mathf.Clamp01(k * 120f) * (1f - end) * (1f - end);
                sub += 2f * Mathf.PI * (52f + 120f * hit) / Rate;
                tone += 2f * Mathf.PI * (196f + 420f * hit + 500f * end + 7f * Mathf.Sin(k * 50f)) / Rate;
                low += (noise - low) * (0.10f + 0.35f * hit + 0.12f * end);
                float buzz = Mathf.Sin(tone) + 0.45f * Mathf.Sin(tone * 2.01f) + 0.25f * Mathf.Sin(tone * 3.02f);
                return (low * (0.75f + 0.6f * hit) + Mathf.Sin(sub) * (0.28f + 0.35f * hit) + buzz * 0.11f) * gain;
            });
        }
    }

    private static AudioClip weaponSelect, weaponPicked;

    /// <summary>무기 선택 화면이 열릴 때</summary>
    public static AudioClip WeaponSelect =>
        weaponSelect != null ? weaponSelect : weaponSelect = Melody("WeaponSelect", 0.06f, 0.22f, 392f, 523.25f, 659.25f);

    /// <summary>새 무기를 골랐을 때</summary>
    public static AudioClip WeaponPicked =>
        weaponPicked != null ? weaponPicked : weaponPicked = Melody("WeaponPicked", 0.055f, 0.35f, 523.25f, 783.99f, 1046.5f, 1567.98f);

    private static AudioClip graze;

    /// <summary>탄을 스치는 소리: 아주 짧고 높은 칙 소리</summary>
    public static AudioClip Graze => graze != null ? graze : graze = Blip("Graze", 0.045f, 2600f, 3400f, 0.35f, 0.9f, 31);

    private static AudioClip gem, lastChance, spellStart, spellBonus, extend, tick;

    /// <summary>점수 조각을 먹는 소리: 아주 짧은 맑은 음</summary>
    public static AudioClip Gem => gem != null ? gem : gem = Melody("Gem", 0.02f, 0.06f, 1760f, 2637f);

    /// <summary>맞은 순간의 경고음 (필살기로 되돌릴 수 있는 짧은 틈)</summary>
    public static AudioClip LastChance => lastChance != null ? lastChance : lastChance = Blip("LastChance", 0.16f, 1900f, 700f, 0.2f, 0.6f, 33);

    /// <summary>스펠카드 시작: 낮게 깔리며 올라가는 음</summary>
    public static AudioClip SpellStart => spellStart != null ? spellStart : spellStart = Melody("SpellStart", 0.07f, 0.5f, 220f, 293.7f, 440f, 587.3f);

    /// <summary>스펠카드 보너스·등급 발표: 밝은 화음 올림</summary>
    public static AudioClip SpellBonus => spellBonus != null ? spellBonus : spellBonus = Melody("SpellBonus", 0.055f, 0.5f, 659.3f, 830.6f, 987.8f, 1318.5f, 1661.2f);

    /// <summary>익스텐드: 여섯 음으로 길게 올라가는 음</summary>
    public static AudioClip Extend => extend != null ? extend : extend = Melody("Extend", 0.08f, 0.6f, 523.3f, 659.3f, 784f, 1046.5f, 1318.5f, 1568f);

    /// <summary>스펠카드 시간이 얼마 남지 않았을 때 1초마다</summary>
    public static AudioClip Tick => tick != null ? tick : tick = Melody("Tick", 0.02f, 0.07f, 1318.5f);

    private static AudioClip zap, freeze, shieldBreak, levelUp, evolve;

    /// <summary>번개가 이어지는 지직 소리</summary>
    public static AudioClip Zap => zap != null ? zap : zap = Blip("Zap", 0.16f, 2400f, 300f, 0.65f, 0.8f, 41);
    /// <summary>서리 파동이 퍼지는 소리</summary>
    public static AudioClip Freeze => freeze != null ? freeze : freeze = Blip("Freeze", 0.5f, 1500f, 2600f, 0.6f, 0.7f, 42);
    /// <summary>보호막이 대신 맞고 깨지는 소리</summary>
    public static AudioClip ShieldBreak => shieldBreak != null ? shieldBreak : shieldBreak = Blip("ShieldBreak", 0.4f, 1300f, 180f, 0.5f, 0.6f, 43);
    /// <summary>레벨이 올라 카드가 뜰 때</summary>
    public static AudioClip LevelUp => levelUp != null ? levelUp : levelUp = Melody("LevelUp", 0.05f, 0.35f, 523.3f, 659.3f, 784f, 1046.5f);
    /// <summary>무기가 진화할 때</summary>
    public static AudioClip Evolve => evolve != null ? evolve : evolve = Melody("Evolve", 0.07f, 0.8f, 392f, 523.3f, 659.3f, 784f, 1046.5f, 1318.5f, 1568f, 2093f);

    private static readonly AudioClip[] shots = new AudioClip[Weapons.Count];
    private static bool prewarmed;

    /// <summary>
    /// 효과음은 처음 쓸 때 만들어지는데, 그 순간(첫 피격, 첫 레벨업 등)에 화면이 멈칫한다.
    /// 라운드가 시작될 때 한 번에 만들어 두어 싸우는 중에는 만들 일이 없게 한다.
    /// </summary>
    public static void Prewarm()
    {
        if (prewarmed) return;
        prewarmed = true;
        _ = Siren; _ = Hurt; _ = HeartUp; _ = PowerUp; _ = PowerDown; _ = ComboUp; _ = Alarm; _ = Dash; _ = RoundClear; _ = Boost; _ = Laser;
        _ = WeaponSelect; _ = WeaponPicked; _ = Graze; _ = Gem; _ = LastChance; _ = SpellStart; _ = SpellBonus; _ = Extend; _ = Tick;
        _ = Zap; _ = Freeze; _ = ShieldBreak; _ = LevelUp; _ = Evolve;
        for (int i = 0; i < shots.Length; i++)
            if ((WeaponType)i != WeaponType.Vulcan) Shot((WeaponType)i);
    }

    /// <summary>무기별 발사음 (기본 무기는 음원 파일을 쓰므로 제외)</summary>
    public static AudioClip Shot(WeaponType type)
    {
        int i = (int)type;
        if (shots[i] != null) return shots[i];
        return shots[i] = type switch
        {
            // 짧고 가벼운 틱
            WeaponType.Gatling => Blip("ShotGatling", 0.05f, 900f, 260f, 0.55f, 0.6f, 21),
            // 묵직한 포성
            WeaponType.Cannon => Blip("ShotCannon", 0.45f, 210f, 42f, 0.8f, 0.12f, 22),
            // 산탄이 터지는 소리
            WeaponType.Spread => Blip("ShotSpread", 0.16f, 520f, 130f, 0.75f, 0.35f, 23),
            // 미사일이 빠져나가는 바람 소리
            WeaponType.Homing => Blip("ShotHoming", 0.24f, 330f, 720f, 0.6f, 0.2f, 24),
            // 쨍한 전자음
            _ => Blip("ShotLance", 0.2f, 1900f, 420f, 0.15f, 0.5f, 25),
        };
    }

    /// <summary>높이가 from에서 to로 미끄러지는 음 + 잡음. noise = 잡음 비율, open = 잡음의 밝기</summary>
    private static AudioClip Blip(string name, float length, float from, float to, float noise, float open, int seed)
    {
        var random = new System.Random(seed);
        float phase = 0f, low = 0f;
        return Create(name, length, t =>
        {
            float k = t / length;
            phase += 2f * Mathf.PI * Mathf.Lerp(from, to, Mathf.Sqrt(k)) / Rate;
            low += ((float)random.NextDouble() * 2f - 1f - low) * open;
            float tone = Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f);
            return (tone * (1f - noise) * 0.45f + low * noise * 0.9f) * Mathf.Clamp01(t * 900f) * (1f - k) * (1f - k);
        });
    }

    /// <summary>음을 차례로 내는 짧은 멜로디 (마지막 음은 길게 울림)</summary>
    private static AudioClip Melody(string name, float step, float tail, params float[] notes)
    {
        float phase = 0f;
        return Create(name, step * (notes.Length - 1) + tail, t =>
        {
            int i = Mathf.Min((int)(t / step), notes.Length - 1);
            float local = t - i * step;
            float duration = i == notes.Length - 1 ? tail : step;
            phase += 2f * Mathf.PI * notes[i] / Rate;
            float wave = Mathf.Sin(phase) + 0.3f * Mathf.Sin(phase * 2f) + 0.12f * Mathf.Sin(phase * 4f);
            float envelope = Mathf.Clamp01(local * 200f) * Mathf.Pow(Mathf.Clamp01(1f - local / duration), 0.8f);
            return wave * 0.3f * envelope;
        });
    }

    /// <summary>시간(초) → 소리 값 함수로 클립을 만든다</summary>
    private static AudioClip Create(string name, float length, Func<float, float> sample)
    {
        int count = (int)(Rate * length);
        var data = new float[count];
        for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
        AudioClip clip = AudioClip.Create(name, count, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
