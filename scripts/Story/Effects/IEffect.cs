using System.Text.Json.Nodes;

namespace Quest.Story.Effects;

/// <summary>
/// One kind of story effect, recognised by its key in the effect object (e.g. "stat" in
/// {"stat":"STR","add":5,"to":"voters"}).
/// </summary>
public interface IEffect
{
    string Key { get; }

    /// <summary>Checks the effect's fields at load time and reports problems.</summary>
    void Check(JsonObject effect, EventChecker check, string where);

    /// <summary>Does the effect: changes the run and writes chips or lines into the outcome.</summary>
    void Apply(JsonObject effect, StoryContext ctx);
}
