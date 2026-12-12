using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story;

/// <summary>How a vote came out: the winning choice, who voted for what, and how a tie was broken.</summary>
public sealed class VoteResult
{
    public int Winner;
    /// <summary>Choice index → player ids who voted for it.</summary>
    public Dictionary<int, List<int>> VotersByChoice = new();
    /// <summary>"" for a clear win, else "host's pick", "coin flip" or "nobody voted".</summary>
    public string TieBreak = "";

    public List<int> VotersFor(int choice) => VotersByChoice.TryGetValue(choice, out var v) ? v : new List<int>();
}

/// <summary>
/// Counts votes (PLAN.md section 9.2): most votes wins; a tie goes to the host's pick; if the host voted for
/// neither tied choice it's a seeded coin flip; if nobody voted, a seeded random choice wins.
/// </summary>
public static class VoteCounter
{
    public const string HostPick = "host's pick";
    public const string CoinFlip = "coin flip";
    public const string NobodyVoted = "nobody voted";

    /// <param name="votes">Player id → index of the choice they voted for (players who didn't vote are absent).</param>
    public static VoteResult Count(int choiceCount, IReadOnlyDictionary<int, int> votes, int hostId, SeededRandom rng)
    {
        var result = new VoteResult { VotersByChoice = GroupVotes(votes) };
        if (votes.Count == 0)
        {
            result.Winner = rng.NextInt(choiceCount);
            result.TieBreak = NobodyVoted;
            return result;
        }
        var leaders = Leaders(result.VotersByChoice);
        result.Winner = leaders.Count == 1 ? leaders[0] : BreakTie(leaders, votes, hostId, rng, result);
        return result;
    }

    private static Dictionary<int, List<int>> GroupVotes(IReadOnlyDictionary<int, int> votes) =>
        votes.GroupBy(v => v.Value).ToDictionary(g => g.Key, g => g.Select(v => v.Key).OrderBy(id => id).ToList());

    private static List<int> Leaders(Dictionary<int, List<int>> byChoice)
    {
        int most = byChoice.Values.Max(v => v.Count);
        return byChoice.Where(c => c.Value.Count == most).Select(c => c.Key).OrderBy(c => c).ToList();
    }

    private static int BreakTie(List<int> leaders, IReadOnlyDictionary<int, int> votes, int hostId, SeededRandom rng, VoteResult result)
    {
        if (votes.TryGetValue(hostId, out var hostChoice) && leaders.Contains(hostChoice))
        {
            result.TieBreak = HostPick;
            return hostChoice;
        }
        result.TieBreak = CoinFlip;
        return rng.Pick(leaders);
    }
}
