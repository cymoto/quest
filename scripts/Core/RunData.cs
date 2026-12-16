using System.Collections.Generic;
using System.Linq;

namespace Quest.Core;

/// <summary>
/// The state of one run that story events read and change: the party, the run's seeded random generator,
/// the run's place and villain, and the changes waiting for the next fight. Pure C#, shared by story and combat.
/// </summary>
public sealed class RunData
{
    public RunData(string seed, IEnumerable<PartyMember> party, int hostPlayerId)
    {
        Seed = seed;
        Rng = new SeededRandom(seed);
        Party = party.ToList();
        HostPlayerId = hostPlayerId;
    }

    public string Seed { get; }
    public SeededRandom Rng { get; }
    public List<PartyMember> Party { get; }
    public int HostPlayerId { get; }

    public string Place { get; set; } = "";
    public string Villain { get; set; } = "";
    public string Quest { get; set; } = "";

    /// <summary>Tags story outcomes have added this run ({"addTag":"wolf_friends"}); {"hasTag":...} tests them.</summary>
    public HashSet<string> Tags { get; } = new();

    public NextFightChanges NextFight { get; } = new();
    /// <summary>Total boss HP change in percent from story events.</summary>
    public double BossHpPercent { get; set; }

    /// <summary>Enemy type id → display name, from events.json "enemies". Unknown types show their id.</summary>
    public Dictionary<string, string> EnemyNames { get; } = new();

    public string EnemyName(string type) => EnemyNames.TryGetValue(type, out var name) ? name : type;

    public PartyMember Member(int playerId) => Party.FirstOrDefault(m => m.PlayerId == playerId);
    public PartyMember MemberOfClass(string classKey) => Party.FirstOrDefault(m => m.ClassKey == classKey);
    public bool HasClass(string classKey) => Party.Any(m => m.ClassKey == classKey);

    /// <summary>A client left mid-run: their hero is removed (PLAN.md section 12).</summary>
    public void RemovePlayer(int playerId) => Party.RemoveAll(m => m.PlayerId == playerId);
}
