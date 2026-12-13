using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>Bottom right: which fight this is, the clock, the wave and the next one, enemies left and the boss's HP.</summary>
/// Like the other HUD pieces it is a static helper: CombatHud's _Draw passes itself in as the CanvasItem to draw
/// on (see AbilityBar for how that works). Everything it shows comes from the latest CombatSnapshot, the
/// read-only copy of the fight that screens draw from, so online clients see the same as the host.
public static class FightInfo
{
    public static void Draw(CanvasItem ci, CombatSnapshot snapshot, string fightTitle)
    {
        var rect = BottomBar.FightPanel;
        Ui.DrawPanel(ci, rect);
        var at = rect.Position + new Vector2(4, 0);
        float right = rect.Size.X - 8;
        Ui.DrawText(ci, at + new Vector2(0, 8), fightTitle, Ui.Small, Ui.Accent);
        DrawRight(ci, at + new Vector2(right, 8), $"{snapshot.Time:0}s", Ui.Dim);
        Ui.DrawText(ci, at + new Vector2(0, 17), WaveText(snapshot), Ui.Small, Ui.Text);
        int left = snapshot.Enemies.Count(e => e.Hp > 0);
        DrawRight(ci, at + new Vector2(right, 17), $"Enemies {left}", left > 0 ? Ui.Text : Ui.Dim);
        DrawBoss(ci, snapshot, at + new Vector2(0, 21), right);
    }

    private static string WaveText(CombatSnapshot snapshot)
    {
        if (snapshot.Wave == 0) return "Get ready";
        string text = $"Wave {snapshot.Wave}/{snapshot.WaveCount}";
        return snapshot.NextWaveIn > 0 ? text + $"  next {snapshot.NextWaveIn:0}s" : text;
    }

    /// <summary>The boss's HP as a wide bar on the last line, while he's on the field.</summary>
    private static void DrawBoss(CanvasItem ci, CombatSnapshot snapshot, Vector2 topLeft, float width)
    {
        var boss = snapshot.Enemies.FirstOrDefault(e => e.IsBoss && e.Hp > 0);
        if (boss == null) return;
        Bars.Draw(ci, topLeft + new Vector2(0, 2), width - 40, 3, boss.Hp / boss.MaxHp, Ui.Bad);
        DrawRight(ci, topLeft + new Vector2(width, 6), HudText.Hp(boss.Hp, boss.MaxHp), Ui.Gold);
    }

    // Right-aligned text: measure the string in the pixel font, then start that many pixels left of the edge.
    private static void DrawRight(CanvasItem ci, Vector2 rightBaseline, string text, Color colour) =>
        Ui.DrawText(ci, rightBaseline - new Vector2(Ui.TextWidth(text, Ui.Small), 0), text, Ui.Small, colour);

    /// <summary>One line of controls under the panels, with the keys read from the (remappable) input map.</summary>
    // Ui.KeyName looks up which key is bound to an input action (Godot's InputMap), so the hint stays right if
    // the controls are ever remapped.
    public static void DrawControlsHint(CanvasItem ci)
    {
        string move = Ui.KeyName("move_up") + Ui.KeyName("move_left") + Ui.KeyName("move_down") + Ui.KeyName("move_right");
        string text = $"{move} move   {Ui.KeyName("basic")} basic   {Ui.KeyName("skill")} skill   {Ui.KeyName("ult")} ult" +
                      $"   parry: type the arrows   {Ui.KeyName("debug_switch_hero")} switch hero";
        Ui.DrawTextCentred(ci, new Vector2(240, BottomBar.HintBaseline), text, Ui.Small, Ui.Dim);
    }
}
