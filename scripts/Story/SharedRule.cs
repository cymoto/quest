using System.Collections.Generic;
using System.Linq;

namespace Quest.Story;

/// <summary>
/// A choice that any event can offer when the scene's tags fit, from pieces.json "rules": "Leave it" for every
/// discovery, "Slip through the {cover}" for an obstacle somewhere with cover. The choice itself is an ordinary
/// story choice (label, requires, chosen, outvoted); its first tag is its approach, and an event never gets a
/// second choice with the same approach.
/// </summary>
public sealed class SharedRule
{
    public string Id;
    public StoryChoice Choice;
    public List<string> Needs = new();
    public List<string> Forbids = new();

    public string Approach => Choice.Tags.FirstOrDefault();

    public bool FitsScene(ICollection<string> sceneTags) => TagMatch.Fits(sceneTags, Needs, Forbids);
}
