using System;
using Godot;
using Quest.Combat;
using Quest.Combat.Heroes;
using Quest.UI.Combat.Effects;

namespace Quest.UI.Combat;

/// <summary>
/// The presenter's one-off effects: the holy lance beam, the war hammer's impact, the grape shot spray and the
/// bosses' explosions, frost beam and tide. Each is a small node added to the presenter where it happened (so it
/// stays put whatever the units do) that removes itself when it is done.
/// </summary>
public partial class CombatPresenter
{
    private const double ExplosionSeconds = 0.4;
    private const double HammerImpactSeconds = 0.4;
    private const double GrapeshotSeconds = 0.3;
    private const double FrostBeamSeconds = 0.4;
    private const double FrostFrameSeconds = 0.08;
    /// <summary>The frost beam runs at a unit's chest, this far above the feet.</summary>
    private const float ChestHeight = 18;

    /// <summary>
    /// He thrusts, and the beam appears at his lance tip (added to the presenter so it stays put as he moves).
    /// With the war hammer he points the hammer forward instead ("holy"), and the beam starts at its head.
    /// </summary>
    private void StrikeHolyLance(int heroId)
    {
        var view = Hero(heroId);
        if (view == null) return;
        view.PlayOnce(view.FirstAnimation("holy", "attack"));
        AddChild(HolyLanceBeam.Make(view.LanceTip, view.FacesLeft));
    }

    // ---- the shop weapons ----

    /// <summary>The war hammer comes down: dust and cracks on the square it hit, and a small shake.</summary>
    private void LandHammer(GridPos square)
    {
        AddChild(Flipbook.Make(EffectSprites.HammerImpactSheet, EffectSprites.HammerImpactFrames,
            HammerImpactSeconds / EffectSprites.HammerImpactFrames, HammerImpactSeconds,
            CombatLayout.SquareRect(square.Row, square.Col).GetCenter(), CombatLayout.ZIndex(square.Row, CombatLayout.LayerOverlay)));
        Shake?.Invoke(0.35f);
    }

    /// <summary>
    /// The grape shot fans out over the block in front of the Pirate (the same squares the rules hit, from
    /// GrapeshotBlock). The picture is drawn for a 2 by 2 block facing right, so it is mirrored (FlipH) when he
    /// faces left, turned upside down (FlipV) when the block sits above his row (he is on the bottom row), and
    /// stretched (Scale) if tuning.json makes the block a different size.
    /// </summary>
    private void SprayGrapeshot(GridPos pirate, int facing)
    {
        int depth = Tuning.Int("pirate.grapeshot.depth"), rows = Tuning.Int("pirate.grapeshot.rows");
        int top = GrapeshotBlock.TopRow(pirate.Row, rows, GridRows);
        int near = pirate.Col + facing, far = pirate.Col + facing * depth;
        // Merge gives the smallest rectangle holding both: the block's top-left square and its bottom-right square.
        var block = CombatLayout.SquareRect(top, Math.Min(near, far)).Merge(CombatLayout.SquareRect(top + rows - 1, Math.Max(near, far)));
        var spray = Flipbook.Make(EffectSprites.GrapeshotSheet, EffectSprites.GrapeshotFrames,
            GrapeshotSeconds / EffectSprites.GrapeshotFrames, GrapeshotSeconds,
            block.GetCenter(), CombatLayout.ZIndex(top + rows - 1, CombatLayout.LayerOverlay));
        spray.FlipH = facing < 0;
        spray.FlipV = top < pirate.Row;
        spray.Scale = block.Size / EffectSprites.GrapeshotFrameSize;
        AddChild(spray);
    }

    // ---- boss and enemy attacks ----

    /// <summary>A blast on every square within 'radius' of the centre (0 is just that square), and a shake.</summary>
    private void Explode(GridPos centre, int radius)
    {
        for (int row = centre.Row - radius; row <= centre.Row + radius; row++)
            for (int col = centre.Col - radius; col <= centre.Col + radius; col++)
                if (IsOnGrid(row, col)) AddExplosion(row, col);
        Shake?.Invoke(1);
    }

    private void AddExplosion(int row, int col)
    {
        // Flipbook: a small sprite node that plays a strip of frames once and then frees itself. ZIndex decides draw
        // order among siblings (higher draws on top); CombatLayout picks it from the row so lower rows overlap higher ones.
        var blast = Flipbook.Make(EffectSprites.ExplosionSheet, EffectSprites.ExplosionFrames,
            ExplosionSeconds / EffectSprites.ExplosionFrames, ExplosionSeconds,
            CombatLayout.Centre(row, col), CombatLayout.ZIndex(row, CombatLayout.LayerOverlay));
        blast.Offset = EffectSprites.ExplosionCentreOffset;
        AddChild(blast);
    }

    /// <summary>The lich's frost lance: a shimmering beam tile on every square of the row at chest height.</summary>
    private void FireFrostBeam(int row)
    {
        for (int col = 0; col < GridCols; col++)
            AddChild(Flipbook.Make(EffectSprites.FrostBeamSheet, EffectSprites.FrostBeamFrames, FrostFrameSeconds, FrostBeamSeconds,
                CombatLayout.Feet(row, col) - new Vector2(0, ChestHeight), CombatLayout.ZIndex(row, CombatLayout.LayerOverlay)));
    }

    /// <summary>The admiral's tide sweeps across the whole grid from right to left.</summary>
    private void SweepTide()
    {
        float left = CombatLayout.Origin.X;
        AddChild(TideSweep.Make(left, left + GridCols * CombatLayout.SquareWidth, CombatLayout.Origin.Y));
    }

    // Tuning is the autoload holding data/tuning.json; the presenter reads sizes from it but never changes the fight.
    private static Core.TuningData Tuning => Quest.Autoload.Tuning.Data;
    private static int GridCols => Tuning.Int("general.gridCols");
    private static int GridRows => Tuning.Int("general.gridRows");
    private static bool IsOnGrid(int row, int col) => row >= 0 && row < GridRows && col >= 0 && col < GridCols;
}
