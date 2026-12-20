using System;
using System.Linq;
using Godot;
using Quest.Core;
using Quest.Scenes;

namespace Quest.Autoload;

/// <summary>
/// Debug autoload that plays a whole run by itself, to check every screen connects. It does nothing unless
/// Godot is started with one of these after "--":
///   --smoke-run              solo: menu, class pick, every story event (votes A), every fight (won with F7),
///                            every shop (buys what it can), Run End
///   --smoke-host N           host a game, wait for N players in all, then play the run as host
///   --smoke-join             join 127.0.0.1 and play along (votes B, answers nothing in fights)
///   --smoke-quit-in-fight    with --smoke-join: close the game in the first fight (tests a player leaving)
/// For example: godot --headless --path . -- --smoke-host 2   and in another terminal   ... -- --smoke-join
///
/// Why an autoload: an autoload is a node Godot creates once at startup and keeps alive across scene changes
/// (scenes come and go; autoloads stay). That lets this driver watch every screen of the run.
/// It mostly sends real key presses (Input.ParseInputEvent), so it walks the same path a player's keys would.
/// </summary>
public partial class SmokeRun : Node
{
    // Which part this copy of the game plays in the smoke test, read from the command line in _Ready.
    private enum Role { Off, Solo, Host, Client }

    private const double StepSeconds = 0.3;
    private const double GiveUpSeconds = 200;
    private const double HostLingerSeconds = 3;

    private Role _role;
    private int _playersWanted = 1;
    private bool _quitInFight;
    private double _timer;
    private double _elapsed;
    private int _actions;
    private double _atEnd;

    private static GameSession Session => GameSession.Instance;
    private static RunState State => RunState.Instance;

    public override void _Ready()
    {
        // GetCmdlineUserArgs returns only what comes after "--" on Godot's command line, the part meant for the game.
        var args = OS.GetCmdlineUserArgs();
        _role = args.Contains("--smoke-run") ? Role.Solo : args.Contains("--smoke-host") ? Role.Host
              : args.Contains("--smoke-join") ? Role.Client : Role.Off;
        int host = Array.IndexOf(args, "--smoke-host");
        if (host >= 0 && host + 1 < args.Length) _playersWanted = int.Parse(args[host + 1]);
        _quitInFight = args.Contains("--smoke-quit-in-fight");
        if (_role != Role.Off) Log.Info($"SMOKE: starting as {_role}");
    }

    // _Process(delta) runs every frame; we only act every StepSeconds so each screen has time to build.
    public override void _Process(double delta)
    {
        if (_role == Role.Off) return;
        _elapsed += delta;
        _timer += delta;
        if (_elapsed > GiveUpSeconds) Finish($"SMOKE FAILED ({_role}): stuck on {GetTree().CurrentScene?.Name}");
        if (_timer < StepSeconds) return;
        _timer = 0;
        // GetTree() is the SceneTree, Godot's object that runs the game loop; CurrentScene is the screen showing now.
        Step(GetTree().CurrentScene);
    }

    private void Step(Node screen)
    {
        switch (screen)
        {
            case MainMenu: StartFromMenu(); break;
            case LobbyScreen: if (_role != Role.Client && Session.Lobby.Players.Count >= _playersWanted) Session.OpenForEveryone(Screens.ClassSelect); break;
            case ClassSelectScreen: PickAndStart(); break;
            case StoryScreen: Vote(); break;
            case CombatScreen: Fight(); break;
            case ShopScreen: Shop(); break;
            case RunEndScreen: AtRunEnd(); break;
        }
    }

    private void StartFromMenu()
    {
        if (_actions++ > 0 && _role == Role.Client) { Finish($"SMOKE ({_role}): back at the menu"); return; }
        switch (_role)
        {
            case Role.Solo: Session.StartSolo(); GetTree().ChangeSceneToFile(Screens.Lobby); break;
            case Role.Host: Session.HostGame(); GetTree().ChangeSceneToFile(Screens.Lobby); break;
            case Role.Client: Session.JoinGame("127.0.0.1"); break;
        }
    }

    /// <summary>Picks the first free class and locks in; the host starts once everyone has locked.</summary>
    private void PickAndStart()
    {
        if (_role == Role.Solo && Session.Lobby.Players.Count == 0) return;
        var me = Session.LocalPlayer;
        if (me == null) return;
        if (me.ClassKey == null) Session.Pick(HeroClasses.All.First(c => Session.Lobby.HolderOf(c) == null));
        else if (!me.Locked) Session.LockIn();
        else if (Session.IsHost && Session.Lobby.EveryoneLocked) State.StartRun(Session.Lobby, "smoke");
    }

    /// <summary>The host votes A and continues; clients vote B.</summary>
    private void Vote()
    {
        if (State.Resolution == null) PressKey(_role == Role.Client ? Key.Key2 : Key.Key1);
        else if (Session.IsHost) PressKey(Key.Enter);
    }

    /// <summary>The host wins each fight with F7 and presses Enter on the result. A client just watches (or quits).</summary>
    private void Fight()
    {
        if (_quitInFight) { Finish($"SMOKE ({_role}): quitting mid-fight on purpose"); return; }
        if (!Session.IsHost) return;
        PressKey(_actions++ % 2 == 0 ? Key.F7 : Key.Enter);
    }

    /// <summary>Buys whatever the local hero can afford, one item a step (to exercise the shop), then leaves.</summary>
    private void Shop()
    {
        var me = State.Run.Data.Member(Session.LocalPlayerId);
        if (State.Shop == null || me == null || State.Shop.IsDone(me.PlayerId)) return;
        var shop = State.Run.Shop;
        var item = shop.ItemsFor(me.ClassKey).FirstOrDefault(i => shop.Offer(me, i.Id) is { CanBuy: true, Price: > 0 });
        if (item != null) State.Buy(item.Id);
        else State.LeaveShop();
    }

    /// <summary>Clients report right away; the host waits a moment so clients reach Run End before it closes.</summary>
    private void AtRunEnd()
    {
        var run = State.Run;
        string summary = $"SMOKE OK ({_role}): reached Run End ({run.Outcome}) after {_elapsed:0} s, " +
                         $"{run.VoteLog.Count} votes, {run.Fights.Count} fights, party {Digest(run.Data)}";
        if (_role != Role.Host) { Finish(summary); return; }
        _atEnd += StepSeconds;
        if (_atEnd >= HostLingerSeconds) Finish(summary);
    }

    /// <summary>Each hero's HP, stats, gold and weapon, so the logs of different machines can be compared.</summary>
    private static string Digest(RunData data) =>
        string.Join(" ", data.Party.Select(m => $"{m.ClassKey}:{m.Hp:0}/{m.MaxHp:0}:" +
                                                string.Join(".", StatBlock.Names.Select(n => m.Stats[n])) +
                                                $":{m.Gold}g:{m.Loadout.Weapon}"));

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
        _role = Role.Off;
        // Quit closes the game at the end of this frame, so the smoke test ends with the log line above.
        GetTree().Quit();
    }
}
