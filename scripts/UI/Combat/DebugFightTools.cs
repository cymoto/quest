using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Combat;
using Quest.Core;
using Quest.Scenes;

namespace Quest.UI.Combat;

/// <summary>
/// Debug keys for a fight run on this machine.
/// F2: play the next hero on the grid, or restart as the next class when alone.
/// F4: heroes can't die. F6: add the missing classes as idle heroes (no prompts, no input).
/// F7: win the fight now (to skip ahead through a run).
/// A plain C# class, not a node: the Combat screen forwards key events to Handle.
/// </summary>
public sealed class DebugFightTools
{
    private readonly CombatScreen _screen;
    private readonly LocalCombatSession _session;
    private bool _invulnerable;

    public DebugFightTools(CombatScreen screen, LocalCombatSession session)
    {
        _screen = screen;
        _session = session;
    }

    private CombatSim Sim => _session.Sim;

    public string StatusLine =>
        $"F2 switch hero   F4 can't die: {(_invulnerable ? "ON" : "off")}   F6 add idle heroes   F7 win   F3 reload tuning";

    /// <summary>A fresh fight 1 with one hero of the given class, for testing without the campaign.</summary>
    public static FightSetup DefaultSetup(string classKey) => new()
    {
        FightKey = "fight1",
        // Time.GetTicksMsec is milliseconds since the game started, so each debug fight gets a different seed.
        Seed = $"debug-{Time.GetTicksMsec()}",
        Heroes = { HeroSetup.Fresh(1, classKey, Tuning.Data) },
    };

    /// <summary>
    /// The main menu's Quick fight: all four heroes against the "test" fight from tuning.json (or another fight,
    /// such as "mixedTest"). You play the Paladin; the others stand idle (there are no bots) until you switch
    /// to them with F2.
    /// </summary>
    public static FightSetup QuickSetup(string fightKey = "test")
    {
        // A test boss is labelled with its fight's title ("The Mountain King"); in a run it has the villain's name.
        var setup = new FightSetup { FightKey = fightKey, Seed = $"quick-{Time.GetTicksMsec()}", BossName = Hud.HudText.FightTitle(fightKey) };
        int player = 1;
        foreach (var classKey in HeroClasses.All)
        {
            var hero = HeroSetup.Fresh(player++, classKey, Tuning.Data);
            hero.PlayerControlled = classKey == HeroClasses.Paladin;
            setup.Heroes.Add(hero);
        }
        return setup;
    }

    /// <summary>True when the event was one of our debug actions (then the screen marks it as handled).</summary>
    // Each debug key is an input action (debug_switch_hero is F2 and so on), set in project.godot's Input Map.
    // IsActionPressed is true only on the event where that key went down, not while it's held or released.
    public bool Handle(InputEvent e)
    {
        if (e.IsActionPressed("debug_switch_hero")) { SwitchHero(); return true; }
        if (e.IsActionPressed("debug_invulnerable")) { ToggleInvulnerable(); return true; }
        if (e.IsActionPressed("debug_add_idle")) { AddIdleHeroes(); return true; }
        if (e.IsActionPressed("debug_win_fight")) { Sim.DebugWin(); return true; }
        return false;
    }

    private void SwitchHero()
    {
        var players = Sim.Heroes.Select(h => h.PlayerId).ToList();
        if (players.Count > 1)
        {
            int next = (players.IndexOf(_session.LocalPlayerId) + 1) % players.Count;
            ControlPlayer(players[next]);
            return;
        }
        if (FightLauncher.HasCampaign) return;
        var current = Sim.Heroes.First().ClassKey;
        var nextClass = HeroClasses.All[(HeroClasses.All.ToList().IndexOf(current) + 1) % HeroClasses.All.Count];
        _screen.StartFight(DefaultSetup(nextClass));
    }

    /// <summary>Only the hero you play gets arrow prompts; the others go idle.</summary>
    private void ControlPlayer(int playerId)
    {
        _session.LocalPlayerId = playerId;
        foreach (var hero in Sim.Heroes) hero.PlayerControlled = hero.PlayerId == playerId;
        Log.Info($"Debug: now playing {Sim.HeroOfPlayer(playerId).DisplayName}.");
    }

    private void ToggleInvulnerable()
    {
        _invulnerable = !_invulnerable;
        foreach (var hero in Sim.Heroes) hero.Invulnerable = _invulnerable;
    }

    private void AddIdleHeroes()
    {
        int nextPlayer = Sim.Heroes.Max(h => h.PlayerId) + 1;
        foreach (var classKey in HeroClasses.All.Where(c => Sim.Heroes.All(h => h.ClassKey != c)))
        {
            var setup = HeroSetup.Fresh(nextPlayer++, classKey, Tuning.Data);
            setup.PlayerControlled = false;
            var hero = Sim.AddHero(setup);
            hero.Invulnerable = _invulnerable;
        }
    }
}
