using System.Collections.Generic;
using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>
/// Enemy types keyed by type id. Asking for an unknown id never fails: it gets a placeholder
/// (a tinted skeleton) and a line in the debug log.
/// </summary>
public sealed class EnemyRegistry
{
    private readonly Dictionary<string, EnemyType> _types = new();
    private readonly TuningData _tuning;

    public EnemyRegistry(TuningData tuning) => _tuning = tuning;

    public void Register(EnemyType type) => _types[type.Id] = type;

    public bool IsKnown(string id) => _types.ContainsKey(id);

    public EnemyType Get(string id)
    {
        if (_types.TryGetValue(id, out var type)) return type;
        Log.Warn($"Combat: enemy type '{id}' has no rules yet; using a tinted skeleton.");
        type = new PlaceholderType(id, _tuning.Has($"enemies.{id}.hp"));
        _types[id] = type;
        return type;
    }

    /// <summary>The registry with every enemy type the game knows.</summary>
    public static EnemyRegistry CreateDefault(TuningData tuning)
    {
        var registry = new EnemyRegistry(tuning);
        StarterEnemies.RegisterAll(registry, tuning);
        return registry;
    }
}
