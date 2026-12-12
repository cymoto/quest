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
/// seed, and moves the players from node to node: story events, fights, and the end screen.
/// The run itself (CampaignRun) is plain C# rules code; this autoload is the Godot side that owns it and
/// switches scenes. It must be an autoload because each screen is a scene that gets freed when the next one
/// loads, but the run has to last from the first event to the end screen.
/// </summary>
public partial class RunState : Node
{
    private const string StoryFolder = "res://data/story/";
    private const string MainEventsFile = "events.json";

    public static RunState Instance { get; private set; }

    public StoryRules Rules { get; } = StoryRules.CreateDefault();
    public StoryLibrary Library { get; private set; }
    public CampaignRun Run { get; private set; }

    public override void _EnterTree()
    {
        Instance = this;
        LoadStory();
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

    // ---- running a run ----

    /// <summary>Starts a run for the lobby's players with this seed (a random one when empty).</summary>
    public void StartRun(LobbyState lobby, string seed)
    {
        if (string.IsNullOrWhiteSpace(seed)) seed = NewSeed();
        var players = lobby.Players.Select(p => new RunPlayer(p.PlayerId, p.ClassKey));
        Run = new CampaignGenerator(Library, Rules, Tuning.Data).Generate(seed, players, lobby.Host.PlayerId);
        Log.Info($"Run started with seed '{seed}': {Run.Data.Quest}, against {Run.Data.Villain}.");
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

    /// <summary>Opens the screen for where the run is now.</summary>
    public void GoToCurrentNode()
    {
        if (Run.IsOver) { ChangeScene(Screens.RunEnd); return; }
        if (Run.Current.IsStory) { ChangeScene(Screens.Story); return; }
        // Scenes can't take constructor arguments, so the fight setup is parked in FightLauncher for the
        // Combat screen to pick up in its _Ready, together with the method to call when the fight ends.
        FightLauncher.Prepare(Run.FightSetup(), OnFightFinished);
        ChangeScene(Screens.Combat);
    }

    /// <summary>The story result screen was closed: on to the next node.</summary>
    public void FinishStoryNode()
    {
        Run.Advance();
        GoToCurrentNode();
    }

    private void OnFightFinished(FightResult result)
    {
        Run.ApplyFightResult(result);
        Run.Advance();
        GoToCurrentNode();
    }

    // Frees the current screen's scene and loads the new one (at the end of this frame, not instantly).
    private void ChangeScene(string scene) => GetTree().ChangeSceneToFile(scene);
}
