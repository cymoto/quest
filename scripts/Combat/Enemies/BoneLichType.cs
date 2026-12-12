using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>
/// The bone lich (PLAN.md section 6.8). She never walks and has no melee. She arrives with soul crystals and can't
/// be hurt while any crystal lives. Every lanceEvery seconds a frost lance warns a hero's whole row, then hits and
/// slows everyone in it; every raiseEvery seconds she raises skeletons. Phase 2 starts when the last crystal breaks:
/// she teleports between rows, and at half HP a couple of crystals grow back, once.
/// </summary>
public sealed class BoneLichType : BigBossType
{
    public const string TypeId = "bone_lich";
    private const string LanceTimer = "lance";
    private const string RaiseTimer = "raise";
    private const string TeleportTimer = "teleport";
    private const string Regrown = "regrown";

    public BoneLichType(TuningData tuning) : base(TypeId, tuning) { }

    /// <summary>She holds her square; the holy wave can't move her off it either.</summary>
    protected override void Step(EnemyUnit enemy, CombatSim sim) { }

    public override bool CanBeCarried(EnemyUnit enemy) => false;

    // ---- crystals ----

    public override void OnSpawn(EnemyUnit enemy, CombatSim sim) =>
        GrowCrystals(sim, sim.Tuning.Ints($"enemies.{Id}.crystalColumns").Take((int)Num(sim, "crystals")));

    /// <summary>One crystal on each column, each in a different random row.</summary>
    private static void GrowCrystals(CombatSim sim, IEnumerable<int> columns)
    {
        var crystal = sim.Registry.Get(SoulCrystalType.TypeId);
        var rows = sim.Rng.Shuffled(Enumerable.Range(0, sim.Grid.Rows));
        int i = 0;
        foreach (int col in columns) sim.SpawnEnemyAt(crystal, new GridPos(rows[i++ % rows.Count], col));
    }

    private static bool AnyCrystalAlive(CombatSim sim) => sim.LivingCount(SoulCrystalType.TypeId) > 0;

    /// <summary>While a crystal lives every hit does nothing and shows "immune".</summary>
    public override double DamageTaken(EnemyUnit enemy, double damage, DamageKind kind, CombatSim sim)
    {
        if (!AnyCrystalAlive(sim)) return damage;
        sim.Emit(new CombatEvent(CombatEventKind.EnemyImmune, enemy.Id, Pos: enemy.Pos, Text: "immune"));
        return 0;
    }

    // ---- attacks ----

    protected override bool ShouldEnterPhase2(EnemyUnit enemy, CombatSim sim) => !AnyCrystalAlive(sim);

    /// <summary>The crystals grow back even in the middle of a cast.</summary>
    protected override void UpdateAlwaysTimers(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        if (ShouldRegrow(enemy, sim)) RegrowCrystals(enemy, sim);
    }

    protected override void UpdateAttacks(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        if (Every(enemy, LanceTimer, localDt, Num(sim, "lanceEvery"))) { FrostLance(enemy, sim); return; }
        if (Every(enemy, RaiseTimer, localDt, Num(sim, "raiseEvery"))) CallIn(sim, sim.Tuning.Str($"enemies.{Id}.raiseType"), (int)Num(sim, "raiseCount"));
        if (InPhase2(enemy) && Every(enemy, TeleportTimer, localDt, Num(sim, "teleportEvery"))) Teleport(enemy, sim);
    }

    /// <summary>
    /// Warns the row of a random standing hero (or the given row), then fires the frost beam along it: every hero in
    /// it takes lanceDmg and is slowed. The slow doesn't stack with an ice wizard's. Not parryable.
    /// </summary>
    public void FrostLance(EnemyUnit enemy, CombatSim sim, int? row = null)
    {
        int? target = row ?? RandomStandingHeroes(sim, 1).Select(h => (int?)h.Pos.Row).FirstOrDefault();
        if (target == null) return;
        double warn = Num(sim, "lanceWarn");
        BeginAction(enemy, "cast", warn);
        var squares = Enumerable.Range(0, sim.Grid.Cols).Select(c => new GridPos(target.Value, c));
        Warn(enemy, sim, squares, warn, "frost", (s, hit) => LandFrostLance(enemy, s, target.Value));
    }

    private void LandFrostLance(EnemyUnit enemy, CombatSim sim, int row)
    {
        sim.Emit(new CombatEvent(CombatEventKind.FrostBeam, enemy.Id, Pos: new GridPos(row, enemy.Pos.Col)));
        foreach (var hero in sim.Heroes.Where(h => h.IsStanding && h.Pos.Row == row).ToList())
        {
            sim.DamageHero(hero, Num(sim, "lanceDmg"), enemy.Id);
            hero.ApplyTimedSlow(Num(sim, "lanceSlowMult"), Num(sim, "lanceSlowTime"));
        }
    }

    /// <summary>Moves to another row of her column that has no hero in it.</summary>
    private void Teleport(EnemyUnit enemy, CombatSim sim)
    {
        var rows = sim.Grid.RowsWithNoHeroAt(enemy.Pos.Col).Where(r => r != enemy.Pos.Row).ToList();
        if (rows.Count == 0) return;
        BeginAction(enemy, "teleport", Num(sim, "teleportTime"));
        sim.MoveEnemy(enemy, new GridPos(sim.Rng.Pick(rows), enemy.Pos.Col));
    }

    private bool ShouldRegrow(EnemyUnit enemy, CombatSim sim) =>
        InPhase2(enemy) && enemy.Timer(Regrown) == 0 && enemy.Hp <= enemy.MaxHp * Num(sim, "regrowAt");

    private void RegrowCrystals(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[Regrown] = 1;
        BeginAction(enemy, "cast", Num(sim, "roarTime"));
        GrowCrystals(sim, sim.Tuning.Ints($"enemies.{Id}.regrowColumns").Take((int)Num(sim, "regrowCount")));
    }
}

/// <summary>The lich's soul crystal: never moves or attacks, and stays put when a holy wave passes.</summary>
public sealed class SoulCrystalType : MeleeType
{
    public const string TypeId = "soul_crystal";

    public SoulCrystalType() : base(TypeId, "soul_crystal") { }

    public override bool CanBeCarried(EnemyUnit enemy) => false;

    public override void Act(EnemyUnit enemy, CombatSim sim) { }
}
