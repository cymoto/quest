using System.Text.Json.Nodes;

namespace Quest.Story.Effects;

/// <summary>
/// {"addTag":"wolf_friends"}: the run remembers this outcome as a tag. Later choices can ask for it with the
/// {"hasTag":...} condition, so feeding the wolves now can bring them back to help later. Silent: no chip.
/// </summary>
public sealed class AddTagEffect : IEffect
{
    public string Key => "addTag";

    public void Check(JsonObject e, EventChecker check, string where)
    {
        if (string.IsNullOrWhiteSpace(JsonRead.String(e, "addTag"))) check.Problems.Error($"{where} needs a tag name in 'addTag'.");
    }

    public void Apply(JsonObject e, StoryContext ctx) => ctx.Run.Tags.Add(JsonRead.String(e, "addTag"));
}
