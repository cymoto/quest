using System.Collections.Generic;

namespace Quest.Combat;

/// <summary>
/// A fight as the Combat screen sees it. The host (and solo) runs the simulation locally; a client only
/// receives snapshots and events from the host. Either way the screen draws the same thing.
/// </summary>
public interface ICombatSession
{
    /// <summary>The player whose hero this machine controls.</summary>
    int LocalPlayerId { get; }
    CombatSnapshot Snapshot { get; }
    /// <summary>The result once the fight is over, else null.</summary>
    FightResult Result { get; }

    void Update(double dt);
    List<CombatEvent> TakeEvents();
    void Send(CombatCommand command);
}
