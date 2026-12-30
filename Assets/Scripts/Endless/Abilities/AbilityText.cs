using UnityEngine;

/// <summary>능력 카드와 화면에 적는 짧은 글</summary>
public static class AbilityText
{
    public static string NameOf(AbilityFamily family) => family switch
    {
        AbilityFamily.Tech => "TECH",
        AbilityFamily.Blast => "BLAST",
        AbilityFamily.Energy => "ENERGY",
        _ => "",
    };

    public static Color ColorOf(AbilityFamily family) => family switch
    {
        AbilityFamily.Tech => new Color(1f, 0.8f, 0.36f),
        AbilityFamily.Blast => new Color(1f, 0.5f, 0.36f),
        AbilityFamily.Energy => new Color(0.45f, 0.87f, 1f),
        _ => new Color(0.79f, 0.72f, 1f),
    };

    public static string BonusName(AbilityCardKind kind) => kind switch
    {
        AbilityCardKind.Heart => "HEART",
        AbilityCardKind.Charge => "CHARGE",
        AbilityCardKind.Overload => "OVERLOAD",
        AbilityCardKind.Overclock => "OVERCLOCK",
        _ => "BOUNTY",
    };

    /// <summary>고르면 무엇이 얼마나 좋아지는지: "DAMAGE +12% > +24%"</summary>
    public static string Stat(AbilityCard card)
    {
        switch (card.kind)
        {
            case AbilityCardKind.Heart: return "LIFE +1";
            case AbilityCardKind.Charge: return "LASER READY";
            case AbilityCardKind.Overload: return $"ALL DAMAGE +{Abilities.OverloadStep * card.gain * 100f:F0}%";
            case AbilityCardKind.Overclock: return $"FIRE RATE +{Abilities.OverclockStep * card.gain * 100f:F0}%";
            case AbilityCardKind.Bounty: return $"SCORE +{Abilities.BountyValue(card.gain)}";
        }
        int now = Abilities.LevelOf(card.id);
        if (Abilities.Get(card.id).IsWeapon)
        {
            if (now == 0)
            {
                // 새 무기: 얻으면 그 계열이 몇 개가 되는지
                AbilityFamily family = Abilities.Get(card.id).family;
                return Set(family, Abilities.FamilyCount(family) + 1);
            }
            float before = SupportWeapon.StrengthOf(card.id, now - 1);
            float after = SupportWeapon.StrengthOf(card.id, card.kind == AbilityCardKind.Evolve ? 5 : now - 1 + card.gain);
            return $"POWER +{(after / before - 1f) * 100f:F0}%";
        }
        string next = Value(card.id, now + card.gain);
        return now == 0 ? $"{What(card.id)} {next}" : $"{What(card.id)} {Value(card.id, now)} > <color=#FFE27A>{next}</color>";
    }

    private static string What(AbilityId id) => id switch
    {
        AbilityId.Power => "DAMAGE",
        AbilityId.Rapid => "FIRE RATE",
        AbilityId.Multi => "BULLETS",
        AbilityId.Pierce => "PIERCE",
        AbilityId.Split => "SHARDS",
        AbilityId.Crit => "CHANCE",
        AbilityId.Acid => "HP PER SEC",
        AbilityId.Shield => "RECHARGE",
        AbilityId.Drift => "MOVING SPEED",
        AbilityId.Chain => "BLAST",
        AbilityId.Slow => "BULLET SPEED",
        AbilityId.Nerve => "GRAZE POWER",
        AbilityId.Berserk => "PER LOST LIFE",
        AbilityId.Repair => "LIFE PER KILLS",
        AbilityId.Finisher => "BELOW HP",
        _ => "RANGE",
    };

    private static string Value(AbilityId id, int level) => id switch
    {
        AbilityId.Pierce => level.ToString(),
        AbilityId.Shield => $"{Abilities.At(id, level):F0}s",
        AbilityId.Repair => Abilities.At(id, level).ToString("F0"),
        AbilityId.Acid or AbilityId.Slow => $"-{Abilities.At(id, level) * 100f:0.#}%",
        AbilityId.Crit or AbilityId.Split or AbilityId.Chain or AbilityId.Finisher => $"{Abilities.At(id, level) * 100f:F0}%",
        _ => $"+{Abilities.At(id, level) * 100f:F0}%",
    };

    /// <summary>모은 계열: "TECH x3 +60%   BLAST x1"</summary>
    public static string Sets()
    {
        var text = new System.Text.StringBuilder();
        foreach (AbilityFamily family in new[] { AbilityFamily.Tech, AbilityFamily.Blast, AbilityFamily.Energy })
        {
            int n = Abilities.FamilyCount(family);
            if (n == 0) continue;
            if (text.Length > 0) text.Append("    ");
            text.Append(Set(family, n));
        }
        return text.ToString();
    }

    private static string Set(AbilityFamily family, int n) =>
        $"<color=#{ColorUtility.ToHtmlStringRGB(ColorOf(family))}>{NameOf(family)} x{n}</color>" + (n >= 2 ? $" <color=#FFE27A>+{Abilities.SetBonus(n) * 100f:F0}%</color>" : "");
}
