using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Prompts;

namespace Quest.Combat.Net;

/// <summary>
/// A client's view of a fight running on the host. It never simulates: it keeps the latest snapshot,
/// queues the events that arrive, and sends the player's commands to the host. Prompts for this player's
/// own hero are answered locally (PromptAnswer) and only the pass goes to the host.
/// </summary>
public sealed class RemoteCombatSession : ICombatSession
{
    private readonly Action<CombatCommand> _sendToHost;
    private readonly List<CombatEvent> _events = new();
    private PromptAnswer _answer;

    public RemoteCombatSession(int localPlayerId, Action<CombatCommand> sendToHost)
    {
        LocalPlayerId = localPlayerId;
        _sendToHost = sendToHost;
    }

    public int LocalPlayerId { get; }
    public CombatSnapshot Snapshot { get; private set; } = new();
    public FightResult Result { get; private set; }

    // ---- from the host ----

    public void ReceiveSnapshot(CombatSnapshot snapshot)
    {
        Snapshot = snapshot;
        TrackOwnPrompt();
    }

    public void ReceiveEvents(IEnumerable<CombatEvent> events) => _events.AddRange(events);
    public void ReceiveResult(FightResult result) => Result = result;

    /// <summary>Starts a fresh local answer when the host shows a new prompt; shows local progress on it.</summary>
    private void TrackOwnPrompt()
    {
        var mine = OwnPrompt();
        if (mine == null) { _answer = null; return; }
        if (_answer?.PromptId != mine.Id) _answer = new PromptAnswer(mine);
        mine.Progress = _answer.Progress;
    }

    private PromptState OwnPrompt() => Snapshot.Prompts.FirstOrDefault(p => p.PlayerId == LocalPlayerId);

    // ---- ICombatSession ----

    /// <summary>Counts prompt timers down between snapshots so the rings move smoothly.</summary>
    public void Update(double dt)
    {
        foreach (var prompt in Snapshot.Prompts) prompt.TimeLeft = Math.Max(0, prompt.TimeLeft - dt);
    }

    public List<CombatEvent> TakeEvents()
    {
        var events = _events.ToList();
        _events.Clear();
        return events;
    }

    /// <summary>Arrow presses are checked here; everything else goes to the host.</summary>
    public void Send(CombatCommand command)
    {
        if (command.Kind == CombatCommandKind.Arrow) PressArrow(command.Arrow);
        else _sendToHost(command);
    }

    private void PressArrow(Arrow arrow)
    {
        if (_answer == null) return;
        bool completed = _answer.Press(arrow);
        var mine = OwnPrompt();
        if (mine != null) mine.Progress = _answer.Progress;
        if (completed) _sendToHost(CombatCommand.Answer(LocalPlayerId, passed: true));
    }
}
