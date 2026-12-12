using System.Collections.Generic;
using System.Linq;
using Quest.Story;

namespace Quest.Campaign;

/// <summary>One line of the end screen's vote log: the split, the winner, tie-breaks and who was outvoted.</summary>
public sealed class VoteLogEntry
{
    public int NodeIndex;
    public string EventTitle;
    public string Winner;
    public string TieBreak;
    /// <summary>Choice label → names of who voted for it.</summary>
    public List<(string Label, List<string> Voters)> Split = new();

    public IEnumerable<string> Outvoted => Split.Where(s => s.Label != Winner).SelectMany(s => s.Voters);

    public static VoteLogEntry From(int nodeIndex, StoryResolution resolution, System.Func<int, string> nameOf) => new()
    {
        NodeIndex = nodeIndex,
        EventTitle = resolution.Event.Title,
        Winner = resolution.Choices[resolution.Vote.Winner].Label,
        TieBreak = resolution.Vote.TieBreak,
        Split = resolution.Choices
            .Select((c, i) => (c.Label, resolution.Vote.VotersFor(i).Select(nameOf).ToList()))
            .Where(s => s.Item2.Count > 0 || s.Label == resolution.Choices[resolution.Vote.Winner].Label)
            .ToList(),
    };

    public override string ToString()
    {
        var split = string.Join("; ", Split.Select(s => $"{s.Label}: {(s.Voters.Count == 0 ? "no votes" : string.Join(", ", s.Voters))}"));
        var tie = string.IsNullOrEmpty(TieBreak) ? "" : $" ({TieBreak})";
        return $"{EventTitle}: {Winner}{tie}. {split}";
    }
}
