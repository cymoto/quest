using System.Linq;
using Godot;
using Quest.Campaign;
using Quest.Core;
using Quest.UI.Combat;

namespace Quest.UI.Story;

/// <summary>
/// The side panel: each hero's HP and stats (with changes against their base), then a preview of the next
/// fight: extra or removed enemies, start-state flags, abilities that start ready, and the boss HP change.
/// A VBoxContainer: it stacks its children top to bottom, so we only add labels and it lays them out.
/// ShowRun rebuilds the list by freeing the old children (QueueFree) and adding new ones.
/// </summary>
public partial class PartyPanel : VBoxContainer
{
    public void ShowRun(RunData run, RunProgress progress)
    {
        foreach (var child in GetChildren()) child.QueueFree();
        AddChild(Ui.Label($"Stop {progress.StopNumber} of {progress.TotalStops}", Ui.Small, Ui.Dim));
        AddChild(Ui.Label("Party", Ui.Normal, Ui.Accent));
        foreach (var member in run.Party) AddMember(member);
        AddChild(Ui.Label(NextFightLine(progress), Ui.Normal, Ui.AccentBright));
        foreach (var line in FightPreview(run)) AddChild(Wrapped(line, Ui.Text));
    }

    private void AddMember(PartyMember member)
    {
        AddChild(Ui.Label($"{member.DisplayName}  {member.Hp:0}/{member.MaxHp:0} HP  {member.Gold} gold", Ui.Small));
        // CustomMinimumSize is the smallest size a container may give a control; here it sets the bar's length.
        var bar = Meter.Make(Vector2.Zero, new Vector2(130, 3), Ui.Good);
        bar.CustomMinimumSize = bar.Size;
        bar.ShowHp(member.HpShare);
        AddChild(bar);
        AddChild(Wrapped(ClassInfo.StatLine(member.Stats, member.BaseStats), Ui.Dim));
    }

    /// <summary>"Next fight: Fight 1, in 2 stops", or "No fights left".</summary>
    private static string NextFightLine(RunProgress progress)
    {
        if (progress.NextFightKind == null) return "No fights left";
        int away = progress.StopsToNextFight ?? 0;
        string when = away == 0 ? "now" : away == 1 ? "next stop" : $"in {away} stops";
        return $"Next fight: {FightName(progress.NextFightKind)}, {when}";
    }

    private static string FightName(string key) => Quest.UI.Combat.Hud.HudText.FightTitle(key);

    private static System.Collections.Generic.IEnumerable<string> FightPreview(RunData run)
    {
        var next = run.NextFight;
        foreach (var (type, count) in next.Spawns) yield return $"+{count} {run.EnemyName(type)}";
        foreach (var (type, count) in next.Removes) yield return $"-{count} {run.EnemyName(type)}";
        foreach (var flag in next.Flags) yield return $"Starts with: {flag}";
        foreach (var (classKey, slot) in next.Ready) yield return $"{HeroClasses.DisplayName(classKey)} {slot} ready";
        if (run.BossHpPercent != 0) yield return $"Boss HP {(run.BossHpPercent > 0 ? "+" : "")}{run.BossHpPercent:0}%";
        if (next.IsEmpty && run.BossHpPercent == 0) yield return "No changes yet";
    }

    private static Label Wrapped(string text, Color colour)
    {
        var label = Ui.Label(text, Ui.Small, colour);
        label.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        label.CustomMinimumSize = new Vector2(138, 0);
        return label;
    }
}
