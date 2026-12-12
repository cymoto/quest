using Godot;
using Quest.Core;
using Quest.Scenes;

namespace Quest.Autoload;

/// <summary>
/// Debug autoload that plays a whole solo run by itself, to check every screen connects:
/// main menu, class pick, each story event (votes A, then Continue), each fight (won with the F7 debug key),
/// and the Run End screen. It does nothing unless Godot is started with "-- --smoke-run", e.g.
///   godot --headless --path . -- --smoke-run
///
/// Why an autoload: an autoload is a node Godot creates once at startup and keeps alive across scene changes
/// (scenes come and go; autoloads stay). That lets this driver watch every screen of the run.
/// It sends real input events (Input.ParseInputEvent) so it walks the same path a player's keys would.
/// </summary>
public partial class SmokeRun : Node
{
    private const double StepSeconds = 0.3;
    private const double GiveUpSeconds = 180;
    private double _timer;
    private double _elapsed;
    private bool _active;
    private int _actions;

    public override void _Ready()
    {
        _active = System.Array.IndexOf(OS.GetCmdlineUserArgs(), "--smoke-run") >= 0;
        if (_active) Log.Info("SMOKE: starting a solo run");
    }

    // _Process(delta) runs every frame; we only act every StepSeconds so each screen has time to build.
    public override void _Process(double delta)
    {
        if (!_active) return;
        _elapsed += delta;
        _timer += delta;
        if (_elapsed > GiveUpSeconds) Finish($"SMOKE FAILED: stuck on {GetTree().CurrentScene?.Name}");
        if (_timer < StepSeconds) return;
        _timer = 0;
        Step(GetTree().CurrentScene);
    }

    private void Step(Node screen)
    {
        switch (screen)
        {
            case MainMenu: StartSoloRun(); break;
            case StoryScreen: PressKey(_actions++ % 2 == 0 ? Key.Key1 : Key.Enter); break;
            case CombatScreen: if (_actions++ % 2 == 0) PressKey(Key.F7); else PressKey(Key.Enter); break;
            case RunEndScreen: Finish($"SMOKE OK: reached Run End ({RunState.Instance.Run.Outcome}) after {_elapsed:0} s, " +
                                      $"{RunState.Instance.Run.VoteLog.Count} votes, {RunState.Instance.Run.Fights.Count} fights"); break;
        }
    }

    private static void StartSoloRun()
    {
        var session = GameSession.Instance;
        session.StartSolo();
        session.Lobby.TryPick(session.LocalPlayerId, HeroClasses.Elf);
        session.Lobby.TryLock(session.LocalPlayerId);
        RunState.Instance.StartRun(session.Lobby, "smoke");
    }

    /// <summary>
    /// Sends a key press as if the player pressed it. A key event (not an InputEventAction) is needed so a
    /// focused button reacts to Enter. The release follows so the next press counts as new.
    /// </summary>
    private static void PressKey(Key key)
    {
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = true });
        Input.ParseInputEvent(new InputEventKey { Keycode = key, PhysicalKeycode = key, Pressed = false });
    }

    private void Finish(string message)
    {
        Log.Info(message);
        GetTree().Quit();
    }
}
