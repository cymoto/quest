using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Necromancer: never moves or turns from where he appears and has no attack. While he lives, every other enemy
/// in his row hits dmgMult harder and acts speedMult faster. Each of his steps is a buff pulse (shown when
/// another enemy shares his row).
/// </summary>
public sealed class NecromancerType : EnemyType
{
    public NecromancerType() : base(StarterEnemies.Necromancer, "necromancer") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{StarterEnemies.Necromancer}.{key}");

    public override EnemyStats Stats(CombatSim sim) => EnemyStats.FromTuning(sim.Tuning, Id);

    public override void AddAuras(EnemyUnit enemy, RowAuras auras, CombatSim sim) =>
        auras.BuffEnemies(enemy.Pos.Row, enemy, Num(sim, "dmgMult"), Num(sim, "speedMult"));

    public override void Act(EnemyUnit enemy, CombatSim sim)
    {
        bool someoneToBuff = sim.Enemies.Any(e => e != enemy && !e.IsDead && e.Pos.Row == enemy.Pos.Row);
        if (someoneToBuff) sim.Emit(new CombatEvent(CombatEventKind.EnemyCast, enemy.Id, Pos: enemy.Pos));
    }
}
