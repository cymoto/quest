using Godot;

namespace Quest.UI.Combat.Effects;

/// <summary>
/// A short sparkling trail behind the Elf's arrows. It is a particle emitter riding on the arrow that
/// leaves its particles behind where they were born, so they form a line that fades out behind the arrow.
/// </summary>
// CpuParticles2D is Godot's particle emitter: it spawns many tiny dots ("particles") over time, each moving,
// changing colour and dying after Lifetime seconds. Amount is how many are alive at once.
public partial class ArrowTrail : CpuParticles2D
{
    private static readonly Color Leaf = new(0.75f, 1f, 0.7f);

    /// <summary>strong: the skill's piercing arrow gets a thicker, longer trail.</summary>
    public static ArrowTrail Make(bool strong) => new()
    {
        // LocalCoords false is what makes this a trail: each particle stays at the spot in the world where it
        // was born, instead of moving along with the arrow (its parent).
        LocalCoords = false,
        Amount = strong ? 24 : 14,
        Lifetime = strong ? 0.3 : 0.2,
        Gravity = Vector2.Zero,
        InitialVelocityMin = 0,
        InitialVelocityMax = 4,
        Spread = 180,
        ScaleAmountMin = 1,
        ScaleAmountMax = strong ? 2 : 1.5f,
        ColorRamp = ColourRamp.Of(Colors.White, Leaf, new Color(Leaf, 0)),
        // The particles draw behind the arrow sprite (their parent), so the arrowhead stays crisp on top.
        ShowBehindParent = true,
        Emitting = true,
    };
}
