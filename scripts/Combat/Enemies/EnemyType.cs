using System.Collections.Generic;
using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// One kind of enemy in the registry: its sprite sheet, its numbers, an optional setup when it spawns,
/// and the act step the simulation calls once per enemy step (every 1 / speed seconds, slowed by the fight-start slow).
/// New enemies are new subclasses; the combat code never checks for a type by name.
/// </summary>
public abstract class EnemyType
{
    protected EnemyType(string id, string sheet)
    {
        Id = id;
        Sheet = sheet;
    }

    public string Id { get; }
    public string Sheet { get; }
    /// <summary>Sheet to swap to when its shield breaks, or null.</summary>
    public virtual string BrokenSheet => null;
    /// <summary>Colour multiplier as "#rrggbb", or null for none. Used by placeholder types.</summary>
    public virtual string Tint => null;
    /// <summary>How much bigger to draw it (the boss is drawn at 2x). Rules still use one square.</summary>
    public virtual double DrawScale => 1;
    /// <summary>True for types that count toward the archer cap.</summary>
    public virtual bool IsArcher => false;

    /// <summary>False while this kind of damage can't touch it at all: shots fly through it and hits do nothing.</summary>
    public virtual bool CanBeHit(EnemyUnit enemy, DamageKind kind) => true;

    /// <summary>False while it takes up no room: heroes and other units can enter its square (a burrowed worm).</summary>
    public virtual bool BlocksSquare(EnemyUnit enemy) => true;

    /// <summary>False while a holy wave passes over it without picking it up (a burrowed worm).</summary>
    public virtual bool CanBeCarried(EnemyUnit enemy) => true;

    /// <summary>The damage a hit really does after the enemy's own defences (armor); 0 means it is immune.</summary>
    public virtual double DamageTaken(EnemyUnit enemy, double damage, DamageKind kind, CombatSim sim) => damage;

    /// <summary>
    /// A special look the screen should show right now ("leap", "faded", "burrowed", "fuse"), or null for the usual
    /// walk. The screen plays the animation of that name when the sheet has one.
    /// </summary>
    public virtual string Pose(EnemyUnit enemy) => null;

    /// <summary>How much faster than its speed it steps right now (a boss in phase 2); 1 normally.</summary>
    public virtual double SpeedMult(EnemyUnit enemy) => 1;

    /// <summary>The numbers this type spawns with.</summary>
    public abstract EnemyStats Stats(CombatSim sim);

    /// <summary>Called once right after it appears on the grid.</summary>
    public virtual void OnSpawn(EnemyUnit enemy, CombatSim sim) { }

    /// <summary>Called every frame with the enemy's own (slowed) time, for timers between steps.</summary>
    public virtual void Update(EnemyUnit enemy, double localDt, CombatSim sim) { }

    /// <summary>Called every frame, even while it is carried or frozen (a powder keg's fuse keeps burning).</summary>
    public virtual void UpdateAlways(EnemyUnit enemy, double dt, CombatSim sim) { }

    /// <summary>Called after one of its attacks hits a hero (not when parried).</summary>
    public virtual void OnHitHero(EnemyUnit enemy, HeroUnit hero, CombatSim sim) { }

    /// <summary>Called once when it dies (a fallen powder keg still blows up; a bog slime splits).</summary>
    public virtual void OnDeath(EnemyUnit enemy, CombatSim sim) { }

    /// <summary>Squares it warns are about to be hit (a lit fuse's blast area), for the screen.</summary>
    public virtual IEnumerable<GridPos> DangerSquares(EnemyUnit enemy, CombatSim sim) => System.Array.Empty<GridPos>();

    /// <summary>Seconds until the squares from DangerSquares are hit.</summary>
    public virtual double DangerTimeLeft(EnemyUnit enemy) => 0;

    /// <summary>Called every frame for each living enemy: add any aura it spreads over its row.</summary>
    public virtual void AddAuras(EnemyUnit enemy, RowAuras auras, CombatSim sim) { }

    /// <summary>One step of behaviour.</summary>
    public abstract void Act(EnemyUnit enemy, CombatSim sim);
}
