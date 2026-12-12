using System.Linq;

namespace Quest.Combat;

/// <summary>Timed fire zones: each tick damages every enemy standing in them.</summary>
public sealed partial class CombatSim
{
    public FireZone StartFire(FireZone fire)
    {
        Fires.Add(fire);
        Emit(new CombatEvent(CombatEventKind.FireStarted, fire.Owner?.Id ?? 0, Pos: new GridPos(fire.Row, fire.FromCol),
            Amount: fire.ToCol));
        return fire;
    }

    private void UpdateFires(double dt)
    {
        foreach (var fire in Fires.ToList()) UpdateFire(fire, dt);
    }

    private void UpdateFire(FireZone fire, double dt)
    {
        fire.TimeLeft -= dt;
        fire.TickTimer -= dt;
        while (fire.TickTimer <= 1e-9 && fire.TicksLeft > 0)
        {
            fire.TickTimer += fire.TickEvery;
            fire.TicksLeft--;
            BurnEnemiesIn(fire);
        }
        if (fire.TicksLeft > 0) return;
        Fires.Remove(fire);
        Emit(new CombatEvent(CombatEventKind.FireEnded, fire.Owner?.Id ?? 0, Pos: new GridPos(fire.Row, fire.FromCol)));
    }

    private void BurnEnemiesIn(FireZone fire)
    {
        foreach (var enemy in Enemies.Where(e => !e.IsDead && fire.Covers(e.Pos)).ToList())
            DamageEnemy(enemy, fire.DamagePerTick, fire.Owner);
    }
}
