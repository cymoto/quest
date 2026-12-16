using System;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story.Conditions;

/// <summary>{"hasTag":"wolf_friends"}: an earlier outcome this run added that tag ({"addTag":...}).</summary>
public sealed class HasTagCondition : ICondition
{
    public string Key => "hasTag";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (string.IsNullOrWhiteSpace(JsonRead.String(c, "hasTag"))) check.Problems.Error($"{where} needs a tag name in 'hasTag'.");
    }

    public bool Test(JsonObject c, StoryContext ctx) => ctx.Run.Tags.Contains(JsonRead.String(c, "hasTag"));
}

/// <summary>
/// {"statChance":"AGI","base":0.3,"perPoint":0.05,"who":"voters"}: a seeded roll that gets likelier with the best
/// stat among "who" (default: the party). The chance is base + perPoint × that stat, kept between 0 and 1.
/// With if/then/else this makes a reaction: how sneaking past turns out depends on the sneakers' AGI and luck.
/// </summary>
public sealed class StatChanceCondition : ICondition
{
    public string Key => "statChance";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (!StatBlock.IsStat(JsonRead.String(c, "statChance"))) check.Problems.Error($"{where} has an unknown stat '{c["statChance"]}'.");
        if (!JsonRead.IsNumber(c["base"])) check.Problems.Error($"{where} needs a number in 'base'.");
        check.Target(c["who"], where);
    }

    public bool Test(JsonObject c, StoryContext ctx) => ctx.Rng.Chance(ChanceFor(c, ctx));

    private static double ChanceFor(JsonObject c, StoryContext ctx)
    {
        var stat = JsonRead.String(c, "statChance");
        var who = ctx.Rules.Targets.Resolve(c["who"], ctx).ToList();
        double best = who.Count > 0 ? who.Max(m => m.Stats[stat]) : 0;
        return Math.Clamp(JsonRead.Number(c, "base") + JsonRead.Number(c, "perPoint") * best, 0, 1);
    }
}
