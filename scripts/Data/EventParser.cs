using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;
using Quest.Story;

namespace Quest.Data;

/// <summary>Turns one event's JSON into a StoryEvent and checks every field, choice and effect.</summary>
public sealed class EventParser
{
    public static readonly string[] Moods = { "day", "dusk", "night", "forest", "crypt" };
    public const int MaxChoices = 4;

    private readonly EventChecker _check;

    public EventParser(EventChecker check) => _check = check;

    private LoadProblems Problems => _check.Problems;

    public StoryEvent Parse(JsonObject obj, string id)
    {
        var ev = new StoryEvent
        {
            Id = id,
            Title = RequiredText(obj, "title"),
            Text = RequiredText(obj, "text"),
            Mood = ReadMood(obj),
            TimeOfDay = ReadTimeOfDay(obj),
            Image = JsonRead.String(obj, "image"),
            Twin = JsonRead.String(obj, "twin"),
            Requires = obj["requires"]?.DeepClone(),
        };
        if (ev.Requires != null) _check.Condition(ev.Requires, "requires");
        ReadChoices(obj, ev);
        return ev;
    }

    private string RequiredText(JsonObject obj, string key)
    {
        var text = JsonRead.String(obj, key);
        if (string.IsNullOrWhiteSpace(text)) Problems.Error($"missing '{key}'.");
        else _check.Text(text, key);
        return text;
    }

    private string ReadMood(JsonObject obj)
    {
        var mood = JsonRead.String(obj, "mood");
        if (mood == null) return Moods[0];
        if (Moods.Contains(mood)) return mood;
        Problems.Warning($"unknown mood '{mood}', using '{Moods[0]}'.");
        return Moods[0];
    }

    private string ReadTimeOfDay(JsonObject obj)
    {
        var time = JsonRead.String(obj, "timeOfDay");
        if (time == null) return Scenery.Day;
        if (Scenery.TimesOfDay.Contains(time)) return time;
        Problems.Warning($"unknown timeOfDay '{time}', using '{Scenery.Day}'.");
        return Scenery.Day;
    }

    private void ReadChoices(JsonObject obj, StoryEvent ev)
    {
        if (obj["choices"] is not JsonArray list || list.Count == 0) { Problems.Error("needs 1 to 4 choices."); return; }
        if (list.Count > MaxChoices) Problems.Error($"has {list.Count} choices; the most is {MaxChoices}.");
        for (int i = 0; i < list.Count; i++)
        {
            var choice = ReadChoice(list[i], $"choices[{i}]");
            if (choice != null) ev.Choices.Add(choice);
        }
    }

    private StoryChoice ReadChoice(JsonNode node, string where)
    {
        if (node is not JsonObject obj) { Problems.Error($"{where} must be an object."); return null; }
        var choice = new StoryChoice
        {
            Label = JsonRead.String(obj, "label"),
            Requires = obj["requires"]?.DeepClone(),
            Chosen = ListOrEmpty(obj["chosen"]),
            Outvoted = ListOrEmpty(obj["outvoted"]),
        };
        if (string.IsNullOrWhiteSpace(choice.Label)) Problems.Error($"{where} is missing its label.");
        if (obj["tags"] is JsonArray tags) choice.Tags.AddRange(tags.Select(JsonRead.String).Where(t => t != null));
        if (choice.Requires != null) _check.Condition(choice.Requires, $"{where}.requires");
        _check.EffectList(obj["chosen"], $"{where}.chosen");
        _check.EffectList(obj["outvoted"], $"{where}.outvoted");
        return choice;
    }

    private static JsonArray ListOrEmpty(JsonNode node) => node is JsonArray list ? (JsonArray)list.DeepClone() : new JsonArray();
}
