using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story;

/// <summary>
/// Fills {place}, {villain}, {voters} and {voter} in story text. The location slots ({spot}, {path}, {cover})
/// are filled earlier, when the campaign places an event in a location (EventComposer).
/// </summary>
public static class TextPlaceholders
{
    /// <summary>Slots every location fills with one of its words: where it is, the way on, and somewhere to hide.</summary>
    public static readonly string[] LocationSlots = { "spot", "path", "cover" };

    public static readonly string[] Known = { "place", "villain", "voters", "voter", "spot", "path", "cover" };

    /// <summary>Who {voters} names when nobody voted for the choice (a random pick won).</summary>
    private const string NobodyName = "The party";

    public static string Fill(string text, StoryContext ctx) => text
        .Replace("{place}", ctx.Run.Place)
        .Replace("{villain}", ctx.Run.Villain)
        .Replace("{voters}", NameList(ctx.Voters))
        .Replace("{voter}", ctx.Voters.Count > 0 ? ctx.Voters[0].DisplayName : NobodyName);

    /// <summary>Fills only {place} and {villain}, for event text shown before the vote.</summary>
    public static string FillWorld(string text, RunData run) =>
        text.Replace("{place}", run.Place).Replace("{villain}", run.Villain);

    /// <summary>"Elf", "Elf and Pirate", "Paladin, Elf and Pirate".</summary>
    public static string NameList(IEnumerable<PartyMember> members)
    {
        var names = members.Select(m => m.DisplayName).ToList();
        return names.Count switch
        {
            0 => NobodyName,
            1 => names[0],
            _ => string.Join(", ", names.Take(names.Count - 1)) + " and " + names[^1],
        };
    }

    /// <summary>Placeholder names used in the text, e.g. "place" for "{place}".</summary>
    public static IEnumerable<string> UsedIn(string text)
    {
        int start = 0;
        while ((start = text.IndexOf('{', start)) >= 0)
        {
            int end = text.IndexOf('}', start);
            if (end < 0) yield break;
            yield return text.Substring(start + 1, end - start - 1);
            start = end + 1;
        }
    }
}
