using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Campaign;
using Quest.Combat;
using Quest.Core;
using Quest.Data;
using Quest.Scenes;
using Quest.Story;

namespace Quest.Autoload;

/// <summary>
/// Autoload: the current run. Loads the story data at startup, builds a run from the lobby's picks and a
/// seed, runs each story vote, and moves the players from stop to stop: story events, fights, the end screen.
/// The run itself (CampaignRun) is plain C# rules code; this autoload is the Godot side that owns it and
/// switches scenes. It must be an autoload because each screen is a scene that gets freed when the next one
/// loads, but the run has to last from the first event to the end screen.
///
/// Online, every machine builds the same run from the shared seed and applies the same results in the same
/// order (votes, fight results, players leaving), sent by the host through NetSession. The host's results are
/// final: clients never resolve a vote or a fight on their own.
/// </summary>
public partial class RunState : Node
{
    private const string StoryFolder = "res://data/story/";
    private const string MainEventsFile = "events.json";

    /// <summary>Who plays which class, sent when the run starts.</summary>
    public sealed record RunStart(string Seed, List<RunPlayer> Players, int HostId);
    public sealed record CastVote(int PlayerId, int Choice);

    public static RunState Instance { get; private set; }

    public StoryRules Rules { get; } = StoryRules.CreateDefault();
    public StoryLibrary Library { get; private set; }
    public CampaignRun Run { get; private set; }
    /// <summary>The vote at the current story stop, or null.</summary>
    public VoteSession Votes { get; private set; }
    /// <summary>The outcome of the current story stop once its vote has closed, else null.</summary>
    public StoryResolution Resolution { get; private set; }

    /// <summary>Raised when a vote arrives or the story resolves, so the Story screen can redraw.</summary>
    public event Action StoryChanged;
    /// <summary>Raised with a player's id when they leave mid-run (the Combat screen removes their hero).</summary>
    public event Action<int> PlayerRemoved;

    private static NetSession Net => NetSession.Instance;
    private static bool IsHost => Net.IsHost;
    private bool _resolveSent;

    public override void _EnterTree()
    {
        Instance = this;
        LoadStory();
    }

    // Register this autoload's network message handlers (NetSession is earlier in the autoload list).
    public override void _Ready()
    {
        Net.On<RunStart>(NetMessages.RunStarted, (_, start) => BeginRun(start));
        Net.On<int>(NetMessages.Vote, OnVoteRequest);
        Net.On<CastVote>(NetMessages.VoteCast, (_, vote) => OnVoteCast(vote));
        Net.On<Dictionary<int, int>>(NetMessages.StoryResolved, (_, votes) => OnStoryResolved(votes));
        Net.On<object>(NetMessages.Advance, (_, _) => AdvanceAndGo());
        Net.On<FightResult>(NetMessages.FightFinished, (_, result) => OnFightFinished(result));
        Net.On<int>(NetMessages.PlayerLeft, (_, id) => RemovePlayer(id));
    }

    // ---- story data ----

    /// <summary>Loads events.json first (it lists the enemies), then every other .json file in data/story.</summary>
    public void LoadStory()
    {
        Library = new StoryLibrary();
        var loader = new EventLoader(Rules, Library);
        // FileAccess and DirAccess are Godot's file APIs; they read "res://" paths, which work both in the
        // editor and inside an exported game (where the files are packed into one archive).
        foreach (var file in StoryFiles()) loader.LoadFile(FileAccess.GetFileAsString(StoryFolder + file), file);
        ReportProblems();
        Log.Info($"Story: loaded {Library.Events.Count} events.");
    }

    private static string[] StoryFiles() =>
        DirAccess.GetFilesAt(StoryFolder)
            .Where(f => f.EndsWith(".json"))
            .OrderBy(f => f == MainEventsFile ? 0 : 1).ThenBy(f => f)
            .ToArray();

    private void ReportProblems()
    {
        foreach (var problem in Library.Problems.All)
        {
            // GD.PushError shows a red error in the editor's Debugger and Output panels.
            if (problem.IsError) GD.PushError($"Story: {problem}");
            else Log.Warn($"Story: {problem}");
        }
    }

    // ---- starting and ending ----

    /// <summary>Host: starts a run for the lobby's players with this seed (a random one when empty).</summary>
    public void StartRun(LobbyState lobby, string seed)
    {
        if (!IsHost) return;
        if (string.IsNullOrWhiteSpace(seed)) seed = NewSeed();
        var players = lobby.Players.Select(p => new RunPlayer(p.PlayerId, p.ClassKey)).ToList();
        Net.ToEveryone(NetMessages.RunStarted, new RunStart(seed, players, lobby.Host.PlayerId));
    }

    /// <summary>Everyone: builds the run from the shared seed and opens its first stop.</summary>
    private void BeginRun(RunStart start)
    {
        Run = new CampaignGenerator(Library, Rules, Tuning.Data).Generate(start.Seed, start.Players, start.HostId);
        Log.Info($"Run started with seed '{start.Seed}': {Run.Data.Quest}, against {Run.Data.Villain}.");
        GoToCurrentNode();
    }

    /// <summary>
    /// For opening a run screen on its own in the editor (F6, "run current scene"): a solo Paladin run with a
    /// random seed, so the screen has something to show.
    /// </summary>
    public void StartDebugRun()
    {
        var session = GameSession.Instance;
        session.StartSolo();
        session.Lobby.TryPick(session.LocalPlayerId, HeroClasses.Paladin);
        session.Lobby.TryLock(session.LocalPlayerId);
        StartRun(session.Lobby, "");
    }

    public static string NewSeed() => $"run-{GD.Randi() % 1000000:000000}";

    /// <summary>Forgets the run (leaving a game, or back to the lobby after Run End).</summary>
    public void EndRun()
    {
        Run = null;
        Votes = null;
        Resolution = null;
    }

    // ---- moving through the run ----

    /// <summary>Opens the screen for where the run is now.</summary>
    public void GoToCurrentNode()
    {
        if (Run.IsOver) { ChangeScene(Screens.RunEnd); return; }
        if (Run.Current.IsStory) { OpenStory(); return; }
        OpenFight();
    }

    private void OpenStory()
    {
        int timer = Net.IsOnline ? GameSession.Instance.Lobby.VoteTimerSeconds : 0;
        Votes = new VoteSession(Run.Data.Party.Select(m => m.PlayerId), Run.VisibleChoices().Count, timer);
        Resolution = null;
        _resolveSent = false;
        ChangeScene(Screens.Story);
    }

    /// <summary>
    /// Scenes can't take constructor arguments, so the fight setup is parked in FightLauncher for the Combat
    /// screen to pick up in its _Ready. Clients get a remote fight: they draw what the host sends.
    /// </summary>
    private void OpenFight()
    {
        if (IsHost) FightLauncher.Prepare(Run.FightSetup(), FinishFight);
        else FightLauncher.PrepareRemote();
        ChangeScene(Screens.Combat);
    }

    /// <summary>Host: the story result was read; everyone moves on.</summary>
    public void FinishStoryNode()
    {
        if (IsHost && Resolution != null) Net.ToEveryone(NetMessages.Advance);
    }

    private void AdvanceAndGo()
    {
        Run.Advance();
        GoToCurrentNode();
    }

    /// <summary>Host: the Combat screen's result was read; everyone applies it and moves on.</summary>
    private void FinishFight(FightResult result) => Net.ToEveryone(NetMessages.FightFinished, result);

    private void OnFightFinished(FightResult result)
    {
        Run.ApplyFightResult(result);
        AdvanceAndGo();
    }

    // ---- voting ----

    /// <summary>This player's vote. It goes to the host, who shares it with everyone.</summary>
    public void CastLocalVote(int choice) => Net.ToHost(NetMessages.Vote, choice);

    private void OnVoteRequest(int from, int choice)
    {
        if (Votes != null && Resolution == null && Votes.CanCast(from, choice))
            Net.ToEveryone(NetMessages.VoteCast, new CastVote(from, choice));
    }

    private void OnVoteCast(CastVote vote)
    {
        Votes?.Cast(vote.PlayerId, vote.Choice);
        StoryChanged?.Invoke();
        ResolveIfClosed();
    }

    // _Process runs every frame: here it counts the vote timer down by delta (seconds since the last frame).
    public override void _Process(double delta)
    {
        if (Votes == null || Resolution != null) return;
        Votes.Tick(delta);
        ResolveIfClosed();
    }

    /// <summary>Host: once everyone voted (or the timer ran out), the final votes go to everyone.</summary>
    private void ResolveIfClosed()
    {
        if (!IsHost || _resolveSent || Votes == null || !Votes.IsClosed) return;
        _resolveSent = true;
        Net.ToEveryone(NetMessages.StoryResolved, new Dictionary<int, int>(Votes.Votes));
    }

    /// <summary>Everyone resolves the same votes the same way, so every machine gets the same outcome.</summary>
    private void OnStoryResolved(Dictionary<int, int> votes)
    {
        if (Run?.Current?.IsStory != true || Resolution != null) return;
        Resolution = Run.ResolveStory(votes);
        StoryChanged?.Invoke();
    }

    // ---- players leaving ----

    /// <summary>Host: a player closed their game mid-run; their hero leaves the run on every machine.</summary>
    public void PlayerLeft(int playerId)
    {
        if (Run != null && !Run.IsOver) Net.ToEveryone(NetMessages.PlayerLeft, playerId);
    }

    private void RemovePlayer(int playerId)
    {
        if (Run == null) return;
        Run.RemovePlayer(playerId);
        Votes?.RemovePlayer(playerId);
        PlayerRemoved?.Invoke(playerId);
        StoryChanged?.Invoke();
        ResolveIfClosed();
    }

    // Frees the current screen's scene and loads the new one (at the end of this frame, not instantly).
    private void ChangeScene(string scene) => GetTree().ChangeSceneToFile(scene);
}
