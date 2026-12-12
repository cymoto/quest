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
/// </summary>
public partial class RunEndScreen : Control
{
    private static CampaignRun Run => RunState.Instance.Run;

    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        // Opened on its own from the editor with no finished run: there's nothing to show.
        if (Run == null || !Run.IsOver) { CallDeferred(MethodName.GoToMenu); return; }
        AddChild(Ui.Backdrop());
        // ScrollContainer shows a scroll bar when its child is taller than itself.
        var scroll = new ScrollContainer { Position = new Vector2(12, 8), Size = new Vector2(456, 230) };
        AddChild(scroll);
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
        column.AddChild(Ui.Label("Heroes", Ui.Large, Ui.Gold));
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
        column.AddChild(Ui.Label("Votes", Ui.Large, Ui.Gold));
        foreach (var entry in Run.VoteLog) column.AddChild(Wrapped(entry.ToString(), Ui.Small, Ui.Text));
        if (Run.VoteLog.Count == 0) column.AddChild(Ui.Label("No votes were cast.", Ui.Small, Ui.Dim));
    }

    private void AddBackButton()
    {
        var back = Ui.Button("Back to lobby", Ui.Large);
        back.Position = new Vector2(12, 244);
        back.Pressed += BackToLobby;
        AddChild(back);
        back.GrabFocus();
    }

    // Changing scene from inside _Ready is not allowed, so GoToMenu runs via CallDeferred: at the end of the frame.
    private void GoToMenu() => GetTree().ChangeSceneToFile(Screens.MainMenu);

    private void BackToLobby()
    {
        GameSession.Instance.Lobby.ResetPicks();
        GetTree().ChangeSceneToFile(Screens.Lobby);
    }

    private static Label Wrapped(string text, int size, Color colour)
    {
        var label = Ui.Label(text, size, colour);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(436, 0);
        return label;
    }
}
