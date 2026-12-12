using System;
using Godot;
using Quest.UI;

namespace Quest.Scenes;

/// <summary>Main menu. Each button is one line in AddButtons; later milestones add Play solo, Host, Join and Settings.</summary>
public partial class MainMenu : Control
{
    private VBoxContainer _buttons;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(Ui.Backdrop());
        var title = Ui.Label("Quest", Ui.Title * 2, Ui.Gold);
        title.Position = new Vector2(30, 24);
        AddChild(title);
        _buttons = new VBoxContainer { Position = new Vector2(30, 90), CustomMinimumSize = new Vector2(140, 0) };
        AddChild(_buttons);
        AddButtons();
        _buttons.GetChild<Button>(0).GrabFocus();
    }

    private void AddButtons()
    {
        AddButton("Debug fight", () => Go(Screens.Combat));
        AddButton("Sprite gallery", () => Go(Screens.Gallery));
        AddButton("Quit", () => GetTree().Quit());
    }

    private void AddButton(string text, Action onPressed)
    {
        var button = Ui.Button(text, Ui.Large);
        button.Pressed += onPressed;
        _buttons.AddChild(button);
    }

    private void Go(string scene) => GetTree().ChangeSceneToFile(scene);
}
