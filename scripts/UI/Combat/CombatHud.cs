using System.Linq;
using Godot;
using Quest.Combat;
using Quest.UI.Combat.Hud;

namespace Quest.UI.Combat;

/// <summary>
/// The combat HUD: a frame per hero along the top (PartyFrames); along the bottom the local player's hero
/// (PlayerPanel), their three abilities (AbilityBar), the fight and wave (FightInfo) and a controls hint;
/// and a big banner for wave starts. Each piece is a small static drawer in the Hud folder; this node only
/// decides what to draw.
/// HUD means "heads-up display": the information drawn over the game. It lives on its own CanvasLayer
/// (see CombatScreen), so it stays on top and doesn't move with the game world.
/// </summary>
/// It is a Control rather than a Node2D because it belongs to the UI: it fills the screen with anchors and is
/// drawn over the game. It draws everything itself in _Draw instead of using Label nodes, which keeps a dense,
/// fast-changing HUD in a few small files.
public partial class CombatHud : Control
{
    private const double BannerSeconds = 1.6;

    private CombatSnapshot _snapshot;
    private int _localPlayer;
    private string _banner = "";
    private double _bannerLeft;

    public string DebugLine { get; set; } = "";
    /// <summary>"Fight 1", "Boss fight"...: set by CombatScreen from the fight's key.</summary>
    public string FightTitle { get; set; } = "Fight";

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        // The HUD covers the whole screen but shouldn't eat mouse clicks meant for what's underneath.
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public void Show(CombatSnapshot snapshot, int localPlayer)
    {
        _snapshot = snapshot;
        _localPlayer = localPlayer;
        // QueueRedraw asks Godot to call _Draw again this frame; without it the last drawing stays on screen.
        QueueRedraw();
    }

    public void ShowBanner(string text)
    {
        _banner = text;
        _bannerLeft = BannerSeconds;
    }

    // _Process runs every frame. delta is the seconds since the last frame, so counting a timer down by delta
    // makes it last the same real time at any frame rate: the banner fades after 1.6 s.
    public override void _Process(double delta)
    {
        if (_bannerLeft > 0) _bannerLeft -= delta;
    }

    public override void _Draw()
    {
        if (_snapshot == null) return;
        PartyFrames.Draw(this, _snapshot, _localPlayer);
        var mine = _snapshot.Heroes.FirstOrDefault(h => h.PlayerId == _localPlayer);
        if (mine != null)
        {
            PlayerPanel.Draw(this, mine);
            AbilityBar.Draw(this, mine);
        }
        FightInfo.Draw(this, _snapshot, FightTitle);
        FightInfo.DrawControlsHint(this);
        if (_bannerLeft > 0) DrawBanner();
        Ui.DrawText(this, new Vector2(42, 228), DebugLine, Ui.Small, Ui.Dim);
    }

    /// <summary>The wave banner in a teal-bordered box across the middle, fading out over its last second.</summary>
    private void DrawBanner()
    {
        float alpha = (float)Mathf.Min(1, _bannerLeft);
        float width = Ui.TextWidth(_banner, Ui.Title) + 24;
        var box = new Rect2(240 - width / 2, 118, width, 30);
        DrawRect(box, new Color(Ui.Background, 0.85f * alpha));
        DrawRect(box.Grow(-0.5f), new Color(Ui.Accent, alpha), false, 1);
        Ui.DrawTextCentred(this, new Vector2(240, 140), _banner, Ui.Title, new Color(Ui.AccentBright, alpha));
    }
}
