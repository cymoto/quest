using System.Linq;
using Godot;
using Quest.Combat;
using Quest.Core;

namespace Quest.UI.Combat;

/// <summary>
/// The combat HUD: wave counter, a frame per hero along the top, the local player's three abilities
/// with cooldown rings along the bottom, and a big banner for wave starts.
/// HUD means "heads-up display": the information drawn over the game. It lives on its own CanvasLayer
/// (see CombatScreen), so it stays on top and doesn't move with the game world.
/// </summary>
public partial class CombatHud : Control
{
    private static readonly string[] SlotNames = { "Basic", "Skill", "Ult" };
    private static readonly string[] SlotKeys = { "J", "K", "L" };
    private const float FrameWidth = 100;
    private const double BannerSeconds = 1.6;

    private CombatSnapshot _snapshot;
    private int _localPlayer;
    private string _banner = "";
    private double _bannerLeft;

    public string DebugLine { get; set; } = "";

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
        QueueRedraw();
    }

    public void ShowBanner(string text)
    {
        _banner = text;
        _bannerLeft = BannerSeconds;
    }

    // Counting a timer down by delta (seconds since last frame) each frame: the banner fades after 1.6 s.
    public override void _Process(double delta)
    {
        if (_bannerLeft > 0) _bannerLeft -= delta;
    }

    public override void _Draw()
    {
        if (_snapshot == null) return;
        DrawWaveCounter();
        for (int i = 0; i < _snapshot.Heroes.Count; i++) DrawHeroFrame(_snapshot.Heroes[i], i);
        var mine = _snapshot.Heroes.FirstOrDefault(h => h.PlayerId == _localPlayer);
        if (mine != null) DrawAbilityBar(mine);
        if (_bannerLeft > 0) DrawBanner();
        Ui.DrawText(this, new Vector2(4, 268), DebugLine, Ui.Small, Ui.Dim);
    }

    private void DrawWaveCounter()
    {
        string text = _snapshot.Wave == 0 ? "Get ready" : $"Wave {_snapshot.Wave}/{_snapshot.WaveCount}";
        if (_snapshot.NextWaveIn > 0 && _snapshot.Wave > 0) text += $"  next in {_snapshot.NextWaveIn:0}s";
        Ui.DrawText(this, new Vector2(406, 10), text, Ui.Small, Ui.Text);
        Ui.DrawText(this, new Vector2(406, 19), $"{_snapshot.Time:0}s", Ui.Small, Ui.Dim);
    }

    private void DrawHeroFrame(HeroState hero, int index)
    {
        var at = new Vector2(4 + index * FrameWidth, 3);
        var nameColour = hero.PlayerId == _localPlayer ? Ui.Gold : Ui.Text;
        string name = HeroClasses.DisplayName(hero.ClassKey) + (hero.Down ? " (down)" : "");
        Ui.DrawText(this, at + new Vector2(0, 7), name, Ui.Small, hero.Down ? Ui.Bad : nameColour);
        double share = hero.Hp / hero.MaxHp;
        Bars.Draw(this, at + new Vector2(0, 10), 70, 4, share, Bars.HpColour(share));
        Ui.DrawText(this, at + new Vector2(72, 14), $"{hero.Hp:0}/{hero.MaxHp:0}", Ui.Small, Ui.Dim);
        if (hero.Shield > 0) Bars.Draw(this, at + new Vector2(0, 15), 70, 2, hero.Shield / hero.MaxHp, Ui.Shield);
        if (hero.Loaded != null) DrawLoadedMarker(hero, at + new Vector2(0, 26));
        if (hero.Faith != null) DrawFaithMeter(hero, at + new Vector2(0, 19));
    }

    /// <summary>The Cleric's faith: filled by holy arrow hits, emptied by her heal.</summary>
    private void DrawFaithMeter(HeroState hero, Vector2 topLeft)
    {
        Bars.Draw(this, topLeft, 70, 3, hero.Faith.Value / hero.FaithMax, Ui.Gold);
        Ui.DrawText(this, topLeft + new Vector2(72, 4), $"Faith {hero.Faith:0}", Ui.Small, Ui.Gold);
        if (hero.ChargeSeconds >= 0)
            Ui.DrawText(this, topLeft + new Vector2(0, 11), $"Praying {hero.ChargeSeconds:0.0}s", Ui.Small, Ui.Text);
    }

    private void DrawLoadedMarker(HeroState hero, Vector2 baseline)
    {
        string text = hero.Loaded == true ? "Cannon loaded" : hero.BusyProgress >= 0 ? "Reloading..." : "Cannon empty (K)";
        Ui.DrawText(this, baseline, text, Ui.Small, hero.Loaded == true ? Ui.Good : Ui.Bad);
    }

    private void DrawAbilityBar(HeroState hero)
    {
        for (int slot = 0; slot < 3; slot++)
        {
            var centre = new Vector2(190 + slot * 50, 251);
            DrawAbility(hero, slot, centre);
        }
    }

    private void DrawAbility(HeroState hero, int slot, Vector2 centre)
    {
        const float radius = 11;
        double left = hero.CooldownLeft[slot], length = hero.CooldownLength[slot];
        bool ready = left <= 0 && !hero.Down;
        DrawCircle(centre, radius, ready ? new Color(0.2f, 0.35f, 0.2f) : new Color(0.15f, 0.15f, 0.2f));
        // DrawArc angles are radians starting from the right (+X) and turning clockwise on screen;
        // -Pi/2 is straight up, and Tau (2*Pi) is a full circle.
        if (!ready && length > 0)
            DrawArc(centre, radius - 1, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)(1 - left / length), 24, Ui.Gold, 2);
        if (slot == 1 && hero.ChargeSeconds >= 0)
            DrawArc(centre, radius + 2, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)(hero.ChargeSeconds / hero.ChargeMax), 24, Ui.Text, 2);
        Ui.DrawTextCentred(this, centre + new Vector2(0, 3), SlotKeys[slot], Ui.Normal, ready ? Ui.Text : Ui.Dim);
        Ui.DrawTextCentred(this, centre + new Vector2(0, 19), SlotNames[slot], Ui.Small, Ui.Dim);
    }

    private void DrawBanner()
    {
        var colour = new Color(Ui.Gold, (float)Mathf.Min(1, _bannerLeft));
        Ui.DrawTextCentred(this, new Vector2(240, 140), _banner, Ui.Title, colour);
    }
}
