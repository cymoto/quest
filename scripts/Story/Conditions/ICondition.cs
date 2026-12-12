using System.Text.Json.Nodes;

namespace Quest.Story.Conditions;

/// <summary>One kind of condition, recognised by its key in the condition object (e.g. "share" in {"share":0.75}).</summary>
public interface ICondition
{
    string Key { get; }
    void Check(JsonObject condition, EventChecker check, string where);
    bool Test(JsonObject condition, StoryContext ctx);
}
