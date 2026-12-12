using System;
using System.Collections.Generic;

namespace Quest.Combat;

/// <summary>
/// A warned attack (PLAN.md section 6.4): squares are marked for a while, then the attack lands on whoever is
/// there at that moment. A hero who steps off in time is safe. The marked squares go in the snapshot so every
/// player sees the warning.
/// </summary>
public sealed class Telegraph
{
    public Telegraph(List<GridPos> squares, double seconds, string kind, Action<CombatSim, Telegraph> land)
    {
        Squares = squares;
        TimeLeft = seconds;
        Kind = kind;
        Land = land;
    }

    public List<GridPos> Squares { get; }
    public double TimeLeft { get; set; }
    /// <summary>What it is, for the screen ("blast", "slam", "boulder", "frost", "broadside", "erupt").</summary>
    public string Kind { get; }
    /// <summary>What happens when the warning runs out.</summary>
    public Action<CombatSim, Telegraph> Land { get; }
}
