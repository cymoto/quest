using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Combat;
using Quest.Combat.Net;
using Quest.Net;
using Quest.Core;
using Quest.UI;
using Quest.UI.Combat;
using Quest.UI.Combat.Effects;
using Quest.UI.Combat.Hud;

namespace Quest.Scenes;

/// <summary>
/// The Combat screen: runs a fight session, draws its snapshot, reads the local player's keys and shows the
/// result. With no fight prepared (by the campaign or the menu's Quick fight) it starts fight 1 with one Paladin.
/// Debug keys: F2 switch hero, F4 heroes can't die, F6 add idle heroes, F7 win (see DebugFightTools).
///
/// How the screen is split: the fight rules run in plain C# (CombatSim, behind an ICombatSession). Every frame
/// this screen (1) sends the player's input to the session, (2) advances the session by delta time, then
/// (3) hands the session's events and snapshot to the view nodes, which only draw. Keeping drawing separate
/// from rules is what lets a client draw a fight that runs on the host's machine.
///
/// Node2D is the base type for things placed in the 2D world by position (sprites, the grid); Control nodes
/// (the HUD) are for UI. Both are nodes, the building blocks of every Godot scene.
/// </summary>
public partial class CombatScreen : Node2D
{
    private ICombatSession _session;
    private GridView _grid;
    private FightBackdrop _ground;
    private CombatPresenter _presenter;
    private CombatHud _hud;
    private PromptView _prompt;
    private readonly CombatInput _input = new();
    private DebugFightTools _debug;
    private ResultPanel _resultPanel;

    public override void _Ready()
    {
        BuildScene();
        if (FightLauncher.IsRemote) WatchHostsFight();
        else StartFight(FightLauncher.Pending ?? DebugFightTools.DefaultSetup(HeroClasses.Paladin));
        RunState.Instance.PlayerRemoved += OnPlayerRemoved;
    }

    // _ExitTree runs when this screen is freed: drop our network handlers and autoload subscriptions,
    // since NetSession and RunState live on after the screen is gone.
    public override void _ExitTree()
    {
        CombatLink.Unlink(Hub);
        RunState.Instance.PlayerRemoved -= OnPlayerRemoved;
    }

    private static NetHub Hub => NetSession.Instance.Hub;

    private void BuildScene()
    {
        // A CanvasLayer is a separate drawing layer: -1 draws behind everything, higher numbers on top.
        // The HUD gets its own layer so it never sits under units or shots.
        var backdrop = this.Attach(new CanvasLayer { Layer = -1 });
        backdrop.AddChild(Ui.Backdrop());
        // The ground picture sits on the same back layer, above the plain colour; it is chosen per fight.
        _ground = backdrop.Attach(new FightBackdrop());
        // Attach (our helper) is AddChild that also returns the node. AddChild puts a node into the scene tree
        // under this one. Only nodes in the tree are drawn and get _Process calls. Children draw after (on top of)
        // their parent and earlier siblings.
        _grid = this.Attach(new GridView());
        _presenter = this.Attach(new CombatPresenter());
        _prompt = this.Attach(new PromptView());
        _hud = this.Attach(new CanvasLayer()).Attach(new CombatHud());
        // A plain C# event: when the presenter raises Banner (wave started, boss), the HUD shows it.
        _presenter.Banner += _hud.ShowBanner;
        // Shakes move this whole screen node (grid, units, effects). The backdrop and the HUD sit on
        // CanvasLayers, which ignore their parent's position, so they stay still.
        _presenter.Shake += this.Attach(ScreenShake.For(this)).Shake;
    }

    /// <summary>
    /// Starts (or restarts) a fight run on this machine. Hosting online, the fight is wrapped in a
    /// HostedCombatSession that shares it with the clients and takes their commands (CombatLink).
    /// </summary>
    public void StartFight(FightSetup setup)
    {
        var sim = new CombatSim(setup, Tuning.Data);
        var local = setup.Heroes.FirstOrDefault(h => h.PlayerId == Hub.MyId)
                    ?? setup.Heroes.FirstOrDefault(h => h.PlayerControlled) ?? setup.Heroes.First();
        var session = new LocalCombatSession(sim, local.PlayerId);
        _hud.FightTitle = HudText.FightTitle(setup.FightKey);
        _ground.Show(setup.Scenery);
        UseSession(Hub.IsOnline ? CombatLink.Host(Hub, session) : session);
        _debug = new DebugFightTools(this, session);
    }

    /// <summary>Client: draw the host's fight from the snapshots and events it sends; send our commands to it.</summary>
    private void WatchHostsFight() => UseSession(CombatLink.Watch(Hub));

    /// <summary>A player left mid-fight: on the host their hero leaves the grid; clients see it in the next snapshot.</summary>
    private void OnPlayerRemoved(int playerId)
    {
        if (_session is HostedCombatSession hosted) hosted.RemovePlayer(playerId);
    }

    /// <summary>Shows a session's fight from scratch (used on start and by clients in online play).</summary>
    public void UseSession(ICombatSession session)
    {
        _session = session;
        // QueueFree deletes a node (and its children) safely at the end of the frame.
        _resultPanel?.QueueFree();
        _resultPanel = null;
        int cols = Tuning.Data.Int("general.gridCols");
        int spawnCol = session switch
        {
            LocalCombatSession local => local.Sim.SpawnColumn,
            HostedCombatSession hosted => hosted.Sim.SpawnColumn,
            _ => cols - 1,
        };
        _grid.Show(Tuning.Data.Int("general.gridRows"), cols, spawnCol);
    }

    // _Process runs once per frame. delta is the time in seconds since the previous frame (about 0.016 at
    // 60 frames per second, more on a slow machine). Moving the fight on by delta, not by "one step per frame",
    // keeps the game the same speed on every machine.
    public override void _Process(double delta)
    {
        if (_session == null) return;
        if (_session.Result == null) _input.Poll(_session, _prompt.IsUpFor(_session.LocalPlayerId));
        _session.Update(delta);
        _presenter.Play(_session.TakeEvents());
        ApplySnapshotIfNew();
        _prompt.Show(_session.Snapshot, _presenter);
        _hud.DebugLine = _debug?.StatusLine ?? "";
        _hud.Show(_session.Snapshot, _session.LocalPlayerId);
        if (_session.Result != null && _resultPanel == null) ShowResult(_session.Result);
    }

    /// <summary>
    /// Views only take a snapshot when it's a new one: offline that is every frame, for a client only when
    /// the host's next one arrives, so in-between motion (gliding, flying shots) isn't reset each frame.
    /// </summary>
    private void ApplySnapshotIfNew()
    {
        if (ReferenceEquals(_session.Snapshot, _lastApplied)) return;
        _lastApplied = _session.Snapshot;
        _presenter.Apply(_lastApplied);
    }

    // The snapshot object last given to the views; a new object means the session has a new snapshot.
    private CombatSnapshot _lastApplied;

    private void ShowResult(FightResult result)
    {
        Log.Info($"Fight {(result.Won ? "won" : "lost")} after {result.Seconds:0} s, waves cleared {result.WavesCleared}.");
        string hint = FightLauncher.IsRemote ? "Waiting for the host to continue..."
                    : FightLauncher.HasCampaign ? "Enter: continue" : "Enter: fight again   Esc: menu";
        _resultPanel = ResultPanel.Make(result, hint);
        // Layer 5 is above the HUD's layer (1, the default), so the result panel covers everything.
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        layer.AddChild(_resultPanel);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        // SetInputAsHandled tells the viewport (the window's root, which hands input out) that this key is used up,
        // so no other node's _UnhandledInput sees it too.
        if (_debug != null && _debug.Handle(e)) { GetViewport().SetInputAsHandled(); return; }
        if (_session?.Result == null) return;
        if (e.IsActionPressed("ui_accept")) Continue();
        else if (e.IsActionPressed("ui_cancel") && !FightLauncher.HasCampaign) GoToMenu();
    }

    private void Continue()
    {
        if (FightLauncher.IsRemote) return; // the host continues for everyone
        if (FightLauncher.HasCampaign) FightLauncher.Finish(_session.Result);
        // Reloading the scene throws this screen away and builds it again from scratch: a clean restart.
        else GetTree().ReloadCurrentScene();
    }

    private void GoToMenu()
    {
        // ResourceLoader.Exists asks whether a project file (here a scene) is there, without logging an error if not.
        var menu = ResourceLoader.Exists(Screens.MainMenu) ? Screens.MainMenu : Screens.Gallery;
        GetTree().ChangeSceneToFile(menu);
    }
}
