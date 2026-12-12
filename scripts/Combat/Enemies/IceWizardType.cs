using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Ice wizard: the shared melee step, but he stops walking forward at his hold column (he still changes rows and
/// pokes a hero right in front). While he lives, heroes in his row move and recharge at heroSlowMult.
/// </summary>
public sealed class IceWizardType : MeleeType
{
    public IceWizardType() : base(StarterEnemies.IceWizard, "ice_wizard") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{StarterEnemies.IceWizard}.{key}");

    public override void Act(EnemyUnit enemy, CombatSim sim) =>
        EnemyMoves.MeleeStep(enemy, sim, holdColumn: (int)Num(sim, "holdColumn"));

    public override void AddAuras(EnemyUnit enemy, RowAuras auras, CombatSim sim) =>
        auras.SlowHeroes(enemy.Pos.Row, Num(sim, "heroSlowMult"));
}
