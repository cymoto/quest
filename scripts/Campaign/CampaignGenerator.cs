using System.Collections.Generic;
using System.Linq;
using Quest.Core;
using Quest.Data;
using Quest.Story;

namespace Quest.Campaign;

/// <summary>A player joining a run: who they are and which class they picked.</summary>
public sealed record RunPlayer(int PlayerId, string ClassKey);

/// <summary>
/// Builds a run from a seed (PLAN.md section 8): picks a place, a villain and a quest, then fills the story
/// nodes of the campaign shape with different events the party can meet. Same seed, same run.
/// </summary>
public sealed class CampaignGenerator
{
    private readonly StoryLibrary _library;
    private readonly StoryRules _rules;
    private readonly TuningData _tuning;

    public CampaignGenerator(StoryLibrary library, StoryRules rules, TuningData tuning)
    {
        _library = library;
        _rules = rules;
        _tuning = tuning;
    }

    public CampaignRun Generate(string seed, IEnumerable<RunPlayer> players, int hostPlayerId)
    {
        var party = players.Select(p => new PartyMember(p.PlayerId, p.ClassKey, _tuning));
        var data = new RunData(seed, party, hostPlayerId);
        foreach (var (id, name) in _library.EnemyDisplayNames()) data.EnemyNames[id] = name;
        var picker = data.Rng.Fork("campaign");
        PickWorld(data, picker);
        var resolver = new EventResolver(_rules);
        var nodes = BuildNodes(data, resolver, picker);
        return new CampaignRun(data, nodes, resolver, _tuning);
    }

    private void PickWorld(RunData data, SeededRandom picker)
    {
        data.Place = _library.Places.Count > 0 ? picker.Pick(_library.Places) : "the valley";
        data.Villain = _library.Villains.Count > 0 ? picker.Pick(_library.Villains) : "the Lich";
        data.Quest = _library.Quests.Count > 0 ? TextPlaceholders.FillWorld(picker.Pick(_library.Quests), data) : "";
    }

    private List<CampaignNode> BuildNodes(RunData data, EventResolver resolver, SeededRandom picker)
    {
        var shape = _tuning.Strs("campaign.shape");
        var events = new Queue<StoryEvent>(PickEvents(data, resolver, picker, shape.Count(k => k == CampaignNode.StoryKind)));
        return shape.Select((kind, i) => new CampaignNode
        {
            Index = i,
            Kind = kind,
            Event = kind == CampaignNode.StoryKind ? events.Dequeue() : null,
        }).ToList();
    }

    /// <summary>
    /// Keeps only the first event of each twin group in an already shuffled list, so each twin is equally likely
    /// and a run never shows the same scene twice. Events without a twin are their own group.
    /// </summary>
    private static List<StoryEvent> OnePerTwinGroup(List<StoryEvent> shuffled) =>
        shuffled.GroupBy(e => e.Twin ?? e.Id).Select(g => g.First()).ToList();

    /// <summary>Different events the party can meet; if the pool runs short, events repeat (and it is logged).</summary>
    private List<StoryEvent> PickEvents(RunData data, EventResolver resolver, SeededRandom picker, int needed)
    {
        var pool = OnePerTwinGroup(picker.Shuffled(_library.Events.Where(e => resolver.IsAvailable(e, data))));
        if (pool.Count == 0) throw new System.InvalidOperationException("No story events are available for this party.");
        if (pool.Count < needed) Log.Warn($"Campaign: only {pool.Count} events fit this party; some will repeat.");
        return Enumerable.Range(0, needed).Select(i => pool[i % pool.Count]).ToList();
    }
}
