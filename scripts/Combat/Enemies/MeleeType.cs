using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>An enemy that uses the shared melee step with its stats from tuning.json "enemies.&lt;statsKey&gt;".</summary>
public class MeleeType : EnemyType
{
    private readonly string _statsKey;

    public MeleeType(string id, string sheet, string statsKey = null) : base(id, sheet) => _statsKey = statsKey ?? id;

    public override EnemyStats Stats(CombatSim sim) => EnemyStats.FromTuning(sim.Tuning, _statsKey);

    public override void Act(EnemyUnit enemy, CombatSim sim) => EnemyMoves.MeleeStep(enemy, sim);
}

/// <summary>
/// Stand-in for an enemy with no art or rules yet (armored_skeleton, bone_hound, or any unknown name):
/// a grey-tinted skeleton using its own numbers from tuning.json when there are any, else a skeleton's.
/// </summary>
public sealed class PlaceholderType : MeleeType
{
    public PlaceholderType(string id, bool hasOwnStats) : base(id, "skeleton", hasOwnStats ? id : "skeleton") { }

    public override string Tint => "#9a9aa8";
}
