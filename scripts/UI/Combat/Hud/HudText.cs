using Quest.Combat;
using Quest.Core;

namespace Quest.UI.Combat.Hud;

/// <summary>Short strings the HUD pieces share: names, numbers and hero status words.</summary>
/// Plain C# with no Godot calls: keeping the words in one place means the HUD drawing code stays short, and
/// changing a label never means hunting through drawing code.
public static class HudText
{
    /// <summary>"Fight 1", "Boss fight", "Mixed test fight"... from a fight key in tuning.json.</summary>
    public static string FightTitle(string fightKey) => fightKey switch
    {
        null or "" => "Fight",
        "boss" => "Boss fight",
        "test" => "Quick fight",
        "mixedTest" => "Mixed test fight",
        "mixedTest2" => "New enemies test",
        "boss_troll" => "The Mountain King",
        "boss_lich" => "The bone lich",
        "boss_admiral" => "The Grave Admiral",
        _ when fightKey.StartsWith("fight") => "Fight " + fightKey.Substring(5),
        _ => fightKey,
    };

    /// <summary>The short name on a main-menu boss test button.</summary>
    public static string BossTestName(string fightKey) => fightKey switch
    {
        "boss_troll" => "King",
        "boss_lich" => "Lich",
        "boss_admiral" => "Admiral",
        _ => fightKey,
    };

    public static string Hp(double hp, double max) => $"{hp:0}/{max:0}";

    /// <summary>Seconds left on a cooldown: one decimal under 10 s so short cooldowns visibly tick.</summary>
    public static string Seconds(double left) => left < 10 ? $"{left:0.0}s" : $"{left:0}s";

    /// <summary>The most important thing about a hero right now, or "" when nothing is special.</summary>
    public static string Status(HeroState hero)
    {
        if (hero.Down) return "DOWN";
        if (hero.ChargeSeconds >= 0) return $"Praying {hero.ChargeSeconds:0.0}s";
        if (hero.BusyProgress >= 0) return string.IsNullOrEmpty(hero.BusyLabel) ? "Busy" : hero.BusyLabel;
        if (hero.Loaded == false) return "Cannon empty";
        if (hero.Slowed) return "Slowed";
        return "";
    }

    public static string ClassName(HeroState hero) => HeroClasses.DisplayName(hero.ClassKey);
}
