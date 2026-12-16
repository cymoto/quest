using System.Collections.Generic;
using System.Linq;
using Quest.Core;
using Quest.Data;
using Quest.Story;

namespace Quest.Campaign;

/// <summary>
/// Picks and composes a run's story events from the tagged pieces, all from one seeded generator so every
/// machine gets the same run. For each story stop it:
/// 1. picks an event piece by weight: its own "weight", times story.generator.fitBoost if it shares a tag with
///    the run's villain (pieces.json "villainTags"); events already used, or whose twin was, sit out;
/// 2. picks a location the event fits, by weight, times story.generator.locationRepeatCut if the last stop
///    was in the same location;
/// 3. composes the two (EventComposer): words in the slots, merged scene tags, shared choices.
/// </summary>
public sealed class EventPicker
{
    private readonly StoryLibrary _library;
    private readonly EventResolver _resolver;
    private readonly EventComposer _composer;
    private readonly double _fitBoost;
    private readonly double _repeatCut;

    public EventPicker(StoryLibrary library, EventResolver resolver, TuningData tuning)
    {
        _library = library;
        _resolver = resolver;
        _composer = new EventComposer(library.Rules);
        _fitBoost = tuning.Num("story.generator.fitBoost");
        _repeatCut = tuning.Num("story.generator.locationRepeatCut");
    }

    public List<StoryEvent> PickRun(RunData data, SeededRandom rng, int count)
    {
        var pool = PiecesThisPartyCanMeet(data);
        if (pool.Count == 0) throw new System.InvalidOperationException("No story events are available for this party.");
        var usedGroups = new HashSet<string>();
        var picked = new List<StoryEvent>();
        string lastLocation = null;
        for (int i = 0; i < count; i++)
        {
            var piece = PickPiece(pool, usedGroups, data, rng) ?? StartReusing(pool, usedGroups, data, rng);
            usedGroups.Add(GroupOf(piece));
            var location = PickLocation(piece, lastLocation, rng);
            picked.Add(_composer.Compose(piece, location, rng));
            lastLocation = location.Id;
        }
        return picked;
    }

    private List<StoryEvent> PiecesThisPartyCanMeet(RunData data) =>
        _library.Events.Where(e => e.Weight > 0 && _resolver.IsAvailable(e, data) && LocationsFor(e).Any()).ToList();

    /// <summary>A twin group, or the event's own id when it has no twins: a run meets each group once.</summary>
    private static string GroupOf(StoryEvent piece) => piece.Twin ?? piece.Id;

    private StoryEvent PickPiece(List<StoryEvent> pool, HashSet<string> usedGroups, RunData data, SeededRandom rng)
    {
        var fresh = pool.Where(e => !usedGroups.Contains(GroupOf(e))).ToList();
        return WeightedPicker.Pick(fresh, e => e.Weight * VillainFit(e, data), rng);
    }

    /// <summary>The pool ran out: events start repeating, and it is logged.</summary>
    private StoryEvent StartReusing(List<StoryEvent> pool, HashSet<string> usedGroups, RunData data, SeededRandom rng)
    {
        Log.Warn($"Campaign: only {usedGroups.Count} events fit this party; some will repeat.");
        usedGroups.Clear();
        return PickPiece(pool, usedGroups, data, rng);
    }

    /// <summary>fitBoost when the event shares a tag (its own or a location tag it needs) with the villain, else 1.</summary>
    private double VillainFit(StoryEvent piece, RunData data)
    {
        if (!_library.VillainTags.TryGetValue(data.Villain, out var villainTags)) return 1;
        return piece.Tags.Concat(piece.Needs).Any(villainTags.Contains) ? _fitBoost : 1;
    }

    private Location PickLocation(StoryEvent piece, string lastLocation, SeededRandom rng)
    {
        var fitting = LocationsFor(piece);
        return WeightedPicker.Pick(fitting, l => l.Weight * (l.Id == lastLocation ? _repeatCut : 1), rng)
            ?? WeightedPicker.Pick(fitting, l => l.Weight, rng)   // the only place it fits was just used
            ?? fitting[0];
    }

    private List<Location> LocationsFor(StoryEvent piece) =>
        _library.Locations.Count == 0
            ? new List<Location> { Location.Anywhere }
            : _library.Locations.Where(piece.FitsLocation).ToList();
}
