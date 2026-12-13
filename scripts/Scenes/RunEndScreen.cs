using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Campaign;
using Quest.Core;
using Quest.UI;

namespace Quest.Scenes;

/// <summary>
/// The Run End screen: victory or defeat, every vote of the run (the split, tie-breaks and who was outvoted),
/// and each hero's totals from all fights. "Back to lobby" keeps the same group for another run.
/// Everything shown comes from the run kept in the RunState autoload, which outlives the fight and story scenes.
/// It's a Control, Godot's base class for UI: controls have a size and anchors and can be laid out by
/// containers. An autoload is a node Godot creates once at startup and keeps alive across scene changes.
/// </summary>
public partial class RunEndScreen : Control
{
    private static CampaignRun Run => RunState.Instance.Run;

    public override void _Ready()
    {
        // Anchors pin a control's edges to its parent's edges. FullRect stretches this screen to fill the window.
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor with no finished run: there's nothing to show.
        if (Run == null || !Run.IsOver) { CallDeferred(MethodName.GoToMenu); return; }
        AddChild(Ui.Backdrop());
        // ScrollContainer shows a scroll bar when its child is taller than itself.
        var scroll = new ScrollContainer { Position = new Vector2(12, 8), Size = new Vector2(456, 230) };
        AddChild(scroll);
        // A VBoxContainer stacks its children top to bottom, so labels added to it lay themselves out with no
        // positions to work out by hand.
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(440, 0) };
        scroll.AddChild(column);
        AddHeader(column);
        AddHeroTotals(column);
        AddVoteLog(column);
        AddBackButton();
    }

    private static void AddHeader(VBoxContainer column)
    {
        bool won = Run.Outcome == RunOutcome.Won;
        column.AddChild(Ui.Label(won ? "Victory!" : "Defeat", Ui.Title, won ? Ui.Gold : Ui.Bad));
        string story = won ? $"{Run.Data.Villain} is beaten. You recovered {Run.Data.Quest}."
                           : $"The party fell on the way to {Run.Data.Place}.";
        column.AddChild(Wrapped(story, Ui.Normal, Ui.Text));
        column.AddChild(Ui.Label($"Seed: {Run.Data.Seed}", Ui.Small, Ui.Dim));
    }

    private static void AddHeroTotals(VBoxContainer column)
    {
        column.AddChild(Ui.Label("Heroes", Ui.Large, Ui.Accent));
        foreach (var member in Run.Data.Party) column.AddChild(Ui.Label(HeroTotals(member), Ui.Small));
    }

    private static string HeroTotals(PartyMember member)
    {
        var results = Run.Fights.SelectMany(f => f.Heroes).Where(h => h.PlayerId == member.PlayerId).ToList();
        return $"{member.DisplayName}: {results.Sum(r => r.DamageDealt):0} damage, {results.Sum(r => r.HealingDone):0} healed, " +
               $"downed {results.Sum(r => r.TimesDowned)}x, {results.Sum(r => r.Parries)} parries. " +
               ClassInfo.StatLine(member.Stats, member.BaseStats);
    }

    private static void AddVoteLog(VBoxContainer column)
    {
        column.AddChild(Ui.Label("Votes", Ui.Large, Ui.Accent));
        foreach (var entry in Run.VoteLog) column.AddChild(Wrapped(entry.ToString(), Ui.Small, Ui.Text));
        if (Run.VoteLog.Count == 0) column.AddChild(Ui.Label("No votes were cast.", Ui.Small, Ui.Dim));
    }

    /// <summary>The host takes everyone back to the lobby; others can only leave.</summary>
    private void AddBackButton()
    {
        bool host = GameSession.Instance.IsHost;
        var back = Ui.Button(host ? "Back to lobby" : "Leave");
        back.Position = new Vector2(12, 244);
        // Pressed is a *signal*: Godot's name for an event a node sends out. "+=" subscribes a method to it, like a
        // C# event, so the method runs whenever the button is clicked or activated with the keyboard.
        back.Pressed += host ? BackToLobby : () => GameSession.Instance.BackToMenu("");
        AddChild(back);
        // Focus is which control receives keyboard input; grabbing it means Enter presses this button right away.
        back.GrabFocus();
        if (host) return;
        var waiting = Ui.Label("Waiting for the host...", Ui.Normal, Ui.Dim);
        waiting.Position = new Vector2(90, 248);
        AddChild(waiting);
    }

    // Changing scene from inside _Ready is not allowed, so GoToMenu runs via CallDeferred: at the end of the frame.
    private void GoToMenu() => GetTree().ChangeSceneToFile(Screens.MainMenu);

    /// <summary>Host: same group, picks cleared, everyone back to the lobby.</summary>
    private static void BackToLobby()
    {
        var session = GameSession.Instance;
        session.Lobby.ResetPicks();
        session.ShareLobby();
        session.OpenForEveryone(Screens.Lobby);
    }

    private static Label Wrapped(string text, int size, Color colour)
    {
        var label = Ui.Label(text, size, colour);
        // Word wrap needs a width to wrap at, which CustomMinimumSize gives the label.
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(436, 0);
        return label;
    }
}
