using System;
using Godot;
using Quest.Autoload;
using Quest.Core;

namespace Quest.UI;

/// <summary>
/// One class on the class select screen: idle sprite, stats and abilities. Greyed out with the holder's
/// name when another player picked it; highlighted when it is yours. Clicking it, or pressing J or Enter
/// while it has keyboard focus, "confirms" it (the screen decides whether that picks, locks in or starts).
/// A PanelContainer draws a background box (a StyleBox) and lays its one child out inside it.
/// </summary>
public partial class ClassCard : PanelContainer
{
    /// <summary>Ability lines wrap at this width, inside the card.</summary>
    private const float TextWidth = 104;

    private Label _status;
    private StyleBoxFlat _style;
    private bool _mine;
    private bool _focused;

    public string ClassKey { get; private set; }
    // A plain C# event the class select screen subscribes to; the card only says "I was confirmed" and the screen
    // decides what that means.
    public event Action<string> Confirmed;

    public static ClassCard Make(string classKey)
    {
        // FocusMode.All lets the card take keyboard focus, so WASD or the arrow keys can move between cards.
        // (A PanelContainer normally can't be focused; only things like buttons can.)
        var card = new ClassCard
        {
            ClassKey = classKey, CustomMinimumSize = new Vector2(112, 196), FocusMode = FocusModeEnum.All,
        };
        card.Build();
        return card;
    }

    private void Build()
    {
        // Its own copy of the shared box style, so this card's border can light up when it is picked.
        _style = QuestTheme.Box(Ui.Panel, Ui.AccentDim, padX: 4, padY: 4);
        AddThemeStyleboxOverride("panel", _style);
        var box = new VBoxContainer();
        // "separation" is the gap between a container's children; 1 pixel keeps the tallest card on screen.
        box.AddThemeConstantOverride("separation", 1);
        AddChild(box);
        box.AddChild(TitleRow());
        box.AddChild(SpriteBox());
        box.AddChild(Ui.Label(StatText(), Ui.Small, Ui.Dim));
        foreach (var line in ClassInfo.AbilityLines(ClassKey)) box.AddChild(Ui.Wrapped(line, TextWidth));
        _status = Ui.Label("", Ui.Small);
        box.AddChild(_status);
        // GuiInput is a signal every Control sends for mouse and key events over it; we use it to make the
        // whole card clickable without putting a Button on it.
        GuiInput += OnGuiInput;
        // FocusEntered and FocusExited are signals a Control sends when it gains or loses keyboard focus.
        // A PanelContainer draws no focus outline of its own, so the card lights its border itself.
        FocusEntered += () => SetFocused(true);
        FocusExited += () => SetFocused(false);
    }

    /// <summary>The hero's framed portrait with the class name beside it.</summary>
    private Control TitleRow()
    {
        // An HBoxContainer lays its children out left to right; Alignment centres them vertically in the row.
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        // "separation" is the container's gap between children, in pixels (a theme constant, overridden here only).
        row.AddThemeConstantOverride("separation", 4);
        row.AddChild(PortraitBox());
        var name = Ui.Label(HeroClasses.DisplayName(ClassKey), Ui.Large, Ui.Accent);
        // Size flags say how a child uses the space its container gives it: ShrinkCenter keeps the label its own
        // height and centres it, instead of stretching it to the row's full height.
        name.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        row.AddChild(name);
        return row;
    }

    private Control PortraitBox()
    {
        // A TextureRect is a Control that shows a texture. ExpandMode.IgnoreSize lets us set its size freely,
        // and StretchMode.Scale stretches the 12x12 face to fill it: exactly 2x, so the pixels stay square.
        var face = new TextureRect
        {
            Texture = HeroPortrait.Texture(ClassKey),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.Scale,
            CustomMinimumSize = new Vector2(HeroPortrait.CropSize * HeroPortrait.Scale, HeroPortrait.CropSize * HeroPortrait.Scale),
        };
        var frame = new PanelContainer();
        frame.AddThemeStyleboxOverride("panel", QuestTheme.Box(Ui.Background, Ui.AccentDim, padX: 1, padY: 1));
        frame.AddChild(face);
        return frame;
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
        // Tuning is the autoload that loaded data/tuning.json; every number shown here comes from there.
        var stats = HeroClasses.BaseStats(Tuning.Data, ClassKey);
        var maxHp = new StatRules(Tuning.Data).MaxHp(HeroClasses.BaseHp(Tuning.Data, ClassKey), stats.FAI);
        return $"HP {maxHp:0}\n{ClassInfo.StatLine(stats)}";
    }

    private void OnGuiInput(InputEvent e)
    {
        bool clicked = e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left };
        // "ui_accept" is Godot's built-in confirm action (Enter, Space, and J in this game; see Settings).
        bool confirmed = HasFocus() && e.IsActionPressed("ui_accept");
        if (!clicked && !confirmed) return;
        // AcceptEvent marks the event as used, so the screen's _UnhandledInput doesn't act on it as well.
        AcceptEvent();
        Confirmed?.Invoke(ClassKey);
    }

    private void SetFocused(bool focused)
    {
        _focused = focused;
        ApplyBorder();
    }

    /// <summary>Shows who holds this class.</summary>
    public void ShowHolder(LobbyPlayer holder, int localPlayerId)
    {
        _mine = holder?.PlayerId == localPlayerId;
        _style.BgColor = _mine ? Ui.PanelLight : holder == null ? Ui.Panel : Ui.Background;
        ApplyBorder();
        // Modulate tints this node and all its children (here: greys out a taken card).
        Modulate = holder != null && !_mine ? new Color(0.55f, 0.55f, 0.55f) : Colors.White;
        _status.Text = StatusText(holder);
    }

    private string StatusText(LobbyPlayer holder)
    {
        if (holder == null) return "Available";
        if (_mine) return holder.Locked ? "Locked in" : "Your pick";
        return holder.Locked ? $"{holder.Name} (locked in)" : $"{holder.Name}'s pick";
    }

    /// <summary>Gold border while it has keyboard focus; bright and thick when it is your pick.</summary>
    private void ApplyBorder()
    {
        _style.BorderColor = _focused ? Ui.Gold : _mine ? Ui.AccentBright : Ui.AccentDim;
        int border = _mine || _focused ? 2 : 1;
        _style.BorderWidthLeft = _style.BorderWidthTop = _style.BorderWidthRight = _style.BorderWidthBottom = border;
    }
}
