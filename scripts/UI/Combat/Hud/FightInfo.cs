using System.Linq;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat.Hud;

/// <summary>Bottom right: which fight this is, the clock, the wave and the next one, enemies left and the boss's HP.</summary>
/// Built once from a box, labels and a bar; Show only changes their values (see PartyFrame). Everything comes from
/// the latest CombatSnapshot, the read-only copy of the fight that screens draw from, so online clients see the
/// same as the host.
public partial class FightInfo : Control
{
    private const float BossTextWidth = 40;

    private Label _title;
    private Label _clock;
    private Label _wave;
    private Label _enemies;
    private Meter _bossBar;
    private Label _bossHp;

    public static FightInfo Make(string fightTitle)
    {
        var rect = BottomBar.FightPanel;
        var info = new FightInfo { Position = rect.Position, Size = rect.Size, MouseFilter = MouseFilterEnum.Ignore };
        info.Build();
        info._title.Text = fightTitle;
        return info;
    }

    private void Build()
    {
        float inner = Size.X - 8;
        AddChild(UiArt.Box("box_panel", new Rect2(Vector2.Zero, Size)));
        _title = Add(Ui.Line(4, 8, inner, Ui.Accent));
        _clock = Add(Ui.Line(4, 8, inner, Ui.Dim, HorizontalAlignment.Right));
        _wave = Add(Ui.Line(4, 17, inner, Ui.Text));
        _enemies = Add(Ui.Line(4, 17, inner, Ui.Text, HorizontalAlignment.Right));
        _bossBar = Add(Meter.Make(new Vector2(4, 23), new Vector2(inner - BossTextWidth, 3), Ui.Bad));
        _bossHp = Add(Ui.Line(4, 27, inner, Ui.Gold, HorizontalAlignment.Right));
    }

    private T Add<T>(T node) where T : Node
    {
        AddChild(node);
        return node;
    }

    public string Title
    {
        set => _title.Text = value;
    }

    public void Show(CombatSnapshot snapshot)
    {
        _clock.Text = $"{snapshot.Time:0}s";
        _wave.Text = WaveText(snapshot);
        int left = snapshot.Enemies.Count(e => e.Hp > 0);
        _enemies.Text = $"Enemies {left}";
        Ui.SetColour(_enemies, left > 0 ? Ui.Text : Ui.Dim);
        ShowBoss(snapshot);
    }

    private static string WaveText(CombatSnapshot snapshot)
    {
        if (snapshot.Wave == 0) return "Get ready";
        string text = $"Wave {snapshot.Wave}/{snapshot.WaveCount}";
        return snapshot.NextWaveIn > 0 ? text + $"  next {snapshot.NextWaveIn:0}s" : text;
    }

    /// <summary>The boss's HP as a wide bar on the last line, while he's on the field.</summary>
    private void ShowBoss(CombatSnapshot snapshot)
    {
        var boss = snapshot.Enemies.FirstOrDefault(e => e.IsBoss && e.Hp > 0);
        _bossBar.Visible = _bossHp.Visible = boss != null;
        if (boss == null) return;
        _bossBar.Share = boss.Hp / boss.MaxHp;
        _bossHp.Text = HudText.Hp(boss.Hp, boss.MaxHp);
    }

    /// <summary>
    /// The line of controls under the panels, with the keys read from the input map. Ui.KeyName looks up which
    /// key is bound to an input action (Godot's InputMap), so the hint stays right if the controls are remapped.
    /// </summary>
    public static string ControlsHint()
    {
        string move = Ui.KeyName("move_up") + Ui.KeyName("move_left") + Ui.KeyName("move_down") + Ui.KeyName("move_right");
        return $"{move} move   {Ui.KeyName("basic")} basic   {Ui.KeyName("skill")} skill   {Ui.KeyName("ult")} ult" +
               $"   parry: type the arrows   {Ui.KeyName("debug_switch_hero")} switch hero";
    }
}
