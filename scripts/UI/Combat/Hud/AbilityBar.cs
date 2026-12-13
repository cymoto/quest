using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>
/// The local player's three abilities as boxes along the bottom: key, ability name, and either "READY" with a
/// bright teal border or the seconds left with the box filling up as it recharges.
/// </summary>
/// How the HUD draws (true of every file in this folder): Godot has no "HUD widget" here; instead the CombatHud
/// node overrides _Draw(), Godot's hook for custom drawing, and calls these static helpers with itself as the
/// CanvasItem. A CanvasItem is any 2D thing Godot can draw on, and its Draw* methods (DrawRect, DrawString...)
/// queue shapes for this frame. Positions are Vector2 pixels from the top-left of the 480x270 game screen, with y
/// growing downwards; a Rect2 is a position plus a size.
public static class AbilityBar
{
    // The input action names (set up in Project Settings > Input Map) for the three slots, so the key labels follow
    // whatever keys the player has bound.
    private static readonly string[] Actions = { "basic", "skill", "ult" };
    private static readonly Vector2 SlotSize = new(52, BottomBar.Height);
    private const float Gap = 2;

    public static void Draw(CanvasItem ci, HeroState hero)
    {
        for (int slot = 0; slot < 3; slot++)
            DrawSlot(ci, hero, slot, new Rect2(BottomBar.AbilitiesAt + new Vector2(slot * (SlotSize.X + Gap), 0), SlotSize));
    }

    /// <summary>0 just used, 1 ready. Down heroes have nothing ready; a Pirate's empty cannon isn't ready.</summary>
    public static double ReadyShare(HeroState hero, int slot)
    {
        if (hero.Down) return 0;
        if (slot == 0 && hero.Loaded == false) return 0;
        // Clamp to 0.99 so a nearly-recharged ability never looks READY a frame early.
        double left = hero.CooldownLeft[slot], length = hero.CooldownLength[slot];
        if (left <= 0 || length <= 0) return 1;
        return Mathf.Clamp(1 - left / length, 0, 0.99);
    }

    private static void DrawSlot(CanvasItem ci, HeroState hero, int slot, Rect2 box)
    {
        double ready = ReadyShare(hero, slot);
        Ui.DrawPanel(ci, box, ready >= 1 ? Ui.Accent : Ui.AccentDim);
        DrawRechargeFill(ci, box, ready);
        Ui.DrawText(ci, box.Position + new Vector2(3, 8), Ui.KeyName(Actions[slot]), Ui.Small, ready >= 1 ? Ui.AccentBright : Ui.Dim);
        string name = ClassInfo.AbilityName(hero.ClassKey, slot);
        Ui.DrawTextCentred(ci, box.Position + new Vector2(box.Size.X / 2, 17), name, Ui.Small, Ui.Text);
        Ui.DrawTextCentred(ci, box.Position + new Vector2(box.Size.X / 2, 26), StateText(hero, slot, ready), Ui.Small, StateColour(ready));
        if (slot == 1 && hero.ChargeSeconds >= 0) DrawCharge(ci, box, hero.ChargeSeconds / hero.ChargeMax);
    }

    /// <summary>A dim teal fill rising from the bottom while the ability recharges.</summary>
    private static void DrawRechargeFill(CanvasItem ci, Rect2 box, double ready)
    {
        if (ready >= 1) return;
        float height = (float)ready * (box.Size.Y - 2);
        ci.DrawRect(new Rect2(box.Position.X + 1, box.End.Y - 1 - height, box.Size.X - 2, height), new Color(Ui.AccentDim, 0.45f));
    }

    private static string StateText(HeroState hero, int slot, double ready)
    {
        if (hero.Down) return "down";
        if (slot == 0 && hero.Loaded == false) return "empty";
        if (slot == 2 && hero.Faith != null) return $"faith {hero.Faith:0}";
        return ready >= 1 ? "READY" : HudText.Seconds(hero.CooldownLeft[slot]);
    }

    private static Color StateColour(double ready) => ready >= 1 ? Ui.Accent : Ui.Dim;

    /// <summary>The Cleric's holy arrow charge: a gold line along the top of the skill box.</summary>
    private static void DrawCharge(CanvasItem ci, Rect2 box, double share) =>
        Bars.Draw(ci, box.Position + new Vector2(2, 2), box.Size.X - 4, 2, share, Ui.Gold);
}
