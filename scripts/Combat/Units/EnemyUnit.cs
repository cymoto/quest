using System.Collections.Generic;
using Quest.Combat.Enemies;

namespace Quest.Combat.Units;

/// <summary>
/// An enemy on the grid. Its type decides what it does each step; the unit only holds state.
/// Type-specific timers (an archer's aim, the boss's summon) live in Timers by name.
/// </summary>
public sealed class EnemyUnit : CombatUnit
{
    public EnemyUnit(int id, EnemyType type, GridPos pos, EnemyStats stats)
        : base(id, pos, Combat.Facing.Left, stats.Hp, stats.Hp)
    {
        Type = type;
        Damage = stats.Damage;
        Speed = stats.Speed;
        Reach = stats.Reach;
        Sheet = type.Sheet;
    }

    public EnemyType Type { get; }
    public string Sheet { get; set; }
    public string DisplayName { get; set; }
    public double Damage { get; }
    /// <summary>Damage of the next attack it starts: its damage times any buff (a necromancer in its row).</summary>
    public double AttackDamage => Damage * DamageMult;
    /// <summary>1 normally; set every frame from the auras of its row (see RowAuras).</summary>
    public double DamageMult { get; set; } = 1;
    /// <summary>True while another enemy's aura buffs it (for the screen).</summary>
    public bool Buffed => DamageMult > 1;
    /// <summary>True while a holy wave carries it: it doesn't act until set down.</summary>
    public bool Carried { get; set; }
    public double Speed { get; }
    public int Reach { get; }
    public bool IsBoss { get; set; }

    public double Shield { get; set; }
    public double MaxShield { get; set; }

    /// <summary>Time since the last step, in the enemy's own (slowed) time.</summary>
    public double StepTimer { get; set; }
    /// <summary>1 normally; lower during the fight-start slow, higher when buffed. Recomputed every frame.</summary>
    public double SpeedFactor { get; set; } = 1;
    /// <summary>True while its attack waits in a Paladin's parry queue: it holds its wind-up and doesn't act.</summary>
    public bool Frozen { get; set; }

    public bool IsDead => Hp <= 0;
    public double StepInterval => 1 / Speed;

    /// <summary>
    /// The animation of the action it is busy with (a boss's "slam", "roar" or "cast"), shown while ActionLeft
    /// is above 0. While busy a boss doesn't step.
    /// </summary>
    public string ActionPose { get; set; }
    public double ActionLeft { get; set; }
    public bool IsBusy => ActionLeft > 0;

    public Dictionary<string, double> Timers { get; } = new();

    public double Timer(string name) => Timers.GetValueOrDefault(name);
}
