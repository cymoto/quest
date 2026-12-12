using System.Collections.Generic;
using System.Linq;

namespace Quest.Combat;

/// <summary>Runs the simulation on this machine: solo play and the host's side of an online fight.</summary>
public sealed class LocalCombatSession : ICombatSession
{
    private readonly List<CombatEvent> _pendingEvents = new();

    public LocalCombatSession(CombatSim sim, int localPlayerId)
    {
        Sim = sim;
        LocalPlayerId = localPlayerId;
        Snapshot = SnapshotBuilder.From(sim);
    }

    public CombatSim Sim { get; }
    public int LocalPlayerId { get; set; }
    public CombatSnapshot Snapshot { get; private set; }
    public FightResult Result => Sim.IsOver ? Sim.Result() : null;

    public void Update(double dt)
    {
        Sim.Step(dt);
        _pendingEvents.AddRange(Sim.TakeEvents());
        Snapshot = SnapshotBuilder.From(Sim);
    }

    public List<CombatEvent> TakeEvents()
    {
        var events = _pendingEvents.ToList();
        _pendingEvents.Clear();
        return events;
    }

    public void Send(CombatCommand command) => command.ApplyTo(Sim);
}
