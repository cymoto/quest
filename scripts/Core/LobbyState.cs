using System.Collections.Generic;
using System.Linq;

namespace Quest.Core;

/// <summary>One player in the lobby and their class pick.</summary>
public sealed class LobbyPlayer
{
    public int PlayerId { get; set; }
    public string Name { get; set; } = "";
    public bool IsHost { get; set; }
    public string ClassKey { get; set; }
    public bool Locked { get; set; }
}

/// <summary>
/// Who is in the group and which classes they picked (PLAN.md section 11). Nobody can pick a class someone
/// else has; players can change until they lock; the host starts when everyone has locked.
/// </summary>
/// <summary>What confirming a class card does; see LobbyState.ConfirmOn.</summary>
public enum ClassConfirm { None, Pick, Lock, Start }

public sealed class LobbyState
{
    public const int MaxPlayers = 4;

    public List<LobbyPlayer> Players { get; set; } = new();
    /// <summary>Vote timer in seconds; 0 means off.</summary>
    public int VoteTimerSeconds { get; set; }
    public string Seed { get; set; } = "";

    public LobbyPlayer Player(int id) => Players.FirstOrDefault(p => p.PlayerId == id);
    public LobbyPlayer Host => Players.FirstOrDefault(p => p.IsHost);
    public bool IsFull => Players.Count >= MaxPlayers;

    public LobbyPlayer Add(int playerId, string name, bool isHost)
    {
        var player = new LobbyPlayer { PlayerId = playerId, Name = name, IsHost = isHost };
        Players.Add(player);
        return player;
    }

    public void Remove(int playerId) => Players.RemoveAll(p => p.PlayerId == playerId);

    /// <summary>The player holding a class, or null when it is free.</summary>
    public LobbyPlayer HolderOf(string classKey) => Players.FirstOrDefault(p => p.ClassKey == classKey);

    /// <summary>Picks a class if nobody else has it and the player hasn't locked.</summary>
    public bool TryPick(int playerId, string classKey)
    {
        var player = Player(playerId);
        if (player == null || player.Locked || !HeroClasses.IsClass(classKey)) return false;
        var holder = HolderOf(classKey);
        if (holder != null && holder != player) return false;
        player.ClassKey = classKey;
        return true;
    }

    public bool TryLock(int playerId)
    {
        var player = Player(playerId);
        if (player?.ClassKey == null) return false;
        player.Locked = true;
        return true;
    }

    public bool EveryoneLocked => Players.Count > 0 && Players.All(p => p.Locked);

    /// <summary>
    /// What confirming a class card does for this player (J, Enter or a click on the card): pick a free class,
    /// lock in their own pick, or, for the host once everyone has locked, start the run.
    /// </summary>
    public ClassConfirm ConfirmOn(int playerId, string classKey)
    {
        var player = Player(playerId);
        if (player == null) return ClassConfirm.None;
        if (player.Locked) return player.IsHost && EveryoneLocked ? ClassConfirm.Start : ClassConfirm.None;
        if (player.ClassKey == classKey) return ClassConfirm.Lock;
        return HolderOf(classKey) == null ? ClassConfirm.Pick : ClassConfirm.None;
    }

    /// <summary>Clears picks for a new run with the same group.</summary>
    public void ResetPicks()
    {
        foreach (var p in Players) (p.ClassKey, p.Locked) = (null, false);
    }
}
