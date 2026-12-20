using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// What lies on the floor of the fight, drawn under every unit: tinted rows (slowed by an ice wizard or buffed by a
/// necromancer), burning squares, the Paladin's holy wave, blinking warning squares before a telegraphed attack,
/// the Mountain King's rubble, and the violet links that tie the bone lich to her soul crystals.
/// Everything comes from the latest snapshot, so a client draws the same marks as the host.
///
/// It is added to the presenter before any unit view with ZIndex 0, and units have ZIndex 1 or more,
/// so these marks always sit underneath them.
/// </summary>
public partial class GroundMarks : Node2D
{
    /// <summary>How long each of the warning's two frames shows; much quicker just before it lands.</summary>
    private const double BlinkSeconds = 0.15;
    private const double FastBlinkSeconds = 0.05;
    private const double FastBlinkFrom = 0.3;
    /// <summary>Rubble fades out over its last second.</summary>
    private const double RubbleFadeSeconds = 1;
    private static readonly Color CrystalLink = new(0.75f, 0.45f, 1f, 0.6f);
    private static readonly Color SlowRowTint = new(0.55f, 0.8f, 1f, 0.12f);
    private static readonly Color BuffRowTint = new(0.6f, 0.3f, 0.8f, 0.12f);
    private static readonly Color FireColour = new(1f, 0.45f, 0.1f, 0.45f);
    private const double WaveFrameSeconds = 0.08;
    private const string LichSheet = "bone_lich";
    private const string CrystalSheet = "soul_crystal";

    private CombatSnapshot _snapshot;

    public void Show(CombatSnapshot snapshot) => _snapshot = snapshot;

    // QueueRedraw asks Godot to call _Draw again. The warnings blink, fire flickers and the wave animates by the
    // clock, so redraw every frame (online, snapshots can arrive less often than frames).
    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        if (_snapshot == null) return;
        DrawRowTints();
        foreach (var fire in _snapshot.Fires) DrawFire(fire);
        foreach (var wave in _snapshot.HolyWaves) DrawHolyWave(wave);
        foreach (var rubble in _snapshot.Rubble) DrawRubble(rubble);
        DrawCrystalLinks();
        // Several warnings can mark one square (a slam and a boulder); one blinking tile is enough.
        foreach (var tile in _snapshot.DangerTiles.GroupBy(t => (t.Row, t.Col)).Select(g => g.MinBy(t => t.TimeLeft))) DrawDangerTile(tile);
    }

    private void DrawDangerTile(DangerTileState tile)
    {
        double period = tile.TimeLeft < FastBlinkFrom ? FastBlinkSeconds : BlinkSeconds;
        // The blink is driven by the clock, not by a stored counter, so it needs no state and looks the same on every
        // machine.
        int frame = (int)(Time.GetTicksMsec() / 1000.0 / period) % EffectSprites.DangerTileFrames;
        var square = CombatLayout.SquareRect(tile.Row, tile.Col);
        // DrawTextureRectRegion draws one part (the frame) of a picture into a rectangle.
        var region = new Rect2(frame * CombatLayout.SquareWidth, 0, CombatLayout.SquareWidth, CombatLayout.SquareHeight);
        DrawTextureRectRegion(EffectSprites.DangerTileSheet, square, region);
    }

    private void DrawRubble(DangerTileState rubble)
    {
        float alpha = (float)Mathf.Clamp(rubble.TimeLeft / RubbleFadeSeconds, 0, 1);
        var topLeft = CombatLayout.Feet(rubble.Row, rubble.Col) - EffectSprites.RubbleFeet;
        DrawTexture(EffectSprites.Rubble, topLeft, new Color(1, 1, 1, alpha));
    }

    /// <summary>A thin violet line from each living soul crystal to the lich, so players see what shields her.</summary>
    private void DrawCrystalLinks()
    {
        var lich = _snapshot.Enemies.FirstOrDefault(e => e.Sheet == LichSheet);
        if (lich == null) return;
        var lichChest = CombatLayout.Feet(lich.Row, lich.Col) - new Vector2(0, 20 * (float)lich.DrawScale);
        foreach (var crystal in _snapshot.Enemies.Where(e => e.Sheet == CrystalSheet))
            DrawLine(CombatLayout.Feet(crystal.Row, crystal.Col) - new Vector2(0, 10), lichChest, CrystalLink, 1);
    }

    /// <summary>Pale blue on rows an ice wizard slows; purple on rows a necromancer buffs.</summary>
    private void DrawRowTints()
    {
        foreach (int row in _snapshot.SlowedRows) DrawRect(RowRect(row), SlowRowTint);
        foreach (int row in _snapshot.BuffedRows) DrawRect(RowRect(row), BuffRowTint);
    }

    private static Rect2 RowRect(int row) =>
        CombatLayout.SquareRect(row, 0).Merge(CombatLayout.SquareRect(row, GridCols - 1));

    private static int GridCols => Quest.Autoload.Tuning.Data.Int("general.gridCols");

    /// <summary>A see-through orange square on each burning square, flickering with the clock.</summary>
    private void DrawFire(FireState fire)
    {
        for (int col = fire.FromCol; col <= fire.ToCol; col++)
        {
            var rect = CombatLayout.SquareRect(fire.Row, col).Grow(-2);
            // Time.GetTicksMsec is milliseconds since the game started; a sine of it makes a cheap flicker.
            float flicker = 0.75f + 0.25f * Mathf.Sin((float)Time.GetTicksMsec() / 60f + col);
            DrawRect(rect, FireColour * new Color(1, 1, 1, flicker));
        }
    }

    /// <summary>The wall of light, its bright right edge on the front, its top on the grid's top; frames loop every 80 ms.</summary>
    private void DrawHolyWave(HolyWaveState wave)
    {
        // Time.GetTicksMsec is milliseconds since the game started; the frame follows the clock, so the wave keeps
        // animating without this node counting time in _Process.
        int frame = (int)(Time.GetTicksMsec() / 1000.0 / WaveFrameSeconds) % EffectSprites.WaveFrames;
        float frontX = CombatLayout.Origin.X + (float)(wave.Front + 0.5) * CombatLayout.SquareWidth;
        DrawTexture(EffectSprites.HolyWaveFrame(frame), new Vector2(frontX - EffectSprites.WaveFrameSize.X, CombatLayout.Origin.Y));
    }
}
