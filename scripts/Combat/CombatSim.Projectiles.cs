using System;
using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>
/// Projectiles fly along their row. Each frame a shot checks every square whose centre it passed:
/// hero shots hit enemies there, enemy shots hit a standing hero there.
/// </summary>
public sealed partial class CombatSim
{
    /// <summary>Shots start half a square behind the shooter's square, so they check it first.</summary>
    private const double LaunchOffset = 0.5;

    public Projectile ShootFromHero(HeroUnit hero, ProjectileKind kind, int row, double speed, double baseDamage,
        bool pierces = false, int? fromCol = null)
    {
        return Launch(new Projectile
        {
            Kind = kind, Row = row, Dir = hero.Facing, Speed = speed, BaseDamage = baseDamage,
            Owner = hero, Pierces = pierces,
            X = (fromCol ?? hero.Pos.Col) - hero.Facing * LaunchOffset,
        });
    }

    public Projectile ShootFromEnemy(EnemyUnit enemy, double speed, double damage, ProjectileKind kind = ProjectileKind.EnemyArrow)
    {
        return Launch(new Projectile
        {
            Kind = kind, Row = enemy.Pos.Row, Dir = enemy.Facing, Speed = speed,
            BaseDamage = damage, Shooter = enemy, HitsHeroes = true,
            X = enemy.Pos.Col - enemy.Facing * LaunchOffset,
        });
    }

    public Projectile Launch(Projectile shot)
    {
        shot.Id = NextId();
        Projectiles.Add(shot);
        Emit(new CombatEvent(CombatEventKind.ProjectileSpawned, shot.Id, Amount: shot.Dir,
            Pos: new GridPos(shot.Row, (int)Math.Round(shot.X + shot.Dir * LaunchOffset)), Text: shot.Kind.ToString()));
        return shot;
    }

    private void UpdateProjectiles(double dt)
    {
        foreach (var shot in Projectiles.Where(p => p.IsFlying).ToList()) Fly(shot, dt);
        Projectiles.RemoveAll(p => p.Ended);
    }

    private void Fly(Projectile shot, double dt)
    {
        double from = shot.X;
        shot.X += shot.Dir * shot.Speed * dt;
        foreach (int col in ColumnsPassed(from, shot.X, shot.Dir))
        {
            if (!Grid.Contains(new GridPos(shot.Row, col)) || shot.IsOutOfRange(col)) { EndProjectile(shot); return; }
            CheckHitsAt(shot, col);
            if (!shot.IsFlying) return;
        }
    }

    /// <summary>Whole columns whose centre lies after 'from' and up to 'to', in flight order.</summary>
    private static System.Collections.Generic.IEnumerable<int> ColumnsPassed(double from, double to, int dir)
    {
        if (dir > 0)
            for (int c = (int)Math.Floor(from) + 1; c <= Math.Floor(to); c++) yield return c;
        else
            for (int c = (int)Math.Ceiling(from) - 1; c >= Math.Ceiling(to); c--) yield return c;
    }

    private void CheckHitsAt(Projectile shot, int col)
    {
        var square = new GridPos(shot.Row, col);
        if (shot.HitsHeroes) HitHeroAt(shot, square);
        else HitEnemiesAt(shot, square);
    }

    private void HitHeroAt(Projectile shot, GridPos square)
    {
        var hero = Grid.StandingHeroAt(square);
        if (hero == null) return;
        shot.X = square.Col;
        AttackHero(hero, new IncomingAttack(shot.Shooter, shot, shot.BaseDamage));
        if (!shot.IsStuck) EndProjectile(shot);
    }

    /// <summary>
    /// A normal shot stops at the first enemy; a piercing one hits every enemy once. Enemies this shot can't touch
    /// (a faded wraith, a burrowed worm) let it fly through.
    /// </summary>
    private void HitEnemiesAt(Projectile shot, GridPos square)
    {
        var targets = Grid.EnemiesAt(square).Where(e => !shot.AlreadyHit.Contains(e.Id) && e.Type.CanBeHit(e, shot.DamageKind));
        foreach (var enemy in targets.ToList())
        {
            shot.AlreadyHit.Add(enemy.Id);
            DamageEnemy(enemy, shot.BaseDamage, shot.Owner, shot.DamageKind);
            shot.OnHitEnemy?.Invoke(enemy);
            Emit(new CombatEvent(CombatEventKind.ProjectileHit, shot.Id, enemy.Id, Pos: square));
            if (!shot.Pierces) { shot.X = square.Col; EndProjectile(shot); return; }
        }
    }

    // ---- units stepping into shots ----
    // A shot checks a square as it passes the square's centre. A unit that steps toward a shot can swap sides
    // with it between two frames, so every step also checks the shots the unit walked into or past.

    /// <summary>A hero shot an enemy just stepped into (or through) hits it now.</summary>
    private void CheckShotsMetByEnemy(EnemyUnit enemy, GridPos from)
    {
        foreach (var shot in ShotsInRow(enemy.Pos.Row, hitsHeroes: false))
            if (!shot.AlreadyHit.Contains(enemy.Id) && Meets(shot, from, enemy.Pos)) HitEnemiesAt(shot, enemy.Pos);
    }

    /// <summary>An enemy shot a hero just stepped into (or through) hits them now.</summary>
    private void CheckShotsMetByHero(HeroUnit hero, GridPos from)
    {
        foreach (var shot in ShotsInRow(hero.Pos.Row, hitsHeroes: true))
            if (hero.IsStanding && Meets(shot, from, hero.Pos)) HitHeroAt(shot, hero.Pos);
    }

    private System.Collections.Generic.List<Projectile> ShotsInRow(int row, bool hitsHeroes) =>
        Projectiles.Where(p => p.IsFlying && p.Row == row && p.HitsHeroes == hitsHeroes).ToList();

    /// <summary>
    /// True when a unit stepping from 'from' to 'to' meets the shot: the shot is inside the new square
    /// (squares run half a column either side of their centre), or the unit walked past it along the row.
    /// </summary>
    public static bool Meets(Projectile shot, GridPos from, GridPos to)
    {
        if (Math.Abs(shot.X - to.Col) <= 0.5) return true;
        if (from.Row != to.Row) return false;
        return shot.X > Math.Min(from.Col, to.Col) && shot.X < Math.Max(from.Col, to.Col);
    }

    public void EndProjectile(Projectile shot)
    {
        if (shot.Ended) return;
        shot.Ended = true;
        shot.StuckOnHeroId = 0;
        Emit(new CombatEvent(CombatEventKind.ProjectileEnded, shot.Id, Pos: new GridPos(shot.Row, (int)Math.Round(shot.X))));
    }

    /// <summary>Holds an enemy shot on a hero while its attack waits in a parry queue.</summary>
    public void StickProjectile(Projectile shot, HeroUnit hero)
    {
        shot.StuckOnHeroId = hero.Id;
        shot.X = hero.Pos.Col;
        Emit(new CombatEvent(CombatEventKind.ProjectileStuck, shot.Id, hero.Id, Pos: hero.Pos));
    }
}
