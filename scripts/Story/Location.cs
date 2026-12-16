using System.Collections.Generic;
using System.Linq;

namespace Quest.Story;

/// <summary>
/// Where an event happens on the road (a forest, a river ford, a graveyard), from pieces.json "locations".
/// Its tags decide which events fit there and which shared choices are offered; its words fill the
/// location slots ({spot}, {path}, {cover}) in an event's text and choices.
/// </summary>
public sealed class Location
{
    public string Id;
    /// <summary>How often it comes up compared with other locations that fit; 0 turns it off.</summary>
    public double Weight = 1;
    public HashSet<string> Tags = new();
    /// <summary>Slot name → the words it can be filled with, one picked at random each time.</summary>
    public Dictionary<string, List<string>> Words = new();

    /// <summary>Stands in when no locations are loaded: no tags and no words, so slots stay as written.</summary>
    public static Location Anywhere { get; } = new() { Id = "" };

    public bool HasWordsFor(string slot) => Words.TryGetValue(slot, out var words) && words.Any();
}
