using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>
/// The strip along the top of the combat screen: one framed box per hero with their portrait, name, HP and
/// shield bars, the class's own meter (faith, cannon) or status, and two pips showing whether skill and ult
/// are ready.
/// These are static drawing helpers called from CombatHud._Draw with the HUD node as the canvas.
/// "Called from _Draw" matters: Godot only lets a node draw inside its own _Draw callback (which runs when the
/// node asks with QueueRedraw; CombatHud does for every new snapshot), so these helpers never keep state between frames.
/// </summary>
public static class PartyFrames
{
    public const float Top = 1;
    public const float Height = 35;
    private const float Width = 117;
    private const float Gap = 2;
    private const float BarWidth = 48;
    // Everything but the portrait starts this far in from the frame's left edge.
    private const float TextLeft = HeroPortrait.BoxSize + 6;

    public static void Draw(CanvasItem ci, CombatSnapshot snapshot, int localPlayer)
    {
        for (int i = 0; i < snapshot.Heroes.Count; i++)
            DrawFrame(ci, snapshot.Heroes[i], FrameRect(i), snapshot.Heroes[i].PlayerId == localPlayer);
    }

    private static Rect2 FrameRect(int index) => new(2 + index * (Width + Gap), Top, Width, Height);

    private static void DrawFrame(CanvasItem ci, HeroState hero, Rect2 rect, bool isLocal)
    {
        var frame = isLocal ? Ui.Accent : Ui.AccentDim;
        Ui.DrawPanel(ci, rect, frame);
        float portraitTop = (Height - HeroPortrait.BoxSize) / 2;
        HeroPortrait.Draw(ci, hero.ClassKey, rect.Position + new Vector2(3, portraitTop), frame, hero.Down);
        var at = rect.Position + new Vector2(TextLeft, 0);
        // The ready pips sit at the right end of the name line, so the bars below get the full width.
        float pipsWidth = 20;
        DrawNameLine(ci, hero, at, rect.Size.X - TextLeft - 4 - pipsWidth, isLocal);
        DrawHpAndShield(ci, hero, at + new Vector2(0, 11));
        DrawClassLine(ci, hero, at + new Vector2(0, 23));
        DrawReadyPips(ci, hero, new Vector2(rect.End.X - 4, rect.Position.Y + 3));
    }

    private static void DrawNameLine(CanvasItem ci, HeroState hero, Vector2 at, float width, bool isLocal)
    {
        var colour = hero.Down ? Ui.Bad : isLocal ? Ui.AccentBright : Ui.Text;
        Ui.DrawText(ci, at + new Vector2(0, 8), HudText.ClassName(hero), Ui.Small, colour);
        string tag = isLocal ? "YOU" : hero.PlayerControlled ? $"P{hero.PlayerId}" : "idle";
        Ui.DrawText(ci, at + new Vector2(width - Ui.TextWidth(tag, Ui.Small), 8), tag, Ui.Small, isLocal ? Ui.Accent : Ui.Dim);
    }

    private static void DrawHpAndShield(CanvasItem ci, HeroState hero, Vector2 topLeft)
    {
        double share = hero.Hp / hero.MaxHp;
        Bars.DrawWithText(ci, topLeft, BarWidth, 4, share, Bars.HpColour(share), HudText.Hp(hero.Hp, hero.MaxHp), Ui.Text);
        if (hero.Shield <= 0) return;
        Bars.DrawWithText(ci, topLeft + new Vector2(0, 6), BarWidth, 2, hero.Shield / hero.MaxHp, Ui.Shield,
                          $"+{hero.Shield:0}", Ui.Shield);
    }

    /// <summary>The Cleric's faith meter, else the hero's status word (down, reloading, slowed...).</summary>
    private static void DrawClassLine(CanvasItem ci, HeroState hero, Vector2 topLeft)
    {
        if (hero.Faith != null && !hero.Down)
        {
            Bars.DrawWithText(ci, topLeft, BarWidth - 8, 3, hero.Faith.Value / hero.FaithMax, Ui.Gold, $"Faith {hero.Faith:0}", Ui.Gold);
            return;
        }
        string status = HudText.Status(hero);
        if (hero.Loaded == true && status == "") status = "Cannon loaded";
        Ui.DrawText(ci, topLeft + new Vector2(0, 6), status, Ui.Small, StatusColour(hero));
    }

    private static Color StatusColour(HeroState hero) =>
        hero.Down || hero.Loaded == false ? Ui.Bad : hero.Slowed ? Ui.Shield : hero.Loaded == true ? Ui.Good : Ui.Text;

    /// <summary>Two small squares, skill then ult: bright teal when ready, filling up while they recharge.</summary>
    private static void DrawReadyPips(CanvasItem ci, HeroState hero, Vector2 rightTop)
    {
        for (int slot = 1; slot <= 2; slot++)
        {
            // Skill sits 16 pixels left of the right edge, ult 7: two 7-pixel squares with a gap.
            var box = new Rect2(rightTop + new Vector2(-(3 - slot) * 9 + 2, 0), new Vector2(7, 7));
            DrawPip(ci, box, AbilityBar.ReadyShare(hero, slot));
        }
    }

    // DrawRect(rect, colour) fills a rectangle; DrawRect(rect, colour, false, 1) draws only its 1-pixel outline.
    // Grow(-0.5f) shrinks the box by half a pixel so the outline lands exactly on the pixel grid.
    private static void DrawPip(CanvasItem ci, Rect2 box, double readyShare)
    {
        ci.DrawRect(box, Ui.Background);
        float filled = (float)readyShare * box.Size.Y;
        ci.DrawRect(new Rect2(box.Position.X, box.End.Y - filled, box.Size.X, filled), readyShare >= 1 ? Ui.Accent : Ui.AccentDim);
        ci.DrawRect(box.Grow(-0.5f), readyShare >= 1 ? Ui.AccentBright : Ui.AccentDim, false, 1);
    }
}
