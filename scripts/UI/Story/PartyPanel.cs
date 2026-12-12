using System.Linq;
using Godot;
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
    public void ShowRun(RunData run, string nextFight)
    {
        foreach (var child in GetChildren()) child.QueueFree();
        AddChild(Ui.Label("Party", Ui.Normal, Ui.Gold));
        foreach (var member in run.Party) AddMember(member);
        AddChild(Ui.Label(nextFight == null ? "No fights left" : $"Next fight: {FightName(nextFight)}", Ui.Normal, Ui.Gold));
        foreach (var line in FightPreview(run)) AddChild(Wrapped(line, Ui.Text));
    }

    private void AddMember(PartyMember member)
    {
        AddChild(Ui.Label($"{member.DisplayName}  {member.Hp:0}/{member.MaxHp:0} HP", Ui.Small));
        AddChild(new HpBar { Share = member.HpShare, CustomMinimumSize = new Vector2(130, 3) });
        AddChild(Wrapped(ClassInfo.StatLine(member.Stats, member.BaseStats), Ui.Dim));
    }

    private static string FightName(string key) => key switch { "boss" => "the boss", "fight1" => "fight 1", "fight2" => "fight 2", _ => key };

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
