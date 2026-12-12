using System;

namespace Quest.Combat.Heroes;

/// <summary>
/// The holy arrow's charge curve (PLAN.md section 5.3): value = min + (max - min) * (b^t - 1) / (b^T - 1),
/// with t the charge time, T the full charge and b the base (2: doubling each second). Short charges are weak.
/// </summary>
public sealed record ChargeCurve(double FullCharge, double Base)
{
    /// <summary>How far along the curve a charge of this many seconds is, 0 to 1.</summary>
    public double Progress(double seconds)
    {
        double t = Math.Clamp(seconds, 0, FullCharge);
        return (Math.Pow(Base, t) - 1) / (Math.Pow(Base, FullCharge) - 1);
    }

    public double Value(double min, double max, double seconds) => min + (max - min) * Progress(seconds);
}
