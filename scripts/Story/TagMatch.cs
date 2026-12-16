using System.Collections.Generic;
using System.Linq;

namespace Quest.Story;

/// <summary>The one tag rule every piece uses: a set fits when it has every "needs" tag and no "forbids" tag.</summary>
public static class TagMatch
{
    public static bool Fits(ICollection<string> tags, IEnumerable<string> needs, IEnumerable<string> forbids) =>
        needs.All(tags.Contains) && !forbids.Any(tags.Contains);
}
