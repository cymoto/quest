using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>Builds colour ramps for particles.</summary>
public static class ColourRamp
{
    /// <summary>
    /// A Gradient is a list of colours placed along 0..1. A particle system reads it from a particle's birth (0)
    /// to its death (1), so Of(white, yellow, clear) makes particles start white, turn yellow and fade away.
    /// The colours are spaced evenly.
    /// </summary>
    public static Gradient Of(params Color[] colours)
    {
        var offsets = new float[colours.Length];
        for (int i = 0; i < colours.Length; i++) offsets[i] = colours.Length == 1 ? 0 : (float)i / (colours.Length - 1);
        return new Gradient { Offsets = offsets, Colors = colours };
    }
}
