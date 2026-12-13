using System;
using System.Collections.Generic;
using Godot;
using Quest.Core;
using Quest.Data;
using Quest.Platform;
using Steamworks;

namespace Quest.Autoload;

/// <summary>
/// Autoload: starts Steam when the game starts and keeps it running (PLAN.md milestone 8). Everything Steam
/// does for us (connections, lobbies, invites) goes through the objects made here.
///
/// It fails soft: if Steam isn't open (or isn't installed), IsRunning is false, the menu says so, and solo
/// and LAN play work exactly as before.
///
/// Godot and Steam ideas used here:
/// - An autoload is a node Godot creates at startup and keeps for the whole game (see Tuning.cs). It is listed
///   before NetSession in project.godot, so Steam is up before the network code asks for it.
/// - Steam doesn't call us whenever it likes: it saves its reports until SteamAPI.RunCallbacks(), which we
///   call once a frame from _Process. So every Steam report is handled on the main thread, between frames.
/// - Outside the Steam client, Steam learns which game this is from a file called steam_appid.txt in the
///   current folder. We write it from data/steam.json (app id 480 for testing) just before starting Steam,
///   so the app id lives in one place. When Steam itself launches the game it says which app it is, and the
///   file isn't needed.
/// </summary>
public partial class SteamService : Node
{
    private const string AppIdFileName = "steam_appid.txt";
    private const string LaunchedBySteamVariable = "SteamAppId";

    public static SteamService Instance { get; private set; }

    /// <summary>True once Steam started; false when it isn't open, with the reason in NotRunningReason.</summary>
    public bool IsRunning { get; private set; }
    public string NotRunningReason { get; private set; } = "";

    public SteamworksSockets Sockets { get; private set; }
    public SteamworksLobbies Lobbies { get; private set; }

    /// <summary>This player's Steam name ("" without Steam).</summary>
    public string MyName => IsRunning ? SteamFriends.GetPersonaName() : "";

    // _EnterTree runs when the autoload is added at startup, before NetSession's, so Steam is ready first.
    public override void _EnterTree()
    {
        Instance = this;
        Start(SteamConfig.Parse(FileAccess.GetFileAsString(SteamConfig.Path)));
    }

    public override void _Process(double delta)
    {
        if (IsRunning) SteamAPI.RunCallbacks();
    }

    // Runs when the game closes: let Steam tidy up (close connections, leave lobbies).
    public override void _ExitTree()
    {
        if (!IsRunning) return;
        Sockets.Dispose();
        Lobbies.Dispose();
        SteamAPI.Shutdown();
        IsRunning = false;
    }

    // ---- friends and invites (used by the lobby screen) ----

    /// <summary>Steam friends who are online now, by name.</summary>
    public List<(ulong Id, string Name)> OnlineFriends()
    {
        var friends = new List<(ulong, string)>();
        if (!IsRunning) return friends;
        // "Immediate" friends are the player's actual friends list (not people they only share a group with).
        int count = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate);
        for (int i = 0; i < count; i++)
        {
            var friend = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
            if (SteamFriends.GetFriendPersonaState(friend) != EPersonaState.k_EPersonaStateOffline)
                friends.Add((friend.m_SteamID, SteamFriends.GetFriendPersonaName(friend)));
        }
        friends.Sort((a, b) => string.Compare(a.Item2, b.Item2, StringComparison.OrdinalIgnoreCase));
        return friends;
    }

    /// <summary>Sends a friend an invite to this Steam lobby; it pops up in their Steam.</summary>
    public void Invite(ulong lobbyId, ulong friendId)
    {
        if (IsRunning) SteamMatchmaking.InviteUserToLobby(new CSteamID(lobbyId), new CSteamID(friendId));
    }

    /// <summary>
    /// Opens Steam's own invite window. It is part of the Steam overlay (Shift+Tab), which doesn't show in
    /// every game, so the lobby screen also lists friends with its own Invite buttons.
    /// </summary>
    public void OpenInviteWindow(ulong lobbyId)
    {
        if (IsRunning) SteamFriends.ActivateGameOverlayInviteDialog(new CSteamID(lobbyId));
    }

    // ---- starting Steam ----

    private void Start(SteamConfig config)
    {
        try
        {
            IsRunning = InitSteam(config.AppId);
        }
        catch (Exception e) when (e is DllNotFoundException or BadImageFormatException or EntryPointNotFoundException)
        {
            NotRunningReason = "Steam's library could not be loaded.";
            Log.Warn($"Steam: {NotRunningReason} {e.Message}");
            return;
        }
        if (!IsRunning) return;
        // Starts finding Steam's relay servers now, so the first connection doesn't wait for it.
        SteamNetworkingUtils.InitRelayNetworkAccess();
        Sockets = new SteamworksSockets();
        Lobbies = new SteamworksLobbies();
        Log.Info($"Steam: running as app {config.AppId}, signed in as {MyName}.");
    }

    private bool InitSteam(uint appId)
    {
        string message = "";
        var result = WithAppIdFile(appId, () => SteamAPI.InitEx(out message));
        if (result == ESteamAPIInitResult.k_ESteamAPIInitResult_OK) return true;
        NotRunningReason = "Steam isn't running.";
        Log.Info($"Steam: not started ({result}: {message}). Solo and LAN still work.");
        return false;
    }

    /// <summary>
    /// Writes steam_appid.txt to the game's own data folder (user://), starts Steam from there, then goes
    /// back. Skipped when the Steam client launched the game, because it already told Steam the app id.
    /// </summary>
    private static T WithAppIdFile<T>(uint appId, Func<T> start)
    {
        if (!string.IsNullOrEmpty(System.Environment.GetEnvironmentVariable(LaunchedBySteamVariable))) return start();
        // user:// is a folder Godot gives each game for its own files (settings, saves), always writable.
        string folder = ProjectSettings.GlobalizePath("user://");
        System.IO.File.WriteAllText(System.IO.Path.Combine(folder, AppIdFileName), appId.ToString());
        string before = System.IO.Directory.GetCurrentDirectory();
        System.IO.Directory.SetCurrentDirectory(folder);
        try { return start(); }
        finally { System.IO.Directory.SetCurrentDirectory(before); }
    }
}
