using System.Collections.Generic;
using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Campaign;
using Quest.Story;
using Quest.UI;
using Quest.UI.Story;

namespace Quest.Scenes;

/// <summary>
/// The Story screen (PLAN.md section 9.3): progress track, scene strip, story text with lettered choices,
/// and the party panel. Players vote; once the vote closes the outcomes are shown, then Continue moves on.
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
    private ProgressTrack _track;
    private SceneStrip _strip;
    private Label _title;
    private Label _text;
    private ChoiceList _choices;
    private OutcomeView _outcome;
    private PartyPanel _party;
    private Label _timerLabel;
    private Button _continue;

    private VoteSession _votes;
    private List<StoryChoice> _visibleChoices;
    private StoryResolution _resolution;

    private static CampaignRun Run => RunState.Instance.Run;
    private static GameSession Session => GameSession.Instance;

    public override void _Ready()
    {
        // Fill the whole screen: anchors pin the Control's edges to its parent's edges.
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor (no run yet): start a debug run, which reloads this screen.
        // The scene can't change during _Ready, so CallDeferred runs it at the end of the frame.
        if (Run == null) { Callable.From(RunState.Instance.StartDebugRun).CallDeferred(); return; }
        AddChild(Ui.Backdrop());
        BuildLayout();
        StartEvent();
    }

    // ---- layout (480 by 270 base pixels) ----

    private void BuildLayout()
    {
        _track = Place(new ProgressTrack(), new Rect2(4, 2, 472, 12));
        _strip = Place(new SceneStrip { ClipContents = true }, new Rect2(4, 16, 328, 62));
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
        var scroll = Place(new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }, new Rect2(6, 82, 328, 186));
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(320, 0) };
        scroll.AddChild(column);
        _title = Ui.Label("", Ui.Large, Ui.Gold);
        _text = Ui.Label("", Ui.Normal);
        _text.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _text.CustomMinimumSize = new Vector2(316, 0);
        _timerLabel = Ui.Label("", Ui.Small, Ui.Dim);
        _choices = new ChoiceList();
        // A C# event on our own class; += subscribes a method that runs when the list raises it.
        _choices.Chose += CastLocalVote;
        _outcome = new OutcomeView();
        _continue = Ui.Button("Continue", Ui.Large);
        // Button.Pressed is a Godot *signal*: a named notification a node sends out. In C# signals look
        // like events, so += connects a handler to it.
        _continue.Pressed += Continue;
        foreach (var node in new Control[] { _title, _text, _timerLabel, _choices, _outcome, _continue }) column.AddChild(node);
    }

    // ---- one event ----

    private void StartEvent()
    {
        var node = Run.Current;
        _visibleChoices = Run.VisibleChoices();
        _votes = new VoteSession(Run.Data.Party.Select(m => m.PlayerId), _visibleChoices.Count, VoteTimerSeconds());
        _title.Text = node.Event.Title;
        _text.Text = TextPlaceholders.FillWorld(node.Event.Text, Run.Data);
        _choices.ShowChoices(_visibleChoices);
        _track.Show(Run.Nodes, Run.Position);
        _strip.ShowParty(Run.Data.Party, Run.Data.HostPlayerId, node.Event.Mood);
        _party.ShowRun(Run.Data, NextFightKind());
        ShowVotingState();
    }

    /// <summary>No timer in solo: the single vote resolves at once.</summary>
    private static int VoteTimerSeconds() => Session.IsOnline ? Session.Lobby.VoteTimerSeconds : 0;

    private string NextFightKind() => Run.Nodes.Skip(Run.Position).FirstOrDefault(n => n.IsFight)?.Kind;

    private void CastLocalVote(int choice)
    {
        if (_resolution != null || !_votes.Cast(Session.LocalPlayerId, choice)) return;
        ShowVotingState();
        if (_votes.IsClosed) ResolveVote();
    }

    // _Process runs every frame. Here it only counts the optional vote timer down.
    public override void _Process(double delta)
    {
        if (_votes == null || _resolution != null || !_votes.HasTimer) return;
        _votes.Tick(delta);
        _timerLabel.Text = $"Vote closes in {Mathf.Max(0, _votes.TimeLeft):0} s";
        if (_votes.IsClosed) ResolveVote();
    }

    private void ShowVotingState()
    {
        _choices.Visible = true;
        _outcome.Visible = false;
        _continue.Visible = false;
        _choices.ShowVotes(_votes.Votes, ClassOf, _votes.Votes.ContainsKey(Session.LocalPlayerId));
        _strip.ShowVotes(_votes.Votes.ToDictionary(v => v.Key, v => ChoiceList.Letters[v.Value]));
    }

    private string ClassOf(int playerId) => Run.Data.Member(playerId)?.ClassKey;

    private void ResolveVote()
    {
        _resolution = Run.ResolveStory(_votes.Votes);
        ShowResolution(_resolution);
    }

    private void ShowResolution(StoryResolution resolution)
    {
        _timerLabel.Text = "";
        _choices.Visible = false;
        _outcome.Visible = true;
        _outcome.ShowResolution(resolution, Run.Data);
        _party.ShowRun(Run.Data, NextFightKind());
        _continue.Visible = Session.IsHost;
        // GrabFocus gives the button keyboard focus, so Enter presses it.
        if (_continue.Visible) _continue.GrabFocus();
    }

    private void Continue()
    {
        if (_resolution == null || !Session.IsHost) return;
        RunState.Instance.FinishStoryNode();
    }

    /// <summary>Keys 1-4 vote for choices A-D.</summary>
    public override void _UnhandledInput(InputEvent e)
    {
        if (_votes == null || e is not InputEventKey { Pressed: true, Echo: false } key) return;
        if (key.Keycode is >= Key.Key1 and <= Key.Key4) CastLocalVote((int)(key.Keycode - Key.Key1));
    }
}
