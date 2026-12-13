using System.Collections.Generic;
using System.Linq;
using Quest.Combat;
using Quest.Combat.Net;

namespace Quest.Net;

/// <summary>
/// Puts an online fight on the network (PLAN.md section 12). The host runs the real fight and sends every
/// event reliably and a snapshot about 20 times a second (fast, may be lost); clients draw those and send
/// their commands to the host. Each player answers prompts for their own hero only.
/// </summary>
public static class CombatLink
{
    private static readonly string[] FightMessages =
        { NetMessages.Command, NetMessages.Events, NetMessages.Snapshot, NetMessages.FightOver };

    /// <summary>Host: shares this fight. Everyone else's hero is remote, so their prompts get the lag allowance.</summary>
    public static HostedCombatSession Host(NetHub hub, LocalCombatSession session)
    {
        foreach (var hero in session.Sim.Heroes.Where(h => h.PlayerId != hub.MyId)) session.Sim.RemotePlayers.Add(hero.PlayerId);
        var hosted = new HostedCombatSession(session,
            events => hub.ToClients(NetMessages.Events, events),
            snapshot => hub.ToClients(NetMessages.Snapshot, snapshot, fast: true),
            result => hub.ToClients(NetMessages.FightOver, result));
        hub.OnRequest<CombatCommand>(NetMessages.Command, hosted.Receive);
        return hosted;
    }

    /// <summary>Client: a fight drawn from what the host sends, with this player's commands going to the host.</summary>
    public static RemoteCombatSession Watch(NetHub hub)
    {
        var remote = new RemoteCombatSession(hub.MyId, command => hub.ToHost(NetMessages.Command, command));
        hub.On<CombatSnapshot>(NetMessages.Snapshot, (_, snapshot) => remote.ReceiveSnapshot(snapshot));
        hub.On<List<CombatEvent>>(NetMessages.Events, (_, events) => remote.ReceiveEvents(events));
        hub.On<FightResult>(NetMessages.FightOver, (_, result) => remote.ReceiveResult(result));
        return remote;
    }

    /// <summary>The fight is over or its screen closed: stop handling fight messages.</summary>
    public static void Unlink(NetHub hub)
    {
        foreach (var type in FightMessages) hub.Off(type);
    }
}
