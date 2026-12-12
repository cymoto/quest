using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Shield spearman: the shared melee step with a 2-square reach. His big shield soaks all damage first,
/// from any side; when it breaks he swaps to the broken sheet.
/// </summary>
public sealed class SpearmanType : MeleeType
{
    public SpearmanType() : base(StarterEnemies.Spearman, "spearman") { }

    public override string BrokenSheet => "spearman_broken";

    public override void OnSpawn(EnemyUnit enemy, CombatSim sim)
    {
        enemy.MaxShield = sim.Tuning.Num("enemies.spearman.shieldHp");
        enemy.Shield = enemy.MaxShield;
    }
}
