using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Quest.Story.Effects;

/// <summary>Effect handlers keyed by name, and the runner for effect lists.</summary>
public sealed class EffectRegistry
{
    private readonly Dictionary<string, IEffect> _byKey = new();

    public void Register(IEffect effect) => _byKey[effect.Key] = effect;

    public IEnumerable<string> Keys => _byKey.Keys;

    /// <summary>The handler for an effect object: the first of its keys that names a registered effect.</summary>
    public IEffect Find(JsonObject effect) =>
        effect.Select(p => _byKey.GetValueOrDefault(p.Key)).FirstOrDefault(h => h != null);

    /// <summary>Runs a list in order: text is narration, objects are effects. Unknown effects are skipped.</summary>
    public void RunList(JsonNode list, StoryContext ctx)
    {
        if (list is not JsonArray items) return;
        foreach (var item in items) RunOne(item, ctx);
    }

    private void RunOne(JsonNode item, StoryContext ctx)
    {
        if (JsonRead.IsString(item)) ctx.Narrate(item.GetValue<string>());
        else if (item is JsonObject obj) Find(obj)?.Apply(obj, ctx);
    }
}
