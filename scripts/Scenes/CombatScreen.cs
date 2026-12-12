using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Combat;
using Quest.Core;
using Quest.UI;
using Quest.UI.Combat;

namespace Quest.Scenes;

/// <summary>
/// The Combat screen: runs a fight session, draws its snapshot, reads the local player's keys and shows the
/// result. With no fight prepared (by the campaign or the menu's Quick fight) it starts fight 1 with one Paladin.
/// Debug keys: F2 switch hero, F4 heroes can't die, F6 add idle heroes (see DebugFightTools).
/// </summary>
public partial class CombatScreen : Node2D
{
    private ICombatSession _session;
    private GridView _grid;
    private CombatPresenter _presenter;
    private CombatHud _hud;
    private PromptView _prompt;
    private readonly CombatInput _input = new();
    private DebugFightTools _debug;
    private ResultPanel _resultPanel;

    public override void _Ready()
    {
        BuildScene();
        var setup = FightLauncher.Pending ?? DebugFightTools.DefaultSetup(HeroClasses.Paladin);
        StartFight(setup);
    }

    private void BuildScene()
    {
        var backdrop = new CanvasLayer { Layer = -1 };
        AddChild(backdrop);
        backdrop.AddChild(Ui.Backdrop());
        _grid = new GridView();
        AddChild(_grid);
        _presenter = new CombatPresenter();
        AddChild(_presenter);
        _prompt = new PromptView();
        AddChild(_prompt);
        var hudLayer = new CanvasLayer();
        AddChild(hudLayer);
        _hud = new CombatHud();
        hudLayer.AddChild(_hud);
        _presenter.Banner += _hud.ShowBanner;
    }

    /// <summary>Starts (or restarts) a fight run on this machine.</summary>
    public void StartFight(FightSetup setup)
    {
        var sim = new CombatSim(setup, Tuning.Data);
        var local = setup.Heroes.FirstOrDefault(h => h.PlayerControlled) ?? setup.Heroes.First();
        var session = new LocalCombatSession(sim, local.PlayerId);
        UseSession(session);
        _debug = new DebugFightTools(this, session);
    }

    /// <summary>Shows a session's fight from scratch (used on start and by clients in online play).</summary>
    public void UseSession(ICombatSession session)
    {
        _session = session;
        _resultPanel?.QueueFree();
        _resultPanel = null;
        _grid.Rows = Tuning.Data.Int("general.gridRows");
        _grid.Cols = Tuning.Data.Int("general.gridCols");
        _grid.SpawnCol = session is LocalCombatSession local ? local.Sim.SpawnColumn : _grid.Cols - 1;
        _grid.QueueRedraw();
    }

    public override void _Process(double delta)
    {
        if (_session == null) return;
        if (_session.Result == null) _input.Poll(_session, _prompt.IsUpFor(_session.LocalPlayerId));
        _session.Update(delta);
        _presenter.Play(_session.TakeEvents());
        _presenter.Apply(_session.Snapshot);
        _prompt.Show(_session.Snapshot, _presenter);
        _hud.DebugLine = _debug?.StatusLine ?? "";
        _hud.Show(_session.Snapshot, _session.LocalPlayerId);
        if (_session.Result != null && _resultPanel == null) ShowResult(_session.Result);
    }

    private void ShowResult(FightResult result)
    {
        Log.Info($"Fight {(result.Won ? "won" : "lost")} after {result.Seconds:0} s, waves cleared {result.WavesCleared}.");
        string hint = FightLauncher.HasCampaign ? "Enter: continue" : "Enter: fight again   Esc: menu";
        _resultPanel = ResultPanel.Make(result, hint);
        var layer = new CanvasLayer { Layer = 5 };
        AddChild(layer);
        layer.AddChild(_resultPanel);
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_debug != null && _debug.Handle(e)) { GetViewport().SetInputAsHandled(); return; }
        if (_session?.Result == null) return;
        if (e.IsActionPressed("ui_accept")) Continue();
        else if (e.IsActionPressed("ui_cancel") && !FightLauncher.HasCampaign) GoToMenu();
    }

    private void Continue()
    {
        if (FightLauncher.HasCampaign) FightLauncher.Finish(_session.Result);
        else GetTree().ReloadCurrentScene();
    }

    private void GoToMenu()
    {
        var menu = ResourceLoader.Exists(Screens.MainMenu) ? Screens.MainMenu : Screens.Gallery;
        GetTree().ChangeSceneToFile(menu);
    }
}
