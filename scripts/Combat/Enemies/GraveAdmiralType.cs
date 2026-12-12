using System.Linq;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>
/// The Grave Admiral (PLAN.md section 6.9). Walks in with the melee step but holds at holdColumn, striking at reach 1
/// (parryable). Every hookEvery seconds he winds up and throws his anchor along the row of the hero furthest back:
/// it drags the first hero it hits toward him and cancels a charge, unless parried. Every broadsideEvery seconds he
/// marks two columns for cannon fire, then fades for a moment so only holy damage hits him. Phase 2 at half HP: the
/// tide pushes every hero a square left, and he calls in powder kegs and wraiths.
/// </summary>
public sealed class GraveAdmiralType : BigBossType
{
    public const string TypeId = "grave_admiral";
    private const string HookTimer = "hook";
    private const string BroadsideTimer = "broadside";
    private const string TideTimer = "tide";
    private const string AddTimer = "add";
    private const string FadedLeft = "fadedLeft";

    public GraveAdmiralType(TuningData tuning) : base(TypeId, tuning) { }

    protected override void Step(EnemyUnit enemy, CombatSim sim) =>
        EnemyMoves.MeleeStep(enemy, sim, holdColumn: (int)Num(sim, "holdColumn"));

    protected override void UpdateAlwaysTimers(EnemyUnit enemy, double localDt, CombatSim sim) =>
        enemy.Timers[FadedLeft] = System.Math.Max(0, enemy.Timer(FadedLeft) - localDt);

    protected override void UpdateAttacks(EnemyUnit enemy, double localDt, CombatSim sim)
    {
        if (Every(enemy, HookTimer, localDt, Num(sim, "hookEvery"))) { WindUpAnchor(enemy, sim); return; }
        if (Every(enemy, BroadsideTimer, localDt, Num(sim, "broadsideEvery"))) { Broadside(enemy, sim); return; }
        if (!InPhase2(enemy)) return;
        if (Every(enemy, TideTimer, localDt, Num(sim, "tideEvery"))) Tide(enemy, sim);
        if (Every(enemy, AddTimer, localDt, Num(sim, "kegEvery"))) CallIn(sim, sim.Rng.Pick(sim.Tuning.Strs($"enemies.{Id}.phase2Adds")), 1);
    }

    // ---- fading ----

    private static bool IsFaded(EnemyUnit enemy) => enemy.Timer(FadedLeft) > 0;

    /// <summary>While faded after a broadside only holy damage touches him, like a wraith.</summary>
    public override bool CanBeHit(EnemyUnit enemy, DamageKind kind) => !IsFaded(enemy) || kind == DamageKind.Holy;

    public override string Pose(EnemyUnit enemy) => base.Pose(enemy) ?? (IsFaded(enemy) ? "faded" : null);

    // ---- anchor hook ----

    private void WindUpAnchor(EnemyUnit enemy, CombatSim sim)
    {
        double warn = Num(sim, "hookWarn");
        BeginAction(enemy, "throw", warn);
        sim.After(warn, s => { if (!enemy.IsDead) ThrowAnchor(enemy, s); });
    }

    /// <summary>
    /// Throws the anchor along the row of the standing hero furthest back (lowest column). It flies like a rock and
    /// uses the parry queue: it hits the first standing hero in that row, who is dragged toward him.
    /// </summary>
    public void ThrowAnchor(EnemyUnit enemy, CombatSim sim)
    {
        var target = sim.Heroes.Where(h => h.IsStanding).OrderBy(h => h.Pos.Col).ThenBy(h => h.Id).FirstOrDefault();
        if (target == null) return;
        sim.Launch(new Projectile
        {
            Kind = ProjectileKind.Anchor, Row = target.Pos.Row, Dir = Facing.Left, X = enemy.Pos.Col + 0.5,
            Speed = Num(sim, "hookSpeed"), BaseDamage = Num(sim, "hookDmg"), Shooter = enemy, HitsHeroes = true,
            OnHitHero = hero => Drag(enemy, sim, hero),
        });
    }

    /// <summary>Pulls the hooked hero up to hookPull squares toward him, stopping before anything in the way.</summary>
    private void Drag(EnemyUnit enemy, CombatSim sim, HeroUnit hero)
    {
        hero.Kit.Interrupt();
        if (hero.IsDown) return;
        int toward = System.Math.Sign(enemy.Pos.Col - hero.Pos.Col);
        if (toward != 0) sim.PushHeroAlongRow(hero, toward, (int)Num(sim, "hookPull"));
    }

    // ---- broadside ----

    /// <summary>Marks a few random columns on the heroes' side; cannon fire hits every hero in them, then he fades.</summary>
    public void Broadside(EnemyUnit enemy, CombatSim sim)
    {
        double warn = Num(sim, "broadsideWarn");
        BeginAction(enemy, "signal", warn);
        var columns = sim.Rng.Shuffled(Enumerable.Range(0, (int)Num(sim, "broadsideMaxColumn") + 1)).Take((int)Num(sim, "broadsideColumns"));
        var squares = from col in columns from row in Enumerable.Range(0, sim.Grid.Rows) select new GridPos(row, col);
        Warn(enemy, sim, squares, warn, "broadside", (s, hit) =>
        {
            foreach (var square in hit) s.Emit(new CombatEvent(CombatEventKind.Explosion, enemy.Id, Amount: 0, Pos: square));
            s.HitHeroesOn(hit, Num(s, "broadsideDmg"), enemy.Id);
            enemy.Timers[FadedLeft] = Num(s, "fadeAfterBroadside");
        });
    }

    // ---- the tide (phase 2) ----

    /// <summary>
    /// Pushes every standing hero tidePush squares left, never off the grid or into an occupied square. Heroes
    /// further left go first, so a hero isn't stopped by one who is about to move out of the way.
    /// </summary>
    public void Tide(EnemyUnit enemy, CombatSim sim)
    {
        sim.Emit(new CombatEvent(CombatEventKind.TideWave, enemy.Id, Pos: enemy.Pos));
        foreach (var hero in sim.Heroes.Where(h => h.IsStanding).OrderBy(h => h.Pos.Col).ToList())
            sim.PushHeroAlongRow(hero, -1, (int)Num(sim, "tidePush"));
    }
}
