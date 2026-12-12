using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story;

/// <summary>
/// Checks story JSON against the registries and reports problems against the event being checked.
/// Handlers call back into it to check their own fields, nested lists, conditions and targets.
/// </summary>
public sealed class EventChecker
{
    private readonly StoryRules _rules;
    private readonly ISet<string> _knownEnemies;

    public EventChecker(StoryRules rules, LoadProblems problems, ISet<string> knownEnemies)
    {
        _rules = rules;
        Problems = problems;
        _knownEnemies = knownEnemies;
    }

    public LoadProblems Problems { get; }

    public void EffectList(JsonNode node, string where)
    {
        if (node == null) return;
        if (node is not JsonArray list)
        {
            Problems.Error($"{where} must be a list.");
            return;
        }
        for (int i = 0; i < list.Count; i++) Effect(list[i], $"{where}[{i}]");
    }

    public void Effect(JsonNode item, string where)
    {
        if (JsonRead.IsString(item)) { Text(item.GetValue<string>(), where); return; }
        if (item is not JsonObject obj) { Problems.Error($"{where} is neither text nor an effect."); return; }
        var handler = _rules.Effects.Find(obj);
        if (handler == null)
            Problems.Error($"{where} has an unknown effect ({string.Join(", ", obj.Select(p => p.Key))}).");
        else
            handler.Check(obj, this, where);
    }

    public void Condition(JsonNode node, string where)
    {
        if (node == null) { Problems.Error($"{where} is missing its condition."); return; }
        _rules.Conditions.Check(node, this, where);
    }

    public void Target(JsonNode to, string where)
    {
        if (to == null) return;
        var name = JsonRead.String(to);
        if (name == null || !_rules.Targets.Has(name))
            Problems.Error($"{where} has an unknown target '{to.ToJsonString()}'.");
    }

    public void Text(string text, string where)
    {
        foreach (var name in TextPlaceholders.UsedIn(text).Where(n => !TextPlaceholders.Known.Contains(n)))
            Problems.Warning($"{where} uses an unknown placeholder {{{name}}}.");
    }

    /// <summary>An enemy name nobody knows still loads; it is reported so writers can spot typos.</summary>
    public void EnemyType(string type, string where)
    {
        if (string.IsNullOrEmpty(type)) { Problems.Error($"{where} needs an enemy type."); return; }
        if (_knownEnemies.Contains(type)) return;
        Problems.Warning($"{where} names unknown enemy type '{type}'. It will spawn as a placeholder.");
        Log.Warn($"Story: event '{Problems.CurrentEventId}' names unknown enemy type '{type}'.");
    }
}
