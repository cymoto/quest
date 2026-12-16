using System.Collections.Generic;
using System.Linq;
using Quest.Story;

namespace Quest.Data;

/// <summary>An enemy type story writers can name, from events.json "enemies".</summary>
public sealed record EnemyListing(string Id, string Name, string Sheet, string Note);

/// <summary>
/// Everything loaded from the story data files: events, the run's word lists and known enemies, plus the tag
/// pieces from pieces.json (the allowed tags, locations, shared choices and each villain's tags).
/// </summary>
public sealed class StoryLibrary
{
    public List<StoryEvent> Events { get; } = new();
    /// <summary>Town names for {place}, e.g. "Greywater". Not the same as Locations.</summary>
    public List<string> Places { get; } = new();
    public List<string> Villains { get; } = new();
    public List<string> Quests { get; } = new();
    public Dictionary<string, EnemyListing> Enemies { get; } = new();
    public LoadProblems Problems { get; } = new();

    /// <summary>Every tag a piece may use. A tag not on this list is a typo and an error.</summary>
    public HashSet<string> AllowedTags { get; } = new();
    public List<Location> Locations { get; } = new();
    public List<SharedRule> Rules { get; } = new();
    /// <summary>Villain → tags; events that share one come up more often in that villain's runs.</summary>
    public Dictionary<string, List<string>> VillainTags { get; } = new();

    public StoryEvent Event(string id) => Events.FirstOrDefault(e => e.Id == id);

    public Dictionary<string, string> EnemyDisplayNames() => Enemies.ToDictionary(e => e.Key, e => e.Value.Name);
}
