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
/// leaving), all sent by the host. Clients never resolve a vote or a fight on their own: they only ask.
/// In solo the same calls run on this machine alone.
/// </summary>
public sealed class RunSync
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
        _hub.OnRequest<int>(NetMessages.Vote, OnVoteRequest);
        _hub.On<CastVote>(NetMessages.VoteCast, (_, vote) => OnVoteCast(vote));
        _hub.On<Dictionary<int, int>>(NetMessages.StoryResolved, (_, votes) => OnStoryResolved(votes));
        _hub.On<object>(NetMessages.Advance, (_, _) => AdvanceAndOpen());
        _hub.On<FightResult>(NetMessages.FightFinished, (_, result) => OnFightFinished(result));
        _hub.On<int>(NetMessages.PlayerLeft, (_, id) => RemovePlayer(id));
        _hub.OnRequest<string>(NetMessages.ShopBuy, OnBuyRequest);
        _hub.On<Purchase>(NetMessages.ShopBought, (_, purchase) => OnBought(purchase));
        _hub.OnRequest<object>(NetMessages.ShopDone, (from, _) => OnDoneRequest(from));
        _hub.On<int>(NetMessages.ShopFinished, (_, id) => OnFinishedShopping(id));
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

    private void OpenStory()
    {
        Votes = new VoteSession(Run.Data.Party.Select(m => m.PlayerId), Run.VisibleChoices().Count, _voteTimerSeconds);
        StopOpened?.Invoke(RunStop.Story);
    }

    /// <summary>Host: the story result was read; everyone moves on.</summary>
    public void FinishStoryNode()
    {
        if (!IsHost || Resolution == null || _stopFinished) return;
        _stopFinished = true;
        _hub.ToEveryone(NetMessages.Advance);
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

    // ---- voting ----

    /// <summary>This player's vote. It goes to the host, who shares it with everyone if it is allowed.</summary>
    public void CastLocalVote(int choice) => _hub.ToHost(NetMessages.Vote, choice);

    private void OnVoteRequest(int from, int choice)
    {
        if (Votes != null && Resolution == null && Votes.CanCast(from, choice))
            _hub.ToEveryone(NetMessages.VoteCast, new CastVote(from, choice));
    }

    private void OnVoteCast(CastVote vote)
    {
        Votes?.Cast(vote.PlayerId, vote.Choice);
        StoryChanged?.Invoke();
        ResolveIfClosed();
    }

    /// <summary>Counts the vote timer down. Every machine shows it; only the host's closes the vote.</summary>
    public void Tick(double dt)
    {
        if (Votes == null || Resolution != null) return;
        Votes.Tick(dt);
        ResolveIfClosed();
    }

    /// <summary>Host: once everyone voted (or the timer ran out), the final votes go to everyone.</summary>
    private void ResolveIfClosed()
    {
        if (!IsHost || _resolveSent || Votes?.IsClosed != true) return;
        _resolveSent = true;
        _hub.ToEveryone(NetMessages.StoryResolved, new Dictionary<int, int>(Votes.Votes));
    }

    /// <summary>Everyone resolves the same votes the same way, so every machine gets the same outcome.</summary>
    private void OnStoryResolved(Dictionary<int, int> votes)
    {
        if (Run?.Current?.IsStory != true || Resolution != null) return;
        Resolution = Run.ResolveStory(votes);
        StoryChanged?.Invoke();
    }

    // ---- the weapon shop ----

    private void OpenShop()
    {
        Shop = new ShopVisit(Run.Data.Party.Select(m => m.PlayerId));
        StopOpened?.Invoke(RunStop.Shop);
    }

    /// <summary>This player wants an item for their own hero. The host checks it and tells everyone.</summary>
    public void Buy(string itemId) => _hub.ToHost(NetMessages.ShopBuy, itemId);

    /// <summary>This player has finished shopping. Once everyone has, the host moves the run on.</summary>
    public void LeaveShop() => _hub.ToHost(NetMessages.ShopDone);

    /// <summary>Host: a purchase is shared only if the player is still shopping and the shop's rules allow it.</summary>
    private void OnBuyRequest(int from, string itemId)
    {
        var member = Run?.Data.Member(from);
        if (Shop == null || Shop.IsDone(from) || member == null) return;
        if (Run.Shop.Offer(member, itemId).CanBuy) _hub.ToEveryone(NetMessages.ShopBought, new Purchase(from, itemId));
    }

    /// <summary>Every machine makes the same purchase in the same order, so gold and weapons match everywhere.</summary>
    private void OnBought(Purchase purchase)
    {
        if (Shop == null) return;
        Run.Buy(purchase.PlayerId, purchase.ItemId);
        ShopChanged?.Invoke();
    }

    private void OnDoneRequest(int from)
    {
        if (Shop != null && !Shop.IsDone(from) && Run.Data.Member(from) != null)
            _hub.ToEveryone(NetMessages.ShopFinished, from);
    }

    private void OnFinishedShopping(int playerId)
    {
        Shop?.MarkDone(playerId);
        ShopChanged?.Invoke();
        LeaveShopIfEveryoneIsDone();
    }

    /// <summary>Host: once every player is done, everyone moves on (once).</summary>
    private void LeaveShopIfEveryoneIsDone()
    {
        if (!IsHost || Shop?.IsClosed != true || _stopFinished) return;
        _stopFinished = true;
        _hub.ToEveryone(NetMessages.Advance);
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
