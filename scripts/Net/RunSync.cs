using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Campaign;
using Quest.Combat;
using Quest.Core;
using Quest.Data;
using Quest.Story;

namespace Quest.Net;

/// <summary>Where the run is now, so the game knows which screen to open.</summary>
public enum RunStop { Story, Fight, Shop, End }

/// <summary>
/// The current run, shared between machines (PLAN.md section 12). Every machine builds the same run from the
/// host's seed and applies the same results in the same order (votes, story outcomes, fight results, players
/// leaving, shop purchases), all sent by the host. Clients never resolve a vote or a fight on their own: they only ask.
/// In solo the same calls run on this machine alone.
/// This file starts and ends the run, opens each stop and applies fight results and leavers; the story votes are in
/// RunSync.Story.cs and the weapon shop in RunSync.Shop.cs ("partial" lets one class span several files).
/// </summary>
public sealed partial class RunSync
{
    /// <summary>Who plays which class, and the vote timer, sent when the run starts.</summary>
    public sealed record RunStart(string Seed, List<RunPlayer> Players, int HostId, int VoteTimerSeconds);
    /// <summary>A player's story vote, sent to the host: who voted, and for which choice (0 is A).</summary>
    public sealed record CastVote(int PlayerId, int Choice);
    /// <summary>A purchase the host accepted: which player bought which shop item.</summary>
    public sealed record Purchase(int PlayerId, string ItemId);

    private readonly NetHub _hub;
    private readonly CampaignGenerator _generator;
    private int _voteTimerSeconds;
    // The host sends each stop's ending once, however often its button is pressed.
    private bool _stopFinished;
    // ...and the final votes once (a vote and the timer could both close it in one frame).
    private bool _resolveSent;

    public RunSync(NetHub hub, StoryLibrary library, StoryRules rules, TuningData tuning)
    {
        _hub = hub;
        _generator = new CampaignGenerator(library, rules, tuning);
        _hub.On<RunStart>(NetMessages.RunStarted, (_, start) => BeginRun(start));
        _hub.On<object>(NetMessages.Advance, (_, _) => AdvanceAndOpen());
        _hub.On<FightResult>(NetMessages.FightFinished, (_, result) => OnFightFinished(result));
        _hub.On<int>(NetMessages.PlayerLeft, (_, id) => RemovePlayer(id));
        ListenForVotes();
        ListenForShopping();
    }

    public CampaignRun Run { get; private set; }
    /// <summary>The vote at the current story stop, or null.</summary>
    public VoteSession Votes { get; private set; }
    /// <summary>The outcome of the current story stop once its vote has closed, else null.</summary>
    public StoryResolution Resolution { get; private set; }
    /// <summary>Who is still shopping at the current shop stop, or null.</summary>
    public ShopVisit Shop { get; private set; }
    public bool IsHost => _hub.IsHost;
    /// <summary>This machine's player id.</summary>
    public int MyId => _hub.MyId;

    /// <summary>A new stop is open: the story, a fight or the end of the run.</summary>
    public event Action<RunStop> StopOpened;
    /// <summary>A vote arrived or the story resolved, so the Story screen can redraw.</summary>
    public event Action StoryChanged;
    /// <summary>A player left mid-run (the Combat screen removes their hero).</summary>
    public event Action<int> PlayerRemoved;
    /// <summary>Someone bought something or finished shopping, so the Shop screen can redraw.</summary>
    public event Action ShopChanged;

    // ---- starting and ending ----

    /// <summary>Host: starts a run for the lobby's players with this seed. Solo has no vote timer.</summary>
    public void StartRun(LobbyState lobby, string seed)
    {
        if (!IsHost) return;
        var players = lobby.Players.Select(p => new RunPlayer(p.PlayerId, p.ClassKey)).ToList();
        int timer = _hub.IsOnline ? lobby.VoteTimerSeconds : 0;
        _hub.ToEveryone(NetMessages.RunStarted, new RunStart(seed, players, lobby.Host.PlayerId, timer));
    }

    private void BeginRun(RunStart start)
    {
        _voteTimerSeconds = start.VoteTimerSeconds;
        Run = _generator.Generate(start.Seed, start.Players, start.HostId);
        Log.Info($"Run started with seed '{start.Seed}': {Run.Data.Quest}, against {Run.Data.Villain}.");
        OpenCurrentStop();
    }

    /// <summary>Forgets the run (leaving a game, or back to the lobby after the end screen).</summary>
    public void EndRun()
    {
        Run = null;
        Votes = null;
        Resolution = null;
        Shop = null;
    }

    // ---- moving through the run ----

    private void OpenCurrentStop()
    {
        _stopFinished = false;
        _resolveSent = false;
        Votes = null;
        Resolution = null;
        Shop = null;
        if (Run.IsOver) StopOpened?.Invoke(RunStop.End);
        else if (Run.Current.IsStory) OpenStory();
        else if (Run.Current.IsShop) OpenShop();
        else StopOpened?.Invoke(RunStop.Fight);
    }

    /// <summary>Host: the Combat screen's result was read; everyone applies it and moves on.</summary>
    public void FinishFight(FightResult result)
    {
        if (!IsHost || Run?.Current?.IsFight != true || _stopFinished) return;
        _stopFinished = true;
        _hub.ToEveryone(NetMessages.FightFinished, result);
    }

    private void AdvanceAndOpen()
    {
        if (Run == null) return;
        Run.Advance();
        OpenCurrentStop();
    }

    private void OnFightFinished(FightResult result)
    {
        if (Run?.Current?.IsFight != true) return;
        Run.ApplyFightResult(result);
        AdvanceAndOpen();
    }

    // ---- players leaving ----

    /// <summary>Host: a player's connection ended mid-run; their hero leaves the run on every machine.</summary>
    public void PlayerLeft(int playerId)
    {
        if (IsHost && Run != null && !Run.IsOver) _hub.ToEveryone(NetMessages.PlayerLeft, playerId);
    }

    private void RemovePlayer(int playerId)
    {
        if (Run == null) return;
        Run.RemovePlayer(playerId);
        Votes?.RemovePlayer(playerId);
        Shop?.RemovePlayer(playerId);
        PlayerRemoved?.Invoke(playerId);
        StoryChanged?.Invoke();
        ShopChanged?.Invoke();
        ResolveIfClosed();
        LeaveShopIfEveryoneIsDone();
    }
}
