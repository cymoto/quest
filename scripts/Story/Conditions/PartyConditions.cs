using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story.Conditions;

/// <summary>{"has":["elf","pirate"]}: all of those classes are in the party.</summary>
public sealed class HasCondition : ICondition
{
    public string Key => "has";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (c["has"] is not JsonArray list) { check.Problems.Error($"{where} needs a list of classes in 'has'."); return; }
        foreach (var item in list)
            if (!HeroClasses.IsClass(JsonRead.String(item))) check.Problems.Error($"{where} names unknown class {item?.ToJsonString()}.");
    }

    public bool Test(JsonObject c, StoryContext ctx) =>
        c["has"] is JsonArray list && list.All(item => ctx.Run.HasClass(JsonRead.String(item)));
}

/// <summary>{"party":3}: the party has at least that many heroes.</summary>
public sealed class PartySizeCondition : ICondition
{
    public string Key => "party";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (!JsonRead.IsNumber(c["party"])) check.Problems.Error($"{where} needs a number in 'party'.");
    }

    public bool Test(JsonObject c, StoryContext ctx) => ctx.Party.Count >= JsonRead.Int(c, "party");
}

/// <summary>{"chance":0.5}: a seeded coin flip, the same for the same seed.</summary>
public sealed class ChanceCondition : ICondition
{
    public string Key => "chance";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        double p = JsonRead.Number(c, "chance", -1);
        if (p < 0 || p > 1) check.Problems.Error($"{where} needs a chance from 0 to 1.");
    }

    public bool Test(JsonObject c, StoryContext ctx) => ctx.Rng.Chance(JsonRead.Number(c, "chance"));
}

/// <summary>{"stat":"STR","atLeast":8,"who":"voters"}: someone in "who" has that stat in range.</summary>
public sealed class StatCondition : ICondition
{
    public string Key => "stat";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (!StatBlock.IsStat(JsonRead.String(c, "stat"))) check.Problems.Error($"{where} has an unknown stat '{c["stat"]}'.");
        if (c["atLeast"] == null && c["atMost"] == null) check.Problems.Error($"{where} needs 'atLeast' or 'atMost'.");
        check.Target(c["who"], where);
    }

    public bool Test(JsonObject c, StoryContext ctx)
    {
        var stat = JsonRead.String(c, "stat");
        double atLeast = JsonRead.Number(c, "atLeast", double.MinValue);
        double atMost = JsonRead.Number(c, "atMost", double.MaxValue);
        return ctx.Rules.Targets.Resolve(c["who"], ctx).Any(m => m.Stats[stat] >= atLeast && m.Stats[stat] <= atMost);
    }
}
