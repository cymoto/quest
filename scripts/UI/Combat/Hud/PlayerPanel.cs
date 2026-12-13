using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>Bottom left: the local player's hero in more detail (bigger HP bar, shield, faith or cannon).</summary>
/// A static helper drawn from CombatHud's _Draw like the rest of the HUD (see AbilityBar for how Godot's
/// custom drawing works). It only reads the HeroState snapshot, never the live fight.
public static class PlayerPanel
{
    private const float BarWidth = 90;

    public static void Draw(CanvasItem ci, HeroState hero)
    {
        var rect = BottomBar.PlayerPanel;
        Ui.DrawPanel(ci, rect, hero.Down ? Ui.Bad : Ui.Accent);
        var at = rect.Position + new Vector2(4, 0);
        Ui.DrawText(ci, at + new Vector2(0, 8), HudText.ClassName(hero), Ui.Small, Ui.AccentBright);
        DrawStatus(ci, hero, at + new Vector2(rect.Size.X - 8, 8));
        double share = hero.Hp / hero.MaxHp;
        Bars.DrawWithText(ci, at + new Vector2(0, 11), BarWidth, 5, share, Bars.HpColour(share), HudText.Hp(hero.Hp, hero.MaxHp), Ui.Text);
        DrawSecondLine(ci, hero, at + new Vector2(0, 21));
    }

    private static void DrawStatus(CanvasItem ci, HeroState hero, Vector2 rightBaseline)
    {
        string status = HudText.Status(hero);
        Ui.DrawText(ci, rightBaseline - new Vector2(Ui.TextWidth(status, Ui.Small), 0), status, Ui.Small, hero.Down ? Ui.Bad : Ui.Dim);
    }

    /// <summary>Shield if any, then faith for the Cleric or the cannon for the Pirate.</summary>
    private static void DrawSecondLine(CanvasItem ci, HeroState hero, Vector2 topLeft)
    {
        if (hero.Shield > 0)
            Bars.DrawWithText(ci, topLeft, 40, 3, hero.Shield / hero.MaxHp, Ui.Shield, $"+{hero.Shield:0}", Ui.Shield);
        var right = topLeft + new Vector2(70, 0);
        if (hero.Faith != null)
            Bars.DrawWithText(ci, right, 30, 3, hero.Faith.Value / hero.FaithMax, Ui.Gold, $"{hero.Faith:0}", Ui.Gold);
        else if (hero.Loaded != null)
            Ui.DrawText(ci, right + new Vector2(0, 5), hero.Loaded == true ? "Loaded" : "Empty", Ui.Small, hero.Loaded == true ? Ui.Good : Ui.Bad);
    }
}
