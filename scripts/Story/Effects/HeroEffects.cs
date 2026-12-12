using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story.Effects;

/// <summary>{"stat":"STR","add":5,"to":"voters"}: change a stat for the rest of the run.</summary>
public sealed class StatEffect : IEffect
{
    public string Key => "stat";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        if (!StatBlock.IsStat(JsonRead.String(e, "stat"))) check.Problems.Error($"{where} has an unknown stat '{e["stat"]}'.");
        if (!JsonRead.IsNumber(e["add"])) check.Problems.Error($"{where} needs a number in 'add'.");
        check.Target(e["to"], where);
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        var stat = JsonRead.String(e, "stat");
        int add = JsonRead.Int(e, "add");
        var targets = ctx.Rules.Targets.Resolve(e["to"], ctx);
        foreach (var hero in targets) hero.ChangeStat(stat, add);
        if (targets.Count > 0) ctx.AddChip($"{Chips.Who(targets, ctx)} {Chips.Signed(add)} {stat}");
    }
}

/// <summary>{"heal":15,"to":"party"}: restore HP now.</summary>
public sealed class HealEffect : IEffect
{
    public string Key => "heal";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        if (!JsonRead.IsNumber(e["heal"])) check.Problems.Error($"{where} needs a number in 'heal'.");
        check.Target(e["to"], where);
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        double amount = JsonRead.Number(e, "heal");
        var targets = ctx.Rules.Targets.Resolve(e["to"], ctx);
        foreach (var hero in targets) hero.Heal(amount);
        if (targets.Count > 0) ctx.AddChip($"{Chips.Who(targets, ctx)} +{amount:0} HP");
    }
}

/// <summary>{"hurt":10,"to":"random"}: lose HP now, never below 1.</summary>
public sealed class HurtEffect : IEffect
{
    public string Key => "hurt";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        if (!JsonRead.IsNumber(e["hurt"])) check.Problems.Error($"{where} needs a number in 'hurt'.");
        check.Target(e["to"], where);
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        double amount = JsonRead.Number(e, "hurt");
        var targets = ctx.Rules.Targets.Resolve(e["to"], ctx);
        foreach (var hero in targets) hero.Hurt(amount);
        if (targets.Count > 0) ctx.AddChip($"{Chips.Who(targets, ctx)} -{amount:0} HP");
    }
}

/// <summary>{"ready":"ult","to":"cleric"}: that hero's skill or ult starts the next fight ready.</summary>
public sealed class ReadyEffect : IEffect
{
    public string Key => "ready";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        var slot = JsonRead.String(e, "ready");
        if (System.Array.IndexOf(NextFightChanges.AbilitySlots, slot) < 0)
            check.Problems.Error($"{where} must ready 'skill' or 'ult', not '{e["ready"]}'.");
        check.Target(e["to"], where);
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        var slot = JsonRead.String(e, "ready");
        var targets = ctx.Rules.Targets.Resolve(e["to"], ctx);
        foreach (var hero in targets) ctx.Run.NextFight.Ready.Add((hero.ClassKey, slot));
        if (targets.Count > 0) ctx.AddChip($"{Chips.Who(targets, ctx)} {slot} ready next fight");
    }
}
