using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>An enemy type's numbers from tuning.json "enemies.&lt;key&gt;".</summary>
public sealed record EnemyStats(double Hp, double Damage, double Speed, int Reach)
{
    public static EnemyStats FromTuning(TuningData tuning, string key) => new(
        tuning.Num($"enemies.{key}.hp"),
        tuning.Num($"enemies.{key}.dmg"),
        tuning.Num($"enemies.{key}.speed"),
        tuning.Has($"enemies.{key}.reach") ? tuning.Int($"enemies.{key}.reach") : 1);

    public EnemyStats WithHpPercent(double percent) => this with { Hp = Hp * (1 + percent / 100) };
}
