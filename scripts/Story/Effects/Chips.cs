using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story.Effects;

/// <summary>Builds the short effect summaries shown on the result screen.</summary>
public static class Chips
{
    /// <summary>"Party" when it hits everyone in a group, otherwise "Elf, Pirate".</summary>
    public static string Who(IReadOnlyList<PartyMember> targets, StoryContext ctx) =>
        targets.Count > 1 && targets.Count == ctx.Party.Count
            ? "Party"
            : string.Join(", ", targets.Select(t => t.DisplayName));

    public static string Signed(double value) => value >= 0 ? $"+{value:0.##}" : $"{value:0.##}";
}
