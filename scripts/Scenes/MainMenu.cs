using System;
using Godot;
using Quest.Autoload;
using Quest.Combat;
using Quest.UI;
using Quest.UI.Combat;

namespace Quest.Scenes;

/// <summary>
/// Main menu. Each button is one line in AddButtons; later milestones add Host, Join and Settings.
/// This is the game's main scene (set in project.godot), so it is the first screen you see on F5.
/// Control is Godot's base type for UI nodes: anything with a rectangle on screen that can take mouse and keyboard focus.
/// </summary>
public partial class MainMenu : Control
{
    private VBoxContainer _buttons;

    // _Ready runs once when the node and all its children have entered the scene tree. It's where a screen
    // builds itself. (A node's constructor runs too early: it isn't in the tree yet.)
    public override void _Ready()
    {
        // Anchors pin a Control's edges to its parent; FullRect makes this screen fill the whole window.
        SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(Ui.Backdrop());
        var title = Ui.Label("Quest", Ui.Title * 2, Ui.Gold);
        title.Position = new Vector2(30, 24);
        AddChild(title);
        // A VBoxContainer stacks its children vertically, so buttons need no positions of their own.
        _buttons = new VBoxContainer { Position = new Vector2(30, 90), CustomMinimumSize = new Vector2(140, 0) };
        AddChild(_buttons);
        AddButtons();
        // Keyboard focus on the first button, so arrow keys and Enter work without a mouse.
        _buttons.GetChild<Button>(0).GrabFocus();
    }

    private void AddButtons()
    {
        AddButton("Play solo", PlaySolo);
        AddButton("Quick fight", StartQuickFight);
        AddButton("Sprite gallery", () => Go(Screens.Gallery));
        AddButton("Quit", () => GetTree().Quit());
    }

    private void AddButton(string text, Action onPressed)
    {
        var button = Ui.Button(text, Ui.Large);
        // Pressed is a *signal*: Godot's name for an event a node sends out. In C# you connect to it with +=.
        button.Pressed += onPressed;
        _buttons.AddChild(button);
    }

    private void PlaySolo()
    {
        GameSession.Instance.StartSolo();
        Go(Screens.Lobby);
    }

    /// <summary>Straight into combat with all four heroes and a test wave: no lobby, no story.</summary>
    private void StartQuickFight()
    {
        FightLauncher.Prepare(DebugFightTools.QuickSetup(), null);
        Go(Screens.Combat);
    }

    // GetTree() is the SceneTree: the object that runs the game loop and holds the current scene.
    private void Go(string scene) => GetTree().ChangeSceneToFile(scene);
}
