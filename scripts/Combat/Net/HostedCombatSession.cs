using System;
using System.Collections.Generic;

namespace Quest.Combat.Net;

/// <summary>
/// The host's side of an online fight: runs the simulation like solo play, and also hands every event
/// (reliably) and a snapshot about 20 times a second to whatever sends them to the clients.
/// Commands from clients arrive through Receive.
/// </summary>
public sealed class HostedCombatSession : ICombatSession
{
    /// <summary>PLAN.md section 12: the host sends a snapshot about 20 times a second. Network rate, not gameplay.</summary>
    public const double SnapshotInterval = 1.0 / 20;

    private readonly LocalCombatSession _local;
    private readonly Action<List<CombatEvent>> _sendEvents;
    private readonly Action<CombatSnapshot> _sendSnapshot;
    private readonly Action<FightResult> _sendResult;
    private double _sinceSnapshot = SnapshotInterval;
    private bool _resultSent;

    public HostedCombatSession(LocalCombatSession local, Action<List<CombatEvent>> sendEvents,
                               Action<CombatSnapshot> sendSnapshot, Action<FightResult> sendResult)
    {
        _local = local;
        _sendEvents = sendEvents;
        _sendSnapshot = sendSnapshot;
        _sendResult = sendResult;
    }

    public CombatSim Sim => _local.Sim;
    public int LocalPlayerId => _local.LocalPlayerId;
    public CombatSnapshot Snapshot => _local.Snapshot;
    public FightResult Result => _local.Result;

    public void Update(double dt)
    {
        _local.Update(dt);
        SendSnapshotWhenDue(dt);
        if (Result != null && !_resultSent) SendResult();
    }

    private void SendSnapshotWhenDue(double dt)
    {
        _sinceSnapshot += dt;
        if (_sinceSnapshot < SnapshotInterval) return;
        _sinceSnapshot = 0;
        _sendSnapshot(Snapshot);
    }

    private void SendResult()
    {
        _resultSent = true;
        _sendSnapshot(Snapshot);
        _sendResult(Result);
    }

    /// <summary>Events go to the screen here and to the clients at the same time.</summary>
    public List<CombatEvent> TakeEvents()
    {
        var events = _local.TakeEvents();
        if (events.Count > 0) _sendEvents(events);
        return events;
    }

    public void Send(CombatCommand command) => _local.Send(command);

    /// <summary>A command from a client. Players may only act for themselves.</summary>
    public void Receive(int fromPlayerId, CombatCommand command)
    {
        if (command.PlayerId != fromPlayerId) return;
        _local.Send(command);
    }

    public void RemovePlayer(int playerId) => Sim.RemovePlayer(playerId);
}
