using System.Text.Json.Nodes;

namespace Quest.Story.Effects;

/// <summary>{"say":"text"}: narration, the same as a plain string.</summary>
public sealed class SayEffect : IEffect
{
    public string Key => "say";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        var text = JsonRead.String(e, "say");
        if (text == null) check.Problems.Error($"{where} needs text in 'say'.");
        else check.Text(text, where);
    }

    public void Apply(JsonObject e, StoryContext ctx) => ctx.Narrate(JsonRead.String(e, "say"));
}

/// <summary>{"if":cond,"then":[...],"else":[...]}: run one list or the other. Can nest.</summary>
public sealed class IfEffect : IEffect
{
    public string Key => "if";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        check.Condition(e["if"], $"{where}.if");
        check.EffectList(e["then"], $"{where}.then");
        check.EffectList(e["else"], $"{where}.else");
    }

    public void Apply(JsonObject e, StoryContext ctx)
    {
        bool met = ctx.Rules.Conditions.Test(e["if"], ctx);
        ctx.RunList(met ? e["then"] : e["else"]);
    }
}
