using System.Collections.Generic;
using System.Linq;
using Quest.Story;

namespace Quest.Data;

/// <summary>An enemy type story writers can name, from events.json "enemies".</summary>
public sealed record EnemyListing(string Id, string Name, string Sheet, string Note);

/// <summary>Everything loaded from the story data files: events, the run's word lists and known enemies.</summary>
public sealed class StoryLibrary
{
    public List<StoryEvent> Events { get; } = new();
    public List<string> Places { get; } = new();
    public List<string> Villains { get; } = new();
    public List<string> Quests { get; } = new();
    public Dictionary<string, EnemyListing> Enemies { get; } = new();
    public LoadProblems Problems { get; } = new();

    public StoryEvent Event(string id) => Events.FirstOrDefault(e => e.Id == id);

    public Dictionary<string, string> EnemyDisplayNames() => Enemies.ToDictionary(e => e.Key, e => e.Value.Name);
}
