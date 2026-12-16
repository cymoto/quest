using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Story;

namespace Quest.Data;

/// <summary>
/// Checks that need every story file loaded first, run once at the end of loading (EventLoader.Finish):
/// every tag is on the allowed list, every location fills every slot, and every event fits some location.
/// An event with a problem here is reported by id and taken out, like any broken event.
/// </summary>
public sealed class LibraryChecks
{
    /// <summary>Keys whose value is a run tag inside effect lists and conditions.</summary>
    private static readonly string[] RunTagKeys = { "addTag", "hasTag" };

    private readonly StoryLibrary _library;

    public LibraryChecks(StoryLibrary library) => _library = library;

    private LoadProblems Problems => _library.Problems;

    public void Run()
    {
        // Without pieces.json there is nothing to check against: every event plays in Location.Anywhere.
        if (_library.AllowedTags.Count == 0 && _library.Locations.Count == 0) return;
        foreach (var location in _library.Locations) CheckLocation(location);
        foreach (var rule in _library.Rules) CheckRule(rule);
        foreach (var (villain, tags) in _library.VillainTags) CheckTags(villain, tags, "villainTags");
        foreach (var ev in _library.Events.ToList()) CheckEvent(ev);
    }

    private void CheckLocation(Location location)
    {
        CheckTags(location.Id, location.Tags, "tags");
        foreach (var slot in TextPlaceholders.LocationSlots.Where(s => !location.HasWordsFor(s)))
            Report(location.Id, $"needs at least one word for the slot {{{slot}}}.");
    }

    private void CheckRule(SharedRule rule)
    {
        CheckTags(rule.Id, rule.Needs, "needs");
        CheckTags(rule.Id, rule.Forbids, "forbids");
        CheckChoice(rule.Id, rule.Choice);
    }

    private void CheckEvent(StoryEvent ev)
    {
        CheckTags(ev.Id, ev.Tags, "tags");
        CheckTags(ev.Id, ev.Needs, "needs");
        CheckTags(ev.Id, ev.Forbids, "forbids");
        foreach (var choice in ev.Choices) CheckChoice(ev.Id, choice);
        if (_library.Locations.Count > 0 && !_library.Locations.Any(ev.FitsLocation))
            Report(ev.Id, "fits no location: no location has every tag in 'needs' and none in 'forbids'.");
        if (Problems.HasErrorsFor(ev.Id)) _library.Events.Remove(ev);
    }

    private void CheckChoice(string ownerId, StoryChoice choice)
    {
        CheckTags(ownerId, choice.Tags, $"tags of '{choice.Label}'");
        var runTags = RunTagsIn(choice.Requires).Concat(RunTagsIn(choice.Chosen)).Concat(RunTagsIn(choice.Outvoted));
        CheckTags(ownerId, runTags, $"run tags of '{choice.Label}'");
    }

    private void CheckTags(string ownerId, IEnumerable<string> tags, string where)
    {
        foreach (var tag in tags.Where(t => !_library.AllowedTags.Contains(t)).Distinct())
            Report(ownerId, $"{where} has the tag '{tag}', which is not in the allowed tag list (pieces.json \"tags\").");
    }

    private void Report(string ownerId, string message)
    {
        Problems.CurrentEventId = ownerId;
        Problems.Error(message);
    }

    /// <summary>Every "addTag" or "hasTag" value anywhere inside a condition or an effect list, however deep.</summary>
    private static IEnumerable<string> RunTagsIn(JsonNode node) => node switch
    {
        JsonObject obj => obj.SelectMany(p => RunTagKeys.Contains(p.Key) && JsonRead.IsString(p.Value)
            ? new[] { p.Value.GetValue<string>() }
            : RunTagsIn(p.Value)),
        JsonArray list => list.SelectMany(RunTagsIn),
        _ => Enumerable.Empty<string>(),
    };
}
