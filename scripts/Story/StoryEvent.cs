using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story;

/// <summary>
/// One story event as loaded from JSON (format in data/story/EVENT_FORMAT.md). A loaded event is a piece: the
/// campaign places it in a location that fits its tags and composes a copy for the run (see EventComposer),
/// with the location's words filled in, LocationId set and any shared choices added.
/// </summary>
public sealed class StoryEvent
{
    /// <summary>Kind of an event that must be dealt with: wolves on the path, a troll on the bridge.</summary>
    public const string Obstacle = "obstacle";
    /// <summary>Kind of an event the party could walk past: a shrine, a stranger. It always has a way to leave.</summary>
    public const string Discovery = "discovery";
    public static readonly string[] Kinds = { Obstacle, Discovery };
    /// <summary>The story screen has room for 4 lettered choices (A to D).</summary>
    public const int MaxChoices = 4;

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

    /// <summary>Obstacle or discovery.</summary>
    public string Kind = Obstacle;
    /// <summary>What the event is about (undead, troll, holy...), from the allowed tag list.</summary>
    public List<string> Tags = new();
    /// <summary>Location tags the event's location must have, and must not have.</summary>
    public List<string> Needs = new();
    public List<string> Forbids = new();
    /// <summary>How often it comes up compared with the other events; 0 turns it off.</summary>
    public double Weight = 1;

    /// <summary>Set on a composed copy: the location it was placed in, and every tag of the scene.</summary>
    public string LocationId;
    public HashSet<string> SceneTags = new();

    /// <summary>Mood and time of day together: what the scene looks like.</summary>
    public Scenery Scenery => new(Mood, TimeOfDay);

    public bool FitsLocation(Location location) => TagMatch.Fits(location.Tags, Needs, Forbids);

    /// <summary>A deep copy, so composing a run's event never changes the loaded piece.</summary>
    public StoryEvent Clone()
    {
        var copy = (StoryEvent)MemberwiseClone();
        copy.Requires = Requires?.DeepClone();
        copy.Choices = Choices.Select(c => c.Clone()).ToList();
        copy.Tags = new List<string>(Tags);
        copy.Needs = new List<string>(Needs);
        copy.Forbids = new List<string>(Forbids);
        copy.SceneTags = new HashSet<string>(SceneTags);
        return copy;
    }
}

/// <summary>One choice of an event. Effect lists stay as JSON so new effect kinds need no new model.</summary>
public sealed class StoryChoice
{
    public string Label;
    /// <summary>Approach tags (brave, sneaky, leave...), from the allowed tag list.</summary>
    public List<string> Tags = new();
    /// <summary>Condition for the choice to be shown, or null.</summary>
    public JsonNode Requires;
    public JsonArray Chosen = new();
    public JsonArray Outvoted = new();

    public StoryChoice Clone() => new()
    {
        Label = Label,
        Tags = new List<string>(Tags),
        Requires = Requires?.DeepClone(),
        Chosen = (JsonArray)Chosen.DeepClone(),
        Outvoted = (JsonArray)Outvoted.DeepClone(),
    };
}
