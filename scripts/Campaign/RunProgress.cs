using System.Collections.Generic;
using System.Linq;

namespace Quest.Campaign;

/// <summary>How a stop on the run map looks: already passed, where the party stands now, or still to come.</summary>
public enum StopState { Visited, Here, Ahead }

/// <summary>Where the party is among the run's stops, for the run map: the stop number and the next fight.</summary>
public sealed class RunProgress
{
    private readonly IReadOnlyList<CampaignNode> _nodes;

    public RunProgress(IReadOnlyList<CampaignNode> nodes, int position)
    {
        _nodes = nodes;
        Position = position;
    }

    /// <summary>Index of the current stop (0 is the first).</summary>
    public int Position { get; }
    public int StopNumber => Position + 1;
    public int TotalStops => _nodes.Count;

    /// <summary>The next fight at or after the current stop, or null when no fight is left.</summary>
    private CampaignNode NextFight => _nodes.Skip(Position).FirstOrDefault(n => n.IsFight);

    /// <summary>Stops until the next fight: 0 when this stop is a fight, null when none is left.</summary>
    public int? StopsToNextFight => NextFight == null ? null : NextFight.Index - Position;

    /// <summary>"fight1", "fight2" or "boss" for the next fight, or null when none is left.</summary>
    public string NextFightKind => NextFight?.Kind;

    public StopState StateOf(int index) =>
        index < Position ? StopState.Visited : index == Position ? StopState.Here : StopState.Ahead;
}
