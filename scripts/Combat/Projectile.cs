using System.Collections.Generic;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>
/// Every kind of shot. The kind decides what a shot hits and how it is drawn; Parried* are enemy shots the
/// Paladin sent back, which now hurt enemies instead.
/// </summary>
public enum ProjectileKind { Arrow, PierceArrow, Cannonball, EnemyArrow, ParriedArrow, HolyArrow, Rock, ParriedRock, Anchor }

/// <summary>
/// A shot flying along a row. X is its position in columns (a fraction while between squares).
/// Hero shots hit enemies; enemy shots hit standing heroes and can stop on a parrying Paladin.
/// </summary>
public sealed class Projectile
{
    public int Id;
    public ProjectileKind Kind;
    public int Row;
    public double X;
    public int Dir;
    public double Speed;
    public double BaseDamage;
    /// <summary>The hero whose STR scales the damage (hero shots and parried arrows).</summary>
    public HeroUnit Owner;
    public EnemyUnit Shooter;
    public bool Pierces;
    /// <summary>The last column it can reach before it drops (the Pirate's cannon range), or null to fly to the edge.</summary>
    public int? LastCol;
    public bool HitsHeroes;
    public bool Ended;
    /// <summary>The hero it is stuck on while its attack waits in a parry queue, or 0.</summary>
    public int StuckOnHeroId;
    public readonly HashSet<int> AlreadyHit = new();
    /// <summary>Which size to draw it at (the holy arrow grows with its charge); 0 for most shots.</summary>
    public int SizeStep;
    /// <summary>Called for every enemy it hits, after the damage (the holy arrow fills faith).</summary>
    public System.Action<EnemyUnit> OnHitEnemy;
    /// <summary>Called when an enemy shot lands on a hero (not when parried), after the damage (the anchor drags).</summary>
    public System.Action<HeroUnit> OnHitHero;
    /// <summary>A parried shot of this kind just drops instead of flying back (the anchor).</summary>
    public bool DropsWhenParried => Kind == ProjectileKind.Anchor;

    /// <summary>The holy arrow does holy damage; every other shot does normal damage.</summary>
    public DamageKind DamageKind => Kind == ProjectileKind.HolyArrow ? DamageKind.Holy : DamageKind.Normal;

    public bool IsStuck => StuckOnHeroId != 0;

    /// <summary>True for a column beyond the shot's range.</summary>
    public bool IsOutOfRange(int col) => LastCol is int last && (Dir > 0 ? col > last : col < last);
    public bool IsFlying => !Ended && !IsStuck;
}
