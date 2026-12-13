using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Combat;
using Quest.UI.Combat.Hud;

namespace Quest.UI.Combat;

/// <summary>
/// The combat HUD: a frame per hero along the top (PartyFrame); along the bottom the local player's hero
/// (PlayerPanel), their three abilities (AbilitySlot), the fight and wave (FightInfo) and a controls hint;
/// and a big banner for wave starts (WaveBanner). Each piece is a small node in the Hud folder that builds
/// itself once and updates its values from each snapshot.
/// HUD means "heads-up display": the information drawn over the game. It lives on its own CanvasLayer
/// (see CombatScreen), so it stays on top and doesn't move with the game world.
/// It is a Control because it belongs to the UI: anchors make it fill the screen.
/// </summary>
public partial class CombatHud : Control
{
    private readonly List<PartyFrame> _party = new();
    private readonly AbilitySlot[] _abilities = new AbilitySlot[3];
    private PlayerPanel _player;
    private FightInfo _fight;
    private Label _debug;
    private WaveBanner _banner;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        // The HUD covers the whole screen but shouldn't eat mouse clicks meant for what's underneath.
        MouseFilter = MouseFilterEnum.Ignore;
        _player = Add(PlayerPanel.Make());
        for (int slot = 0; slot < 3; slot++) _abilities[slot] = Add(AbilitySlot.Make(slot));
        _fight = Add(FightInfo.Make("Fight"));
        Add(Ui.Line(0, BottomBar.HintBaseline, 480, Ui.Dim, HorizontalAlignment.Center)).Text = FightInfo.ControlsHint();
        _debug = Add(Ui.Line(42, 228, 400, Ui.Dim));
        _banner = Add(new WaveBanner());
    }

    private T Add<T>(T node) where T : Node
    {
        AddChild(node);
        return node;
    }

    /// <summary>The debug tools' status line, shown just above the bottom panels.</summary>
    public string DebugLine
    {
        set => _debug.Text = value;
    }

    /// <summary>"Fight 1", "Boss fight"...: set by CombatScreen from the fight's key.</summary>
    public string FightTitle
    {
        set => _fight.Title = value;
    }

    public void ShowBanner(string text) => _banner.Show(text);

    public void Show(CombatSnapshot snapshot, int localPlayer)
    {
        ShowParty(snapshot, localPlayer);
        var mine = snapshot.Heroes.FirstOrDefault(h => h.PlayerId == localPlayer);
        _player.Visible = mine != null;
        foreach (var slot in _abilities) slot.Visible = mine != null;
        if (mine != null)
        {
            _player.Show(mine);
            foreach (var slot in _abilities) slot.Show(mine);
        }
        _fight.Show(snapshot);
    }

    /// <summary>One frame per hero; frames are added when heroes join (F6) and hidden when they leave.</summary>
    private void ShowParty(CombatSnapshot snapshot, int localPlayer)
    {
        while (_party.Count < snapshot.Heroes.Count) _party.Add(Add(PartyFrame.Make(_party.Count)));
        for (int i = 0; i < _party.Count; i++)
        {
            _party[i].Visible = i < snapshot.Heroes.Count;
            if (_party[i].Visible) _party[i].Show(snapshot.Heroes[i], snapshot.Heroes[i].PlayerId == localPlayer);
        }
    }
}
