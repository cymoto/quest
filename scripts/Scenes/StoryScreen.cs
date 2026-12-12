using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Core;
using Quest.Autoload;
using Quest.Campaign;
using Quest.Story;
using Quest.UI;
using Quest.UI.Story;

namespace Quest.Scenes;

/// <summary>
/// The Story screen (PLAN.md section 9.3): progress track, scene strip, story text with lettered choices,
/// and the party panel. Players vote; once the vote closes the outcomes are shown, then the host's Continue
/// moves everyone on. The vote itself lives in the RunState autoload (it is shared over the network); this
/// screen only shows it and sends this player's vote.
///
/// Godot basics used here:
/// - A *scene* is a saved tree of nodes (scenes/Story.tscn). Ours holds one Control node with this script
///   attached; the script builds the rest of the screen in code when the scene starts.
/// - A *Control* is a UI node: it has a rectangle on screen and takes part in layout (containers such as
///   VBoxContainer stack their children automatically).
/// - _Ready() runs once, after the node and its children have entered the scene tree: the place to set up.
/// - _Process(delta) runs every frame; delta is the seconds since the last frame (about 0.016 at 60 FPS).
///   Multiplying speeds and timers by delta keeps them the same on fast and slow machines.
/// - _UnhandledInput(event) receives key and mouse events that no UI element (such as a button) used.
/// </summary>
public partial class StoryScreen : Control
{
    private RunMap _map;
    private SceneStrip _strip;
    private ScrollContainer _scroll;
    private TextureRect _scene;
    private Label _title;
    private Label _text;
    private ChoiceList _choices;
    private OutcomeView _outcome;
    private PartyPanel _party;
    private Label _timerLabel;
    private Button _continue;

    private List<StoryChoice> _visibleChoices;

    private static RunState State => RunState.Instance;
    private static CampaignRun Run => State.Run;
    private static VoteSession Votes => State.Votes;
    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        // Fill the whole screen: anchors pin the Control's edges to its parent's edges.
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor (no run yet): start a debug run, which reloads this screen.
        // The scene can't change during _Ready, so CallDeferred runs it at the end of the frame.
        if (Run == null) { Callable.From(State.StartDebugRun).CallDeferred(); return; }
        AddChild(Ui.Backdrop());
        BuildLayout();
        ShowEvent();
        // Subscribe to the autoload's C# event. The autoload outlives this screen, so _ExitTree must
        // unsubscribe, or the event would later call into a freed node.
        State.StoryChanged += Refresh;
        Refresh();
    }

    // _ExitTree runs when the node leaves the scene tree (here: when the scene changes).
    public override void _ExitTree() => State.StoryChanged -= Refresh;

    // ---- layout (480 by 270 base pixels) ----

    private void BuildLayout()
    {
        // Framed backgrounds first, so the story column and the party panel draw on top of them.
        AddChild(Ui.Frame(new Rect2(2, 62, 334, 207)));
        AddChild(Ui.Frame(new Rect2(336, 14, 143, 255)));
        _map = Place(new RunMap(), new Rect2(4, 2, 472, 12));
        _strip = Place(new SceneStrip { ClipContents = true }, new Rect2(4, 16, 328, 44));
        _party = Place(new PartyPanel(), new Rect2(338, 16, 140, 250));
        BuildStoryColumn();
    }

    /// <summary>Adds a control at a fixed rectangle. Returns it so the caller can keep a reference.</summary>
    private T Place<T>(T control, Rect2 rect) where T : Control
    {
        control.Position = rect.Position;
        control.Size = rect.Size;
        AddChild(control);
        return control;
    }

    /// <summary>The text and choices sit in a ScrollContainer, so long outcomes can scroll.</summary>
    private void BuildStoryColumn()
    {
        _scroll = Place(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }, new Rect2(6, 64, 328, 204));
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(320, 0) };
        _scroll.AddChild(column);
        _scene = SceneImage();
        _title = Ui.Label("", Ui.Large, Ui.AccentBright);
        _text = Ui.Label("", Ui.Normal);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.CustomMinimumSize = new Vector2(316, 0);
        _timerLabel = Ui.Label("", Ui.Small, Ui.Dim);
        _choices = new ChoiceList();
        // A C# event on our own class; += subscribes a method that runs when the list raises it.
        _choices.Chose += CastLocalVote;
        _outcome = new OutcomeView();
        _continue = Ui.Button("Continue");
        // Button.Pressed is a Godot *signal*: a named notification a node sends out. In C# signals look
        // like events, so += connects a handler to it.
        _continue.Pressed += Continue;
        foreach (var node in new Control[] { _scene, _title, _text, _timerLabel, _choices, _outcome, _continue }) column.AddChild(node);
    }

    /// <summary>Each scene picture is 96 by 54 pixels, shown at this whole-number scale.</summary>
    private const int SceneScale = 2;
    private static readonly Vector2 ScenePictureSize = new(96, 54);
    private const string SceneFolder = "res://assets/story/scenes/";

    /// <summary>
    /// The event's pixel art scene. A TextureRect is a Control that shows an image inside its rectangle.
    /// TextureFilter Nearest keeps pixel art crisp when scaled up (the default smooth filter would blur it),
    /// and a whole-number scale keeps every pixel the same size.
    /// </summary>
    private static TextureRect SceneImage() => new()
    {
        CustomMinimumSize = ScenePictureSize * SceneScale,
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        TextureFilter = TextureFilterEnum.Nearest,
        // Flickering lamps, twinkling stars and drifting fog, drawn by a shader over the still picture.
        Material = StorySceneMotion.MakeMaterial(),
    };

    /// <summary>Shows the event's picture, or hides the slot when it has none or the file is missing.</summary>
    private void ShowScene(string image, Scenery scenery)
    {
        StorySceneMotion.Apply((ShaderMaterial)_scene.Material, image, scenery);
        string path = $"{SceneFolder}{image}.png";
        // ResourceLoader.Exists checks for an imported resource without loading it.
        bool found = !string.IsNullOrEmpty(image) && ResourceLoader.Exists(path);
        _scene.Texture = found ? GD.Load<Texture2D>(path) : null;
        _scene.Visible = found;
    }

    /// <summary>
    /// When a long event pushes the choices below the bottom, scrolls just enough to show them. It waits a frame
    /// (CallDeferred) because the containers only work out their new sizes after this frame's changes.
    /// </summary>
    private void KeepChoicesInView()
    {
        _scroll.ScrollVertical = 0;
        Callable.From(() => _scroll.EnsureControlVisible(_choices)).CallDeferred();
    }

    // ---- one event ----

    private void ShowEvent()
    {
        var node = Run.Current;
        _visibleChoices = Run.VisibleChoices();
        ShowScene(node.Event.Image, node.Event.Scenery);
        _title.Text = node.Event.Title;
        _text.Text = TextPlaceholders.FillWorld(node.Event.Text, Run.Data);
        _choices.ShowChoices(_visibleChoices);
        KeepChoicesInView();
        _map.Show(Run.Nodes, Run.Position, LeaderClass());
        _strip.ShowParty(Run.Data.Party, Run.Data.HostPlayerId, node.Event.Scenery);
        _party.ShowRun(Run.Data, new RunProgress(Run.Nodes, Run.Position));
    }

    /// <summary>The hero whose face walks the run map: your own, or the first in the party if you have none.</summary>
    private string LeaderClass() => ClassOf(Session.LocalPlayerId) ?? Run.Data.Party.FirstOrDefault()?.ClassKey;

    /// <summary>Sends this player's vote to the host (in solo, the host is this machine).</summary>
    private void CastLocalVote(int choice)
    {
        if (State.Resolution == null && Votes.CanCast(Session.LocalPlayerId, choice)) State.CastLocalVote(choice);
    }

    // _Process runs every frame. Here it only updates the optional vote timer's label
    // (RunState counts the timer down).
    public override void _Process(double delta)
    {
        if (Votes == null || State.Resolution != null || !Votes.HasTimer) return;
        _timerLabel.Text = $"Vote closes in {Mathf.Max(0, Votes.TimeLeft):0} s";
    }

    /// <summary>Shows the votes so far, or the outcome once the vote has closed.</summary>
    private void Refresh()
    {
        if (Run?.Current?.IsStory != true || Votes == null) return;
        if (State.Resolution != null) ShowResolution(State.Resolution);
        else ShowVotingState();
    }

    private void ShowVotingState()
    {
        _choices.Visible = true;
        _outcome.Visible = false;
        _continue.Visible = false;
        _choices.ShowVotes(Votes.Votes, ClassOf, Votes.Votes.ContainsKey(Session.LocalPlayerId));
        _strip.ShowVotes(Votes.Votes.ToDictionary(v => v.Key, v => ChoiceList.Letters[v.Value]));
        _timerLabel.Text = Votes.Votes.ContainsKey(Session.LocalPlayerId) ? "Waiting for the others to vote..." : "";
    }

    private string ClassOf(int playerId) => Run.Data.Member(playerId)?.ClassKey;

    private void ShowResolution(StoryResolution resolution)
    {
        _timerLabel.Text = Session.IsHost ? "" : "Waiting for the host to continue...";
        _choices.Visible = false;
        _outcome.Visible = true;
        _outcome.ShowResolution(resolution, Run.Data);
        _party.ShowRun(Run.Data, new RunProgress(Run.Nodes, Run.Position));
        _continue.Visible = Session.IsHost;
        // GrabFocus gives the button keyboard focus, so Enter presses it.
        if (_continue.Visible) _continue.GrabFocus();
    }

    private void Continue()
    {
        if (State.Resolution != null && Session.IsHost) State.FinishStoryNode();
    }

    /// <summary>Keys 1-4 vote for choices A-D.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (Votes == null || e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode is >= Key.Key1 and <= Key.Key4) CastLocalVote((int)(key.Keycode - Key.Key1));
    }
}
