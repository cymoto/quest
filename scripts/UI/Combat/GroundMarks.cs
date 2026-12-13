using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// What lies on the floor of the fight, drawn under every unit: blinking warning squares before a telegraphed
/// attack, the Mountain King's rubble, and the violet links that tie the bone lich to her soul crystals.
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
    private const string LichSheet = "bone_lich";
    private const string CrystalSheet = "soul_crystal";

    private List<DangerTileState> _danger = new();
    private List<DangerTileState> _rubble = new();
    private List<EnemyState> _enemies = new();

    public void Show(CombatSnapshot snapshot)
    {
        _danger = snapshot.DangerTiles;
        _rubble = snapshot.Rubble;
        _enemies = snapshot.Enemies;
        // QueueRedraw asks Godot to call _Draw again this frame with the new marks.
        QueueRedraw();
    }

    // Online, snapshots can arrive less often than frames; keep redrawing so the warnings still blink smoothly.
    public override void _Process(double delta)
    {
        if (_danger.Count > 0 || _rubble.Count > 0) QueueRedraw();
    }

    public override void _Draw()
    {
        foreach (var rubble in _rubble) DrawRubble(rubble);
        DrawCrystalLinks();
        // Several warnings can mark one square (a slam and a boulder); one blinking tile is enough.
        foreach (var tile in _danger.GroupBy(t => (t.Row, t.Col)).Select(g => g.MinBy(t => t.TimeLeft))) DrawDangerTile(tile);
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
        var lich = _enemies.FirstOrDefault(e => e.Sheet == LichSheet);
        if (lich == null) return;
        var lichChest = CombatLayout.Feet(lich.Row, lich.Col) - new Vector2(0, 20 * (float)lich.DrawScale);
        foreach (var crystal in _enemies.Where(e => e.Sheet == CrystalSheet))
            DrawLine(CombatLayout.Feet(crystal.Row, crystal.Col) - new Vector2(0, 10), lichChest, CrystalLink, 1);
    }
}
