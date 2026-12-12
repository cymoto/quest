using System.Linq;
using Godot;
using Quest.Core;
using Quest.Story;

namespace Quest.UI.Story;

/// <summary>
/// The result of a vote: the winning outcome first, then each outvoted outcome, each with effect chips.
/// An HFlowContainer lays its children left to right and wraps to a new line when full, like words in text.
/// </summary>
public partial class OutcomeView : VBoxContainer
{
    public void ShowResolution(StoryResolution resolution, RunData run)
    {
        foreach (var child in GetChildren()) child.QueueFree();
        if (!string.IsNullOrEmpty(resolution.Vote.TieBreak))
            AddChild(Ui.Label($"Tie broken by {resolution.Vote.TieBreak}.", Ui.Small, Ui.Dim));
        foreach (var outcome in resolution.Outcomes) AddOutcome(outcome, run);
    }

    private void AddOutcome(StoryOutcome outcome, RunData run)
    {
        var voters = TextPlaceholders.NameList(outcome.VoterIds.Select(run.Member).Where(m => m != null));
        string header = outcome.Won ? $"Chosen: {outcome.Label}" : $"Outvoted: {outcome.Label} ({voters})";
        AddChild(Ui.Label(header, Ui.Normal, outcome.Won ? Ui.Gold : Ui.Dim));
        foreach (var line in outcome.Lines) AddChild(Wrapped(line));
        if (outcome.Chips.Count > 0) AddChild(ChipRow(outcome));
    }

    private static Label Wrapped(string text)
    {
        var label = Ui.Label(text, Ui.Normal);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(316, 0);
        return label;
    }

    private static HFlowContainer ChipRow(StoryOutcome outcome)
    {
        var row = new HFlowContainer { CustomMinimumSize = new Vector2(316, 0) };
        foreach (var chip in outcome.Chips) row.AddChild(Chip(chip));
        return row;
    }

    private static PanelContainer Chip(string text)
    {
        var panel = new PanelContainer();
        // A StyleBoxFlat is a simple box style (background colour, rounded corners, padding) for a panel.
        panel.AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(0.25f, 0.22f, 0.12f), ContentMarginLeft = 3, ContentMarginRight = 3,
            CornerRadiusTopLeft = 2, CornerRadiusTopRight = 2, CornerRadiusBottomLeft = 2, CornerRadiusBottomRight = 2,
        });
        panel.AddChild(Ui.Label(text, Ui.Small, Ui.Gold));
        return panel;
    }
}
