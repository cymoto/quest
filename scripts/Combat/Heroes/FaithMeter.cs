using System;

namespace Quest.Combat.Heroes;

/// <summary>The Cleric's faith: 0 to max, filled by her holy arrow hits and emptied by her heal.</summary>
public sealed class FaithMeter
{
    public FaithMeter(double start, double max)
    {
        Max = max;
        Value = Math.Clamp(start, 0, max);
    }

    public double Value { get; private set; }
    public double Max { get; }
    public double Share => Max <= 0 ? 0 : Value / Max;

    /// <summary>Adds faith (or takes it away when negative), kept between 0 and max.</summary>
    public void Add(double amount) => Value = Math.Clamp(Value + amount, 0, Max);

    /// <summary>Empties the meter and returns how full it was (0 to 1).</summary>
    public double Empty()
    {
        double share = Share;
        Value = 0;
        return share;
    }
}
