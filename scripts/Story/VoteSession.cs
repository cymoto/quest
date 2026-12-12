using System.Collections.Generic;
using System.Linq;

namespace Quest.Story;

/// <summary>
/// Votes coming in for one story event. Everyone votes at the same time; a vote locks once cast.
/// It closes when every player has voted or the optional timer runs out (players who didn't vote don't count).
/// </summary>
public sealed class VoteSession
{
    private readonly HashSet<int> _players;
    private readonly int _choiceCount;

    /// <param name="timerSeconds">0 for no timer.</param>
    public VoteSession(IEnumerable<int> playerIds, int choiceCount, double timerSeconds)
    {
        _players = playerIds.ToHashSet();
        _choiceCount = choiceCount;
        TimeLeft = timerSeconds;
        HasTimer = timerSeconds > 0;
    }

    public Dictionary<int, int> Votes { get; } = new();
    public bool HasTimer { get; }
    public double TimeLeft { get; private set; }

    public bool IsClosed => _players.All(Votes.ContainsKey) || (HasTimer && TimeLeft <= 0);

    /// <summary>Records a vote. False if the player already voted, isn't in the party, or the vote is closed.</summary>
    public bool Cast(int playerId, int choice)
    {
        if (!CanCast(playerId, choice)) return false;
        Votes[playerId] = choice;
        return true;
    }

    public bool CanCast(int playerId, int choice) =>
        !IsClosed && _players.Contains(playerId) && !Votes.ContainsKey(playerId) && choice >= 0 && choice < _choiceCount;

    public void Tick(double dt)
    {
        if (HasTimer) TimeLeft -= dt;
    }

    /// <summary>A player left: their vote no longer matters and nobody waits for them.</summary>
    public void RemovePlayer(int playerId)
    {
        _players.Remove(playerId);
        Votes.Remove(playerId);
    }
}
