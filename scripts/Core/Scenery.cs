namespace Quest.Core;

/// <summary>
/// What a place looks like: its mood ("day", "dusk", "night", "forest", "crypt") and its time of day
/// ("day" or "night"). Story events set it; a fight takes the scenery of the last story event before it,
/// and the screens pick their backdrop pictures from it.
/// </summary>
public sealed record Scenery(string Mood, string TimeOfDay)
{
    public const string Day = "day";
    public const string Night = "night";
    public static readonly string[] TimesOfDay = { Day, Night };
    public static readonly string[] Moods = { "day", "dusk", "night", "forest", "crypt" };

    /// <summary>Used when nothing came before (a fight at the very start, or a quick test fight). A guess.</summary>
    public static readonly Scenery Default = new("day", Day);

    public bool IsNight => TimeOfDay == Night;

    /// <summary>
    /// Reads "mood/time", e.g. "forest/night" (the time can be left out). Anything unknown falls back to the
    /// default, so a typo on the command line still starts a fight.
    /// </summary>
    public static Scenery Parse(string text)
    {
        var parts = (text ?? "").Split('/');
        var mood = System.Array.IndexOf(Moods, parts[0]) >= 0 ? parts[0] : Default.Mood;
        var time = parts.Length > 1 && System.Array.IndexOf(TimesOfDay, parts[1]) >= 0 ? parts[1] : Day;
        return new Scenery(mood, time);
    }
}
