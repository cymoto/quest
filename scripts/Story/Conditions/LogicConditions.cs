using System.Linq;
using System.Text.Json.Nodes;

namespace Quest.Story.Conditions;

/// <summary>{"all":[...]}: every condition in the list is true.</summary>
public sealed class AllCondition : ICondition
{
    public string Key => "all";
    public void Check(JsonObject c, EventChecker check, string where) => ListCheck.Run(c["all"], check, $"{where}.all");
    public bool Test(JsonObject c, StoryContext ctx) =>
        c["all"] is JsonArray list && list.All(item => ctx.Rules.Conditions.Test(item, ctx));
}

/// <summary>{"any":[...]}: at least one condition in the list is true.</summary>
public sealed class AnyCondition : ICondition
{
    public string Key => "any";
    public void Check(JsonObject c, EventChecker check, string where) => ListCheck.Run(c["any"], check, $"{where}.any");
    public bool Test(JsonObject c, StoryContext ctx) =>
        c["any"] is JsonArray list && list.Any(item => ctx.Rules.Conditions.Test(item, ctx));
}

/// <summary>{"not":cond}: the condition is false.</summary>
public sealed class NotCondition : ICondition
{
    public string Key => "not";
    public void Check(JsonObject c, EventChecker check, string where) => check.Condition(c["not"], $"{where}.not");
    public bool Test(JsonObject c, StoryContext ctx) => !ctx.Rules.Conditions.Test(c["not"], ctx);
}

/// <summary>Checks that "all" and "any" were given a list, and checks each condition in it.</summary>
internal static class ListCheck
{
    public static void Run(JsonNode node, EventChecker check, string where)
    {
        if (node is not JsonArray list) { check.Problems.Error($"{where} needs a list of conditions."); return; }
        for (int i = 0; i < list.Count; i++) check.Condition(list[i], $"{where}[{i}]");
    }
}
