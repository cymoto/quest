using System.Collections.Generic;
using System.Linq;

namespace Quest.Campaign;

/// <summary>
/// One stop at the weapon shop: who is still shopping. The run moves on once every player in the party
/// has pressed Done (a player who leaves the game no longer counts).
/// </summary>
public sealed class ShopVisit
{
    private readonly HashSet<int> _players;
    private readonly HashSet<int> _done = new();

    public ShopVisit(IEnumerable<int> playerIds) => _players = playerIds.ToHashSet();

    public bool IsClosed => _players.All(_done.Contains);
    public bool IsDone(int playerId) => _done.Contains(playerId);

    /// <summary>The player has finished shopping. False when they aren't in the party or were already done.</summary>
    public bool MarkDone(int playerId) => _players.Contains(playerId) && _done.Add(playerId);

    public void RemovePlayer(int playerId)
    {
        _players.Remove(playerId);
        _done.Remove(playerId);
    }
}
