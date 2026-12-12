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

    /// <summary>
    /// Runs an action after a delay with no marked squares (a boss's wind-up that ends in a throw). Like a
    /// warned attack it lives in the simulation, so it happens the same way on every machine.
    /// </summary>
    public Telegraph After(double seconds, System.Action<CombatSim> action) =>
        Mark(System.Array.Empty<GridPos>(), seconds, "", (sim, _) => action(sim));

    private void UpdateTelegraphs(double dt)
    {
        UpdateRubble(dt);
        foreach (var telegraph in Telegraphs.ToList())
        {
            telegraph.TimeLeft -= dt;
            if (telegraph.TimeLeft > 0) continue;
            Telegraphs.Remove(telegraph);
            telegraph.Land(this, telegraph);
        }
    }

    /// <summary>Every marked square this frame: warned attacks, plus what enemies warn of themselves (a lit fuse).</summary>
    public IEnumerable<(GridPos Square, string Kind, double TimeLeft)> DangerSquares()
    {
        foreach (var telegraph in Telegraphs)
            foreach (var square in telegraph.Squares) yield return (square, telegraph.Kind, telegraph.TimeLeft);
        foreach (var enemy in Enemies.Where(e => !e.IsDead))
            foreach (var square in enemy.Type.DangerSquares(enemy, this))
                yield return (square, "blast", enemy.Type.DangerTimeLeft(enemy));
    }

    /// <summary>Damages every standing hero on these squares. It can't be parried.</summary>
    public void HitHeroesOn(IEnumerable<GridPos> squares, double damage, int sourceId)
    {
        var set = squares.ToHashSet();
        foreach (var hero in Heroes.Where(h => h.IsStanding && set.Contains(h.Pos)).ToList()) DamageHero(hero, damage, sourceId);
    }

    // ---- rubble ----

    /// <summary>Leaves rubble on a square for 'seconds' (a new boulder on old rubble restarts its time).</summary>
    public void PlaceRubble(GridPos square, double seconds) => Grid.Rubble[square] = seconds;

    private void UpdateRubble(double dt)
    {
        foreach (var square in Grid.Rubble.Keys.ToList())
        {
            Grid.Rubble[square] -= dt;
            if (Grid.Rubble[square] <= 0) Grid.Rubble.Remove(square);
        }
    }

    // ---- moving heroes by force ----

    /// <summary>
    /// Moves a hero to a square without them choosing to (dragged by an anchor, washed by the tide, knocked off by a
    /// boulder). It doesn't turn them or use their move delay.
    /// </summary>
    public void PushHero(HeroUnit hero, GridPos to)
    {
        var from = hero.Pos;
        hero.Pos = to;
        Emit(new CombatEvent(CombatEventKind.HeroPushed, hero.Id, Pos: to, Amount: hero.Facing));
        CheckShotsMetByHero(hero, from);
    }

    /// <summary>
    /// Pushes a hero up to 'squares' squares along their row (dCol is -1 for left, +1 for right), stopping before
    /// the grid edge or any square a hero can't enter. Returns how far they went.
    /// </summary>
    public int PushHeroAlongRow(HeroUnit hero, int dCol, int squares)
    {
        var to = hero.Pos;
        int moved = 0;
        while (moved < squares && Grid.IsFreeForHero(to.Step(0, dCol))) { to = to.Step(0, dCol); moved++; }
        if (moved > 0) PushHero(hero, to);
        return moved;
    }

    /// <summary>Damages every living enemy on these squares (no hero's STR scales it).</summary>
    public void HitEnemiesOn(IEnumerable<GridPos> squares, double damage, DamageKind kind = DamageKind.Normal)
    {
        var set = squares.ToHashSet();
        foreach (var enemy in Enemies.Where(e => !e.IsDead && set.Contains(e.Pos)).ToList()) DamageEnemy(enemy, damage, null, kind);
    }
}
