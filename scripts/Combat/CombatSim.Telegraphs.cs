using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>
/// Warned attacks: marked squares that land after a delay (boss attacks, a fallen powder keg's blast), and the
/// helpers that hit everyone on a set of squares.
/// </summary>
public sealed partial class CombatSim
{
    public List<Telegraph> Telegraphs { get; } = new();

    /// <summary>Marks squares for 'seconds', then runs 'land'. Squares off the grid are dropped.</summary>
    public Telegraph Mark(IEnumerable<GridPos> squares, double seconds, string kind, System.Action<CombatSim, Telegraph> land)
    {
        var telegraph = new Telegraph(squares.Where(Grid.Contains).ToList(), seconds, kind, land);
        Telegraphs.Add(telegraph);
        return telegraph;
    }

    private void UpdateTelegraphs(double dt)
    {
        foreach (var telegraph in Telegraphs.ToList())
        {
            telegraph.TimeLeft -= dt;
            if (telegraph.TimeLeft > 0) continue;
            Telegraphs.Remove(telegraph);
            telegraph.Land(this, telegraph);
        }
    }

    /// <summary>Every marked square this frame: warned attacks, plus what enemies warn of themselves (a lit fuse).</summary>
    public IEnumerable<(GridPos Square, string Kind)> DangerSquares()
    {
        foreach (var telegraph in Telegraphs)
            foreach (var square in telegraph.Squares) yield return (square, telegraph.Kind);
        foreach (var enemy in Enemies.Where(e => !e.IsDead))
            foreach (var square in enemy.Type.DangerSquares(enemy, this)) yield return (square, "blast");
    }

    /// <summary>Damages every standing hero on these squares. It can't be parried.</summary>
    public void HitHeroesOn(IEnumerable<GridPos> squares, double damage, int sourceId)
    {
        var set = squares.ToHashSet();
        foreach (var hero in Heroes.Where(h => h.IsStanding && set.Contains(h.Pos)).ToList()) DamageHero(hero, damage, sourceId);
    }

    /// <summary>Damages every living enemy on these squares (no hero's STR scales it).</summary>
    public void HitEnemiesOn(IEnumerable<GridPos> squares, double damage, DamageKind kind = DamageKind.Normal)
    {
        var set = squares.ToHashSet();
        foreach (var enemy in Enemies.Where(e => !e.IsDead && set.Contains(e.Pos)).ToList()) DamageEnemy(enemy, damage, null, kind);
    }
}
