using Godot;

namespace Quest.UI.Combat.Hud;

/// <summary>
/// A 7 by 7 square in a party frame that fills from the bottom while an ability recharges and lights up when
/// it is ready. A TextureProgressBar draws Under (the dark square), then Progress cut to the value (the fill),
/// then Over (the border) on top; the Tint* colours turn the white fill and border teal.
/// </summary>
public partial class ReadyPip : TextureProgressBar
{
    public static ReadyPip Make(Vector2 topLeft) => new()
    {
        TextureUnder = UiArt.Texture("pip_back"),
        TextureProgress = UiArt.Texture("pip_fill"),
        TextureOver = UiArt.Texture("pip_frame"),
        FillMode = (int)FillModeEnum.BottomToTop,
        MinValue = 0,
        MaxValue = 1,
        Step = 0,
        Position = topLeft,
        MouseFilter = MouseFilterEnum.Ignore,
    };

    /// <summary>readyShare: 0 just used, 1 ready (see AbilitySlot.ReadyShare).</summary>
    public void Show(double readyShare)
    {
        bool ready = readyShare >= 1;
        Value = readyShare;
        TintProgress = ready ? Ui.Accent : Ui.AccentDim;
        TintOver = ready ? Ui.AccentBright : Ui.AccentDim;
    }
}
