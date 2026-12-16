using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Story;

namespace Quest.Data;

/// <summary>
/// Reads the tag pieces of a story file (normally pieces.json) into the library: "tags" (the allowed list,
/// grouped only to help readers), "locations", "rules" (shared choices) and "villainTags". Each location and
/// rule is checked on its own and skipped if broken; tags are checked once every file is in (LibraryChecks).
/// </summary>
public sealed class PieceParser
{
    private readonly StoryLibrary _library;
    private readonly EventParser _choices;

    public PieceParser(StoryLibrary library, EventParser choices)
    {
        _library = library;
        _choices = choices;
    }

    private LoadProblems Problems => _library.Problems;

    public void Read(JsonObject file)
    {
        ReadAllowedTags(file["tags"]);
        ForEachObject(file["locations"], "location", ReadLocation);
        ForEachObject(file["rules"], "rule", ReadRule);
        ReadVillainTags(file["villainTags"]);
    }

    /// <summary>"tags": { "group": { "tag": "what it means", ... }, ... }. Only the tag names matter to the game.</summary>
    private void ReadAllowedTags(JsonNode node)
    {
        if (node is not JsonObject groups) return;
        foreach (var (_, group) in groups)
            if (group is JsonObject tags) _library.AllowedTags.UnionWith(tags.Select(t => t.Key));
    }

    private void ForEachObject(JsonNode node, string what, System.Action<JsonObject> read)
    {
        if (node is not JsonArray list) return;
        for (int i = 0; i < list.Count; i++)
        {
            Problems.CurrentEventId = JsonRead.String(list[i]?["id"]) ?? $"{what}#{i}";
            if (list[i] is JsonObject obj) read(obj);
            else Problems.Error($"a {what} must be a JSON object.");
        }
    }

    private void ReadLocation(JsonObject obj)
    {
        var location = new Location
        {
            Id = Problems.CurrentEventId,
            Weight = System.Math.Max(0, JsonRead.Number(obj, "weight", 1)),
            Tags = new HashSet<string>(JsonRead.Strings(obj["tags"])),
        };
        if (obj["words"] is JsonObject words)
            foreach (var (slot, list) in words) location.Words[slot] = JsonRead.Strings(list);
        _library.Locations.Add(location);
    }

    private void ReadRule(JsonObject obj)
    {
        var choice = _choices.ReadChoice(obj, "rule");
        if (choice == null || Problems.HasErrorsFor(Problems.CurrentEventId)) return;
        _library.Rules.Add(new SharedRule
        {
            Id = Problems.CurrentEventId,
            Choice = choice,
            Needs = JsonRead.Strings(obj["needs"]),
            Forbids = JsonRead.Strings(obj["forbids"]),
        });
    }

    private void ReadVillainTags(JsonNode node)
    {
        if (node is not JsonObject villains) return;
        foreach (var (villain, tags) in villains) _library.VillainTags[villain] = JsonRead.Strings(tags);
    }
}
