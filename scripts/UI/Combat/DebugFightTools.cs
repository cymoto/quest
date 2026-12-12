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
        $"F2 switch hero   F4 can't die: {(_invulnerable ? "ON" : "off")}   F6 add idle heroes   F3 reload tuning";

    /// <summary>A fresh fight 1 with one hero of the given class, for testing without the campaign.</summary>
    public static FightSetup DefaultSetup(string classKey) => new()
    {
        FightKey = "fight1",
        Seed = $"debug-{Time.GetTicksMsec()}",
        Heroes = { HeroSetup.Fresh(1, classKey, Tuning.Data) },
    };

    public bool Handle(InputEvent e)
    {
        if (e.IsActionPressed("debug_switch_hero")) { SwitchHero(); return true; }
        if (e.IsActionPressed("debug_invulnerable")) { ToggleInvulnerable(); return true; }
        if (e.IsActionPressed("debug_add_idle")) { AddIdleHeroes(); return true; }
        return false;
    }

    private void SwitchHero()
    {
        var players = Sim.Heroes.Select(h => h.PlayerId).ToList();
        if (players.Count > 1)
        {
            int next = (players.IndexOf(_session.LocalPlayerId) + 1) % players.Count;
            _session.LocalPlayerId = players[next];
            Log.Info($"Debug: now playing {Sim.HeroOfPlayer(players[next]).DisplayName}.");
            return;
        }
        if (FightLauncher.HasCampaign) return;
        var current = Sim.Heroes.First().ClassKey;
        var nextClass = HeroClasses.All[(HeroClasses.All.ToList().IndexOf(current) + 1) % HeroClasses.All.Count];
        _screen.StartFight(DefaultSetup(nextClass));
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
