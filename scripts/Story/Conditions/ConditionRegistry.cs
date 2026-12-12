using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story.Conditions;

/// <summary>
/// Condition handlers keyed by name. A plain string condition such as "elf" means "that class is in the party".
/// </summary>
public sealed class ConditionRegistry
{
    private readonly Dictionary<string, ICondition> _byKey = new();

    public void Register(ICondition condition) => _byKey[condition.Key] = condition;

    public bool Test(JsonNode condition, StoryContext ctx)
    {
        if (condition == null) return true;
        if (JsonRead.IsString(condition)) return ctx.Run.HasClass(condition.GetValue<string>());
        return condition is JsonObject obj && (Find(obj)?.Test(obj, ctx) ?? false);
    }

    public void Check(JsonNode condition, EventChecker check, string where)
    {
        if (JsonRead.IsString(condition)) CheckClassName(condition.GetValue<string>(), check, where);
        else if (condition is JsonObject obj) CheckObject(obj, check, where);
        else check.Problems.Error($"{where} is not a condition.");
    }

    private ICondition Find(JsonObject condition) =>
        condition.Select(p => _byKey.GetValueOrDefault(p.Key)).FirstOrDefault(h => h != null);

    private static void CheckClassName(string name, EventChecker check, string where)
    {
        if (!HeroClasses.IsClass(name)) check.Problems.Error($"{where} names unknown class '{name}'.");
    }

    private void CheckObject(JsonObject obj, EventChecker check, string where)
    {
        var handler = Find(obj);
        if (handler == null)
            check.Problems.Error($"{where} has an unknown condition ({string.Join(", ", obj.Select(p => p.Key))}).");
        else
            handler.Check(obj, check, where);
    }
}
