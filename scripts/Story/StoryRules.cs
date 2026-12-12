using Quest.Story.Conditions;
using Quest.Story.Effects;
using Quest.Story.Targets;

namespace Quest.Story;

/// <summary>
/// The three handler registries story events use. Adding a new kind of effect, condition or target means
/// writing one handler class and registering it here; the JSON format doesn't change.
/// </summary>
public sealed class StoryRules
{
    public EffectRegistry Effects { get; } = new();
    public ConditionRegistry Conditions { get; } = new();
    public TargetRegistry Targets { get; } = new();

    public static StoryRules CreateDefault()
    {
        var rules = new StoryRules();
        StarterEffects.RegisterAll(rules.Effects);
        StarterConditions.RegisterAll(rules.Conditions);
        StarterTargets.RegisterAll(rules.Targets);
        return rules;
    }
}
