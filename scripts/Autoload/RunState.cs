using System;
using System.Linq;
using Godot;
using Quest.Campaign;
using Quest.Combat;
using Quest.Core;
using Quest.Data;
using Quest.Net;
using Quest.Scenes;
using Quest.Story;

namespace Quest.Autoload;

/// <summary>
/// Autoload: the current run. Loads the story data at startup and turns the run's stops into screens: story
/// events, fights, the end screen. The run's rules over the network (the shared seed, votes checked by the
/// host, the same outcomes everywhere, players leaving) live in RunSync, plain C# that is unit tested; this
/// node owns it, ticks its vote timer and switches scenes when it opens a stop. It must be an autoload
/// because each screen is a scene that gets freed when the next one loads, but the run has to last from the
/// first event to the end screen.
/// </summary>
public partial class RunState : Node
{
    private const string StoryFolder = "res://data/story/";
    private const string MainEventsFile = "events.json";

    // Set in _EnterTree, so any script can reach the one RunState as RunState.Instance (see GameSession for why).
    public static RunState Instance { get; private set; }

    public StoryRules Rules { get; } = StoryRules.CreateDefault();
    public StoryLibrary Library { get; private set; }
    /// <summary>The run over the network.</summary>
    public RunSync Sync { get; private set; }

    public CampaignRun Run => Sync.Run;
    /// <summary>The vote at the current story stop, or null.</summary>
    public VoteSession Votes => Sync.Votes;
    /// <summary>The outcome of the current story stop once its vote has closed, else null.</summary>
    public StoryResolution Resolution => Sync.Resolution;
    /// <summary>Who is still shopping at the current shop stop, or null.</summary>
    public ShopVisit Shop => Sync.Shop;

    /// <summary>Raised when a vote arrives or the story resolves, so the Story screen can redraw.</summary>
    public event Action StoryChanged;
    /// <summary>Raised when someone buys something or finishes shopping, so the Shop screen can redraw.</summary>
    public event Action ShopChanged;
    /// <summary>Raised with a player's id when they leave mid-run (the Combat screen removes their hero).</summary>
    public event Action<int> PlayerRemoved;

    private static NetSession Net => NetSession.Instance;

    // NetSession and GameSession are earlier in the autoload list, so the hub and the lobby already exist here.
    public override void _EnterTree()
    {
        Instance = this;
        LoadStory();
        Sync = new RunSync(Net.Hub, Library, Rules, Tuning.Data);
        Sync.StopOpened += OpenStop;
        Sync.StoryChanged += () => StoryChanged?.Invoke();
        Sync.PlayerRemoved += id => PlayerRemoved?.Invoke(id);
        Sync.ShopChanged += () => ShopChanged?.Invoke();
        CoopWiring.Connect(GameSession.Instance.Sync, Sync);
    }

    // ---- story data ----

    /// <summary>Loads events.json first (it lists the enemies), then every other .json file in data/story (pieces.json
    /// holds the tags, locations and shared choices).</summary>
    public void LoadStory()
    {
        Library = new StoryLibrary();
        var loader = new EventLoader(Rules, Library);
        // FileAccess and DirAccess are Godot's file APIs; they read "res://" paths, which work both in the
        // editor and inside an exported game (where the files are packed into one archive).
        foreach (var file in StoryFiles()) loader.LoadFile(FileAccess.GetFileAsString(StoryFolder + file), file);
        // Checks that need every file in: tags against pieces.json's allowed list, locations, events with nowhere to go.
        loader.Finish();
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
    public void StartRun(LobbyState lobby, string seed) =>
        Sync.StartRun(lobby, string.IsNullOrWhiteSpace(seed) ? NewSeed() : seed);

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
    public void EndRun() => Sync.EndRun();

    // ---- moving through the run ----

    /// <summary>The run opened a new stop: show its screen.</summary>
    private void OpenStop(RunStop stop)
    {
        switch (stop)
        {
            case RunStop.Story: ChangeScene(Screens.Story); break;
            case RunStop.Fight: OpenFight(); break;
            case RunStop.Shop: ChangeScene(Screens.Shop); break;
            default: ChangeScene(Screens.RunEnd); break;
        }
    }

    /// <summary>
    /// Scenes can't take constructor arguments, so the fight setup is parked in FightLauncher for the Combat
    /// screen to pick up in its _Ready. Clients get a remote fight: they draw what the host sends.
    /// </summary>
    private void OpenFight()
    {
        if (Sync.IsHost) FightLauncher.Prepare(Run.FightSetup(), Sync.FinishFight);
        else FightLauncher.PrepareRemote();
        ChangeScene(Screens.Combat);
    }

    /// <summary>Host: the story result was read; everyone moves on.</summary>
    public void FinishStoryNode() => Sync.FinishStoryNode();

    // ---- voting ----

    /// <summary>This player's vote. It goes to the host, who shares it with everyone.</summary>
    public void CastLocalVote(int choice) => Sync.CastLocalVote(choice);

    // ---- the weapon shop ----

    /// <summary>This player buys an item for their hero. It goes to the host, who checks it and tells everyone.</summary>
    public void Buy(string itemId) => Sync.Buy(itemId);

    /// <summary>This player has finished shopping; the run moves on once everyone has.</summary>
    public void LeaveShop() => Sync.LeaveShop();

    // _Process runs every frame: here it counts the vote timer down by delta (seconds since the last frame).
    public override void _Process(double delta) => Sync.Tick(delta);

    // Frees the current screen's scene and loads the new one (at the end of this frame, not instantly).
    private void ChangeScene(string scene) => GetTree().ChangeSceneToFile(scene);
}
