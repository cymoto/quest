using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;
using Quest.Story;

namespace Quest.Data;

/// <summary>
/// Reads story JSON files into a StoryLibrary. A file may be a list of events or an object with "events"
/// (plus optional "places", "villains", "quests" and "enemies", and the tag pieces "tags", "locations", "rules"
/// and "villainTags"). Every event is checked; a bad event is reported by id and skipped, never a crash.
/// Call Finish once every file is in, for the checks that need all of them (tags, locations).
/// </summary>
public sealed class EventLoader
{
    private readonly StoryRules _rules;
    private readonly StoryLibrary _library;

    public EventLoader(StoryRules rules, StoryLibrary library)
    {
        _rules = rules;
        _library = library;
    }

    /// <summary>Loads one file's text. Enemy lists should come first, so load the main events.json before others.</summary>
    public void LoadFile(string json, string sourceName)
    {
        JsonNode root;
        try { root = JsonNode.Parse(json); }
        catch (Exception e)
        {
            _library.Problems.CurrentEventId = sourceName;
            _library.Problems.Error($"the file is not valid JSON: {e.Message}");
            return;
        }
        if (root is JsonObject obj)
        {
            LoadWordLists(obj);
            new PieceParser(_library, new EventParser(Checker())).Read(obj);
        }
        var events = root is JsonArray list ? list : root?["events"] as JsonArray;
        if (events == null) return;
        for (int i = 0; i < events.Count; i++) LoadEvent(events[i], $"{sourceName}#{i}");
    }

    /// <summary>The checks that need every file loaded: allowed tags, location words, events with nowhere to go.</summary>
    public void Finish() => new LibraryChecks(_library).Run();

    private void LoadWordLists(JsonObject obj)
    {
        AddStrings(obj["places"], _library.Places);
        AddStrings(obj["villains"], _library.Villains);
        AddStrings(obj["quests"], _library.Quests);
        if (obj["enemies"] is JsonObject enemies)
            foreach (var (id, info) in enemies) _library.Enemies[id] = ReadEnemy(id, info);
    }

    private static void AddStrings(JsonNode node, List<string> into)
    {
        if (node is JsonArray list) into.AddRange(list.Select(JsonRead.String).Where(s => s != null));
    }

    private static EnemyListing ReadEnemy(string id, JsonNode info) =>
        new(id, JsonRead.String(info?["name"]) ?? id, JsonRead.String(info?["sheet"]), JsonRead.String(info?["note"]));

    private void LoadEvent(JsonNode node, string fallbackId)
    {
        var problems = _library.Problems;
        problems.CurrentEventId = JsonRead.String(node?["id"]) ?? fallbackId;
        var parsed = node is JsonObject obj ? new EventParser(Checker()).Parse(obj, problems.CurrentEventId) : null;
        if (parsed == null && node is not JsonObject) problems.Error("an event must be a JSON object.");
        if (parsed != null && _library.Event(parsed.Id) != null) problems.Error("another event already has this id.");

        if (parsed == null || problems.HasErrorsFor(problems.CurrentEventId))
            Log.Warn($"Story: skipped event '{problems.CurrentEventId}' (see its problems).");
        else
            _library.Events.Add(parsed);
    }

    private EventChecker Checker() =>
        new(_rules, _library.Problems, new HashSet<string>(_library.Enemies.Keys));
}
