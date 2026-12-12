using System;
using System.Collections.Generic;
using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story.Targets;

/// <summary>
/// Target handlers keyed by name: each turns a "to" value into the heroes an effect applies to.
/// A missing "to" means the whole party.
/// </summary>
public sealed class TargetRegistry
{
    public const string Default = "party";

    private readonly Dictionary<string, Func<StoryContext, IReadOnlyList<PartyMember>>> _byName = new();

    public void Register(string name, Func<StoryContext, IReadOnlyList<PartyMember>> resolve) => _byName[name] = resolve;

    public bool Has(string name) => _byName.ContainsKey(name);

    public IReadOnlyList<PartyMember> Resolve(JsonNode to, StoryContext ctx)
    {
        var name = JsonRead.String(to) ?? Default;
        return _byName.TryGetValue(name, out var resolve) ? resolve(ctx) : Array.Empty<PartyMember>();
    }
}
