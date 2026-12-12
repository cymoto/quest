using System;
using Godot;
using Quest.Autoload;
using Quest.Core;

namespace Quest.UI;

/// <summary>
/// One class on the class select screen: idle sprite, stats and abilities. Greyed out with the holder's
/// name when another player picked it; highlighted when it is yours.
/// A PanelContainer draws a background box (a StyleBox) and lays its one child out inside it.
/// </summary>
public partial class ClassCard : PanelContainer
{

    private Label _status;
    private StyleBoxFlat _style;

    public string ClassKey { get; private set; }
    public event Action<string> Picked;

    public static ClassCard Make(string classKey)
    {
        var card = new ClassCard { ClassKey = classKey, CustomMinimumSize = new Vector2(112, 196) };
        card.Build();
        return card;
    }

    private void Build()
    {
        // Its own copy of the shared box style, so this card's border can light up when it is picked.
        _style = QuestTheme.Box(Ui.Panel, Ui.AccentDim, padX: 4, padY: 4);
        AddThemeStyleboxOverride("panel", _style);
        var box = new VBoxContainer();
        AddChild(box);
        box.AddChild(Ui.Label(HeroClasses.DisplayName(ClassKey), Ui.Large, Ui.Accent));
        box.AddChild(SpriteBox());
        box.AddChild(Ui.Label(StatText(), Ui.Small, Ui.Dim));
        foreach (var line in ClassInfo.AbilityLines(ClassKey)) box.AddChild(Wrapped(line));
        _status = Ui.Label("", Ui.Small);
        box.AddChild(_status);
        // GuiInput is a signal every Control sends for mouse and key events over it; we use it to make the
        // whole card clickable without putting a Button on it.
        GuiInput += OnGuiInput;
    }

    private Control SpriteBox()
    {
        // Containers lay out Controls, but a sprite is a Node2D with no size. So it sits inside a plain
        // Control that reserves the space; the sprite is positioned inside it by hand.
        var holder = new Control { CustomMinimumSize = new Vector2(100, 62) };
        var sprite = SpriteLibrary.MakeSprite(ClassKey);
        sprite.Scale = new Vector2(2, 2);
        sprite.Position = new Vector2(50, 60);
        holder.AddChild(sprite);
        return holder;
    }

    private string StatText()
    {
        var stats = HeroClasses.BaseStats(Tuning.Data, ClassKey);
        var maxHp = new StatRules(Tuning.Data).MaxHp(HeroClasses.BaseHp(Tuning.Data, ClassKey), stats.FAI);
        return $"HP {maxHp:0}\n{ClassInfo.StatLine(stats)}";
    }

    private static Label Wrapped(string text)
    {
        var label = Ui.Label(text, Ui.Small);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(104, 0);
        return label;
    }

    private void OnGuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) Picked?.Invoke(ClassKey);
    }

    /// <summary>Shows who holds this class.</summary>
    public void ShowHolder(LobbyPlayer holder, int localPlayerId)
    {
        bool mine = holder?.PlayerId == localPlayerId;
        _style.BgColor = mine ? Ui.PanelLight : holder == null ? Ui.Panel : Ui.Background;
        _style.BorderColor = mine ? Ui.AccentBright : Ui.AccentDim;
        int border = mine ? 2 : 1;
        _style.BorderWidthLeft = _style.BorderWidthTop = _style.BorderWidthRight = _style.BorderWidthBottom = border;
        // Modulate tints this node and all its children (here: greys out a taken card).
        Modulate = holder != null && !mine ? new Color(0.55f, 0.55f, 0.55f) : Colors.White;
        _status.Text = holder == null ? "Free: click to pick" : $"{holder.Name}{(holder.Locked ? " (locked)" : "")}";
    }
}
