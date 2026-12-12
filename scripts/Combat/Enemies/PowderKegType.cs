using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Powder keg: walks like the melee step, but when a standing hero is in reach it stops and lights its fuse instead
/// of attacking. When the fuse burns out it explodes, hitting every hero and every enemy in the squares around it
/// (blastRadius), and dies. Killed first, it still blows up where it fell a moment later. The fuse keeps burning
/// while a holy wave carries it. The blast can't be parried.
/// </summary>
public sealed class PowderKegType : MeleeType
{
    public const string TypeId = "powder_keg";
    private const string Fuse = "fuse";
    private const string Exploded = "exploded";

    public PowderKegType() : base(TypeId, "powder_keg") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{TypeId}.{key}");

    private static bool IsLit(EnemyUnit enemy) => enemy.Timers.ContainsKey(Fuse);

    public override void Act(EnemyUnit enemy, CombatSim sim)
    {
        if (IsLit(enemy)) return;
        if (EnemyMoves.HeroWithinReach(enemy, sim) != null) LightFuse(enemy, sim);
        else EnemyMoves.MeleeStep(enemy, sim);
    }

    private static void LightFuse(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[Fuse] = Num(sim, "fuseTime");
        sim.Emit(new CombatEvent(CombatEventKind.EnemyFuseLit, enemy.Id, Pos: enemy.Pos));
    }

    public override void UpdateAlways(EnemyUnit enemy, double dt, CombatSim sim)
    {
        if (!IsLit(enemy)) return;
        enemy.Timers[Fuse] -= dt;
        if (enemy.Timers[Fuse] <= 0) Explode(enemy, sim);
    }

    private static void Explode(EnemyUnit enemy, CombatSim sim)
    {
        enemy.Timers[Exploded] = 1;
        sim.KillEnemy(enemy);
        Blast(sim, enemy.Pos, enemy.AttackDamage, enemy.Id);
    }

    /// <summary>Killed before its fuse burned out: it still blows up where it fell, after deathBlastDelay.</summary>
    public override void OnDeath(EnemyUnit enemy, CombatSim sim)
    {
        if (enemy.Timers.ContainsKey(Exploded)) return;
        double damage = enemy.Damage * Num(sim, "deathBlastMult");
        var (id, centre) = (enemy.Id, enemy.Pos);
        sim.Mark(BlastSquares(centre, sim), Num(sim, "deathBlastDelay"), "blast", (s, _) => Blast(s, centre, damage, id));
    }

    /// <summary>Hits every hero and every enemy on the squares; a keg it kills blows up in turn.</summary>
    private static void Blast(CombatSim sim, GridPos centre, double damage, int sourceId)
    {
        var squares = BlastSquares(centre, sim).ToList();
        sim.Emit(new CombatEvent(CombatEventKind.Explosion, sourceId, Amount: Num(sim, "blastRadius"), Pos: centre));
        sim.HitHeroesOn(squares, damage, sourceId);
        sim.HitEnemiesOn(squares, damage);
    }

    private static IEnumerable<GridPos> BlastSquares(GridPos centre, CombatSim sim) =>
        sim.Grid.SquaresAround(centre, (int)Num(sim, "blastRadius"));

    public override IEnumerable<GridPos> DangerSquares(EnemyUnit enemy, CombatSim sim) =>
        IsLit(enemy) ? BlastSquares(enemy.Pos, sim) : System.Array.Empty<GridPos>();

    public override double DangerTimeLeft(EnemyUnit enemy) => IsLit(enemy) ? enemy.Timers[Fuse] : 0;

    public override string Pose(EnemyUnit enemy) => IsLit(enemy) ? "fuse" : null;
}
