using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>An attack about to hit a hero: a melee strike from Attacker, or an enemy Projectile.</summary>
public sealed record IncomingAttack(EnemyUnit Attacker, Projectile Projectile, double Damage)
{
    public bool IsMelee => Projectile == null;
    public int SourceId => Projectile?.Id ?? Attacker?.Id ?? 0;
}
