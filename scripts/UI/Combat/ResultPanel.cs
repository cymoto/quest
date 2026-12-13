using System.Text;
using Godot;
using Quest.Combat;
using Quest.Core;

namespace Quest.UI.Combat;

/// <summary>
/// Shown when a fight ends: won or lost, time, waves and each hero's totals. A PanelContainer is a Control
/// (a UI node) that draws a panel background from the theme and sizes itself to fit its one child.
/// </summary>
public partial class ResultPanel : PanelContainer
{
    // A static factory instead of a constructor: Godot nodes are made with "new" like any C# object, and Make
    // fills in the children in one place.
    public static ResultPanel Make(FightResult result, string continueHint)
    {
        var panel = new ResultPanel();
        // Anchors tie a Control's edges to points on its parent (here: the centre of the screen).
        panel.SetAnchorsPreset(LayoutPreset.Center);
        panel.Position = new Vector2(110, 60);
        panel.CustomMinimumSize = new Vector2(260, 140);
        // A VBoxContainer stacks its children top to bottom, so the labels need no positions of their own.
        // AddChild puts a node under another in the scene tree; the child is drawn and updated with it.
        var box = new VBoxContainer();
        panel.AddChild(box);
        box.AddChild(Ui.Label(result.Won ? "Victory!" : "Defeat", Ui.Title, result.Won ? Ui.Gold : Ui.Bad));
        box.AddChild(Ui.Label($"{result.Seconds:0} s, waves cleared: {result.WavesCleared}", Ui.Normal));
        box.AddChild(Ui.Label(HeroLines(result), Ui.Small, Ui.Dim));
        box.AddChild(Ui.Label(continueHint, Ui.Normal, Ui.Text));
        return panel;
    }

    private static string HeroLines(FightResult result)
    {
        var text = new StringBuilder();
        foreach (var h in result.Heroes)
            text.AppendLine($"{HeroClasses.DisplayName(h.ClassKey)}: {h.DamageDealt:0} damage, {h.HealingDone:0} healed, " +
                            $"downed {h.TimesDowned}x, {h.Parries} parries");
        return text.ToString();
    }
}
