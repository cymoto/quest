using System.Collections.Generic;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story;

/// <summary>One story event as loaded from JSON (format in data/story/EVENT_FORMAT.md).</summary>
public sealed class StoryEvent
{
    public string Id;
    public string Title;
    public string Text;
    public string Mood;
    /// <summary>"day" or "night": fixed per event, so the beggar is always met by day.</summary>
    public string TimeOfDay = Scenery.Day;
    /// <summary>Name of its scene picture in assets/story/scenes (without .png), or null for none.</summary>
    public string Image;
    /// <summary>Look-alike group: a run uses at most one event per twin group. Null when it has no twins.</summary>
    public string Twin;
    /// <summary>Condition the party must meet for the event to appear in a run, or null.</summary>
    public JsonNode Requires;
    public List<StoryChoice> Choices = new();

    /// <summary>Mood and time of day together: what the scene looks like.</summary>
    public Scenery Scenery => new(Mood, TimeOfDay);
}

/// <summary>One choice of an event. Effect lists stay as JSON so new effect kinds need no new model.</summary>
public sealed class StoryChoice
{
    public string Label;
    public List<string> Tags = new();
    /// <summary>Condition for the choice to be shown, or null.</summary>
    public JsonNode Requires;
    public JsonArray Chosen = new();
    public JsonArray Outvoted = new();
}
