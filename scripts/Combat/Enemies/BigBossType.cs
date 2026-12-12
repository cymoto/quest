using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>
/// What the M6.7 bosses share (PLAN.md section 6.4): drawn big but one square for the rules, numbers from
/// "enemies.&lt;id&gt;", warned attacks on timers, a busy pose while winding up (no stepping meanwhile), and a
/// phase change with a roar the first time phase 2 starts. Each boss fills in its step and its attack timers.
/// </summary>
public abstract class BigBossType : EnemyType
{
    private const string PhaseTimer = "phase";
    private readonly double _drawScale;

    protected BigBossType(string id, TuningData tuning) : base(id, id) => _drawScale = tuning.Num($"enemies.{id}.drawScale");

    public override double DrawScale => _drawScale;

    public override EnemyStats Stats(CombatSim sim) => EnemyStats.FromTuning(sim.Tuning, Id);

    protected double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{Id}.{key}");

    // ---- phases ----

    /// <summary>1, or 2 once the boss has changed phase. Every other enemy is always phase 1.</summary>
    public static int PhaseOf(EnemyUnit enemy) => enemy.Timer(PhaseTimer) >= 2 ? 2 : 1;

    protected static bool InPhase2(EnemyUnit enemy) => PhaseOf(enemy) == 2;

    /// <summary>When phase 2 starts: by default the first time its HP drops to phase2At of max HP.</summary>
    protected virtual bool ShouldEnterPhase2(EnemyUnit enemy, CombatSim sim) => enemy.Hp <= enemy.MaxHp * Num(sim, "phase2At");

    /// <summary>What else happens when phase 2 starts (calling in help).</summary>
    protected virtual void OnPhase2(EnemyUnit enemy, CombatSim sim) { }

    private void EnterPhase2(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[PhaseTimer] = 2;
        BeginAction(enemy, "roar", Num(sim, "roarTime"));
        sim.Emit(new CombatEvent(CombatEventKind.BossPhaseChanged, enemy.Id, Amount: 2, Pos: enemy.Pos));
        sim.Emit(new CombatEvent(CombatEventKind.ScreenShake, enemy.Id, Amount: 1, Pos: enemy.Pos));
        OnPhase2(enemy, sim);
    }

    // ---- the frame and the step ----

    public override void Update(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        enemy.ActionLeft = Math.Max(0, enemy.ActionLeft - localDt);
        UpdateAlwaysTimers(enemy, localDt, sim);
        if (!InPhase2(enemy) && ShouldEnterPhase2(enemy, sim)) EnterPhase2(enemy, sim);
        if (enemy.IsBusy) return;
        UpdateAttacks(enemy, localDt, sim);
    }

    /// <summary>Timers that run even while it is busy (the Grave Admiral's fade).</summary>
    protected virtual void UpdateAlwaysTimers(EnemyUnit enemy, double localDt, CombatSim sim) { }

    /// <summary>Counts down its attack timers and starts the attacks that are due. Not called while it is busy.</summary>
    protected abstract void UpdateAttacks(EnemyUnit enemy, double localDt, CombatSim sim);

    public override void Act(EnemyUnit enemy, CombatSim sim)
    {
        if (!enemy.IsBusy) Step(enemy, sim);
    }

    /// <summary>Its step when it isn't busy (walk and strike, or nothing for the lich).</summary>
    protected abstract void Step(EnemyUnit enemy, CombatSim sim);

    public override string Pose(EnemyUnit enemy) => enemy.IsBusy ? enemy.ActionPose : null;

    // ---- helpers for the bosses ----

    /// <summary>Shows 'pose' for 'seconds'; it doesn't step or start another attack until then.</summary>
    protected static void BeginAction(EnemyUnit enemy, string pose, double seconds)
    {
        enemy.ActionPose = pose;
        enemy.ActionLeft = seconds;
    }

    /// <summary>
    /// Counts a repeating timer down. Returns true (and starts it again) when it runs out. The first time it starts
    /// full, so a boss doesn't use every attack the moment it arrives.
    /// </summary>
    protected static bool Every(EnemyUnit enemy, string timer, double localDt, double seconds)
    {
        if (!enemy.Timers.ContainsKey(timer)) enemy.Timers[timer] = seconds;
        enemy.Timers[timer] -= localDt;
        if (enemy.Timers[timer] > 0) return false;
        enemy.Timers[timer] = seconds;
        return true;
    }

    /// <summary>Marks squares, then runs 'land' after the warning, unless the boss has died meanwhile.</summary>
    protected static void Warn(EnemyUnit enemy, CombatSim sim, IEnumerable<GridPos> squares, double seconds, string kind,
        Action<CombatSim, List<GridPos>> land)
    {
        sim.Mark(squares, seconds, kind, (s, telegraph) =>
        {
            if (!enemy.IsDead) land(s, telegraph.Squares);
        });
    }

    /// <summary>Calls in enemies of a type at the last column, in rows with no hero there.</summary>
    protected static void CallIn(CombatSim sim, string typeId, int count)
    {
        var type = sim.Registry.Get(typeId);
        for (int i = 0; i < count; i++)
        {
            var rows = sim.Grid.RowsWithNoHeroAt(sim.Grid.LastCol);
            if (rows.Count == 0) return;
            sim.SpawnEnemyAt(type, new GridPos(sim.Rng.Pick(rows), sim.Grid.LastCol));
        }
    }

    /// <summary>Up to 'count' different standing heroes, picked at random.</summary>
    protected static List<HeroUnit> RandomStandingHeroes(CombatSim sim, int count) =>
        sim.Rng.Shuffled(sim.Heroes.Where(h => h.IsStanding)).Take(count).ToList();
}
