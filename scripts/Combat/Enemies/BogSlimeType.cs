using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Bog slime: the shared melee step. When it dies it splits into splitCount enemies of the splitInto type: one in
/// the row above, one in the row below (then two above, two below, and so on), each on its own square when that
/// row is off the grid. They face the way it faced.
/// </summary>
public sealed class BogSlimeType : MeleeType
{
    public const string TypeId = "bog_slime";

    public BogSlimeType() : base(TypeId, "bog_slime") { }

    private static string Key(string key) => $"enemies.{TypeId}.{key}";

    public override void OnDeath(EnemyUnit enemy, CombatSim sim)
    {
        var type = sim.Registry.Get(sim.Tuning.Str(Key("splitInto")));
        for (int i = 0; i < sim.Tuning.Int(Key("splitCount")); i++)
        {
            var child = sim.SpawnEnemyAt(type, SplitSquare(enemy.Pos, i, sim));
            child.Facing = enemy.Facing;
        }
    }

    /// <summary>The i-th split goes 1 row up, 1 row down, 2 rows up, 2 rows down...; its own square if that is off the grid.</summary>
    private static GridPos SplitSquare(GridPos from, int i, CombatSim sim)
    {
        int rows = i / 2 + 1;
        var square = from.Step(i % 2 == 0 ? -rows : rows, 0);
        return sim.Grid.Contains(square) ? square : from;
    }
}
