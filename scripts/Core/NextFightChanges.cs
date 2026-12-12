using System.Collections.Generic;
using System.Linq;

namespace Quest.Core;

/// <summary>
/// Everything story events changed about the next fight (PLAN.md section 6.5). Cleared after each fight.
/// The boss HP percent is kept separately in the run because it only matters at the boss.
/// </summary>
public sealed class NextFightChanges
{
    public static readonly string[] KnownFlags = { "ambush", "headstart", "shield", "slow" };
    public static readonly string[] AbilitySlots = { "skill", "ult" };

    /// <summary>Enemy type → how many extra to add to wave 1.</summary>
    public Dictionary<string, int> Spawns { get; } = new();
    /// <summary>Enemy type → how many spawns to take out of wave 1.</summary>
    public Dictionary<string, int> Removes { get; } = new();
    public HashSet<string> Flags { get; } = new();
    /// <summary>(class, "skill" or "ult") pairs that start the fight ready.</summary>
    public HashSet<(string ClassKey, string Slot)> Ready { get; } = new();

    public void AddSpawn(string type, int count) => Spawns[type] = Spawns.GetValueOrDefault(type) + count;
    public void AddRemove(string type, int count) => Removes[type] = Removes.GetValueOrDefault(type) + count;
    public bool HasFlag(string flag) => Flags.Contains(flag);
    public bool StartsReady(string classKey, string slot) => Ready.Contains((classKey, slot));
    public int TotalRemoved => Removes.Values.Sum();

    public bool IsEmpty => Spawns.Count == 0 && Removes.Count == 0 && Flags.Count == 0 && Ready.Count == 0;

    public void Clear()
    {
        Spawns.Clear();
        Removes.Clear();
        Flags.Clear();
        Ready.Clear();
    }
}
