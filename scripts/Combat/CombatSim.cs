using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Enemies;
using Quest.Combat.Heroes;
using Quest.Combat.Units;
using Quest.Combat.Waves;
using Quest.Core;

namespace Quest.Combat;

/// <summary>Whether the fight is still going, won (every wave cleared) or lost (every hero down).</summary>
public enum FightOutcome { Ongoing, Won, Lost }

/// <summary>
/// The whole fight as plain C#: grid, heroes, enemies, shots and timed zones, advanced by Step(dt).
/// It draws nothing. Scenes read its state and its events, and send it inputs; the host runs it for everyone.
/// Split over several files by topic: heroes, enemies, projectiles.
/// </summary>
public sealed partial class CombatSim
{
    /// <summary>Longest time one internal step covers, so a slow frame can't skip squares.</summary>
    private const double MaxStep = 1.0 / 60;

    private readonly List<CombatEvent> _events = new();
    private int _nextId = 1;

    public CombatSim(FightSetup setup, TuningData tuning, EnemyRegistry registry = null)
    {
        Setup = setup;
        Tuning = tuning;
        Stats = new StatRules(tuning);
        Registry = registry ?? EnemyRegistry.CreateDefault(tuning);
        Rng = new SeededRandom(setup.Seed);
        Grid = new CombatGrid(tuning.Int("general.gridRows"), tuning.Int("general.gridCols"), Heroes, Enemies);
        foreach (var heroSetup in setup.Heroes) AddHero(heroSetup);
        Plan = FightPlan.Build(tuning, setup.FightKey, setup.Heroes.Count, setup.Changes);
        Waves = new WaveDirector(Plan, this, StartDelay());
        ApplyStartFlags();
    }

    public FightSetup Setup { get; }
    public TuningData Tuning { get; }
    public StatRules Stats { get; }
    public EnemyRegistry Registry { get; }
    public SeededRandom Rng { get; }
    public CombatGrid Grid { get; }
    public FightPlan Plan { get; }
    public WaveDirector Waves { get; }

    public List<HeroUnit> Heroes { get; } = new();
    public List<EnemyUnit> Enemies { get; } = new();
    public List<Projectile> Projectiles { get; } = new();
    public List<FireZone> Fires { get; } = new();

    public double Time { get; private set; }
    public FightOutcome Outcome { get; private set; } = FightOutcome.Ongoing;
    public bool IsOver => Outcome != FightOutcome.Ongoing;

    /// <summary>Seconds left of the fight-start slow.</summary>
    public double StartSlowLeft { get; private set; }

    public int NextId() => _nextId++;

    /// <summary>Players on other machines (set by the host's network session). Their prompts get a lag allowance.</summary>
    public System.Collections.Generic.HashSet<int> RemotePlayers { get; } = new();

    public bool IsRemotePlayer(int playerId) => RemotePlayers.Contains(playerId);

    public void Emit(CombatEvent e) => _events.Add(e);

    /// <summary>Events since the last call, oldest first.</summary>
    public List<CombatEvent> TakeEvents()
    {
        var taken = new List<CombatEvent>(_events);
        _events.Clear();
        return taken;
    }

    public void Step(double dt)
    {
        while (dt > 0 && !IsOver)
        {
            double step = Math.Min(dt, MaxStep);
            StepOnce(step);
            dt -= step;
        }
    }

    private void StepOnce(double dt)
    {
        Time += dt;
        StartSlowLeft = Math.Max(0, StartSlowLeft - dt);
        UpdateAuras(dt);
        UpdateHeroes(dt);
        Waves.Update(dt);
        UpdateEnemySpeeds();
        UpdateEnemies(dt);
        UpdateProjectiles(dt);
        UpdateFires(dt);
        UpdateHolyWaves(dt);
        UpdateTelegraphs(dt);
        RemoveDeadEnemies();
        CheckForEnd();
    }

    private void CheckForEnd()
    {
        if (Heroes.Count > 0 && Heroes.All(h => h.IsDown)) EndFight(FightOutcome.Lost);
        else if (Waves.AllWavesSpawned && !Enemies.Any(e => !e.IsDead)) EndFight(FightOutcome.Won);
    }

    private void EndFight(FightOutcome outcome)
    {
        Outcome = outcome;
        Emit(new CombatEvent(outcome == FightOutcome.Won ? CombatEventKind.FightWon : CombatEventKind.FightLost));
    }

    /// <summary>Debug: skip the remaining waves and defeat every enemy, so the fight is won on the next step.</summary>
    public void DebugWin()
    {
        Waves.SkipRemainingWaves();
        foreach (var enemy in Enemies.ToList()) DamageEnemy(enemy, enemy.Hp + enemy.Shield + 1, null);
    }

    public FightResult Result() => new()
    {
        Won = Outcome == FightOutcome.Won,
        Seconds = Time,
        WavesCleared = Waves.WavesCleared,
        Heroes = Heroes.Select(h => new HeroResult(h.PlayerId, h.ClassKey, h.Hp, h.IsDown,
            h.Totals.DamageDealt, h.Totals.HealingDone, h.Totals.TimesDowned, h.Totals.Parries)).ToList(),
    };

    // ---- fight-start flags (PLAN.md section 6.5) ----

    private double FightStartNum(string key) => Tuning.Num($"story.fightStart.{key}");

    private double StartDelay()
    {
        double delay = Tuning.Num("general.startPause");
        if (Setup.Changes.HasFlag("headstart")) delay += FightStartNum("headstartSeconds");
        return delay;
    }

    /// <summary>Enemies spawn on the last column, or closer when ambushed.</summary>
    public int SpawnColumn => Grid.LastCol - (Setup.Changes.HasFlag("ambush") ? (int)FightStartNum("ambushSquares") : 0);

    private void ApplyStartFlags()
    {
        if (Setup.Changes.HasFlag("shield"))
            foreach (var hero in Heroes) GiveShield(hero, FightStartNum("shieldAmount"), FightStartNum("shieldDuration"));
        if (Setup.Changes.HasFlag("slow")) StartSlowLeft = FightStartNum("slowDuration");
    }
}
