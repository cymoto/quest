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

    /// <summary>Used when nothing came before (a fight at the very start, or a quick test fight). A guess.</summary>
    public static readonly Scenery Default = new("day", Day);

    public bool IsNight => TimeOfDay == Night;
}
