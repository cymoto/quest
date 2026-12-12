using System.Text.Json.Nodes;
using Quest.Core;

namespace Quest.Story.Effects;

/// <summary>{"spawn":"bone_hound","count":2}: add enemies to the next fight.</summary>
public sealed class SpawnEffect : IEffect
{
    public string Key => "spawn";

    public void Check(JsonObject e, EventChecker check, string where) => check.EnemyType(JsonRead.String(e, "spawn"), where);

    public void Apply(JsonObject e, StoryContext ctx)
    {
        var type = JsonRead.String(e, "spawn");
        int count = JsonRead.Int(e, "count", 1);
        ctx.Run.NextFight.AddSpawn(type, count);
        ctx.AddChip($"+{count} {ctx.Run.EnemyName(type)} next fight");
    }
}

/// <summary>{"remove":"skeleton","count":1}: take enemies out of the next fight.</summary>
public sealed class RemoveEffect : IEffect
{
    public string Key => "remove";

    public void Check(JsonObject e, EventChecker check, string where) => check.EnemyType(JsonRead.String(e, "remove"), where);

    public void Apply(JsonObject e, StoryContext ctx)
    {
        var type = JsonRead.String(e, "remove");
        int count = JsonRead.Int(e, "count", 1);
        ctx.Run.NextFight.AddRemove(type, count);
        ctx.AddChip($"-{count} {ctx.Run.EnemyName(type)} next fight");
    }
}

/// <summary>{"fight":"ambush"}: the next fight starts with ambush, headstart, shield or slow.</summary>
public sealed class FightFlagEffect : IEffect
{
    public string Key => "fight";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        if (System.Array.IndexOf(NextFightChanges.KnownFlags, JsonRead.String(e, "fight")) < 0)
            check.Problems.Error($"{where} has an unknown fight start '{e["fight"]}'.");
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        var flag = JsonRead.String(e, "fight");
        ctx.Run.NextFight.Flags.Add(flag);
        ctx.AddChip($"Next fight: {flag}");
    }
}

/// <summary>{"boss":-10}: boss HP up or down by that many percent.</summary>
public sealed class BossEffect : IEffect
{
    public string Key => "boss";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        if (!JsonRead.IsNumber(e["boss"])) check.Problems.Error($"{where} needs a percent number in 'boss'.");
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        double percent = JsonRead.Number(e, "boss");
        ctx.Run.BossHpPercent += percent;
        ctx.AddChip($"Boss HP {Chips.Signed(percent)}%");
    }
}
