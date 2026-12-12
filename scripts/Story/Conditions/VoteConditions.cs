using System.Text.Json.Nodes;

namespace Quest.Story.Conditions;

/// <summary>{"votes":2}: at least that many players voted for this choice.</summary>
public sealed class VotesCondition : ICondition
{
    public string Key => "votes";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (!JsonRead.IsNumber(c["votes"])) check.Problems.Error($"{where} needs a number in 'votes'.");
    }

    public bool Test(JsonObject c, StoryContext ctx) => ctx.Voters.Count >= JsonRead.Int(c, "votes");
}

/// <summary>{"share":0.75}: at least that share of the party voted for it.</summary>
public sealed class ShareCondition : ICondition
{
    public string Key => "share";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        double share = JsonRead.Number(c, "share", -1);
        if (share < 0 || share > 1) check.Problems.Error($"{where} needs a share from 0 to 1.");
    }

    public bool Test(JsonObject c, StoryContext ctx) =>
        ctx.Party.Count > 0 && (double)ctx.Voters.Count / ctx.Party.Count >= JsonRead.Number(c, "share") - 1e-9;
}

/// <summary>{"unanimous":true}: everyone voted for it.</summary>
public sealed class UnanimousCondition : ICondition
{
    public string Key => "unanimous";

    public void Check(JsonObject c, EventChecker check, string where)
    {
        if (!JsonRead.IsBool(c["unanimous"])) check.Problems.Error($"{where} needs true or false in 'unanimous'.");
    }

    public bool Test(JsonObject c, StoryContext ctx)
    {
        bool everyone = ctx.Party.Count > 0 && ctx.Voters.Count == ctx.Party.Count;
        return everyone == c["unanimous"]!.GetValue<bool>();
    }
}
