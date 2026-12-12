namespace Quest.Combat;

/// <summary>The Pirate's fire: covers squares of one row for a while, damaging every enemy in them on each tick.</summary>
public sealed class FireZone
{
    public int Row;
    public int FromCol;
    public int ToCol;
    public double TimeLeft;
    public double TickEvery;
    public double DamagePerTick;
    public double TickTimer;
    /// <summary>Ticks still to come; the fire ends after the last one.</summary>
    public int TicksLeft;
    public Units.HeroUnit Owner;

    public bool Covers(GridPos p) => p.Row == Row && p.Col >= FromCol && p.Col <= ToCol;
}
