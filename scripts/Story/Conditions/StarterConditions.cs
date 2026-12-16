namespace Quest.Story.Conditions;

/// <summary>The starter set of conditions from EVENT_FORMAT.md. A plain class name is built into the registry.</summary>
public static class StarterConditions
{
    public static void RegisterAll(ConditionRegistry registry)
    {
        registry.Register(new HasCondition());
        registry.Register(new VotesCondition());
        registry.Register(new ShareCondition());
        registry.Register(new UnanimousCondition());
        registry.Register(new PartySizeCondition());
        registry.Register(new ChanceCondition());
        registry.Register(new StatCondition());
        registry.Register(new StatChanceCondition());
        registry.Register(new HasTagCondition());
        registry.Register(new AllCondition());
        registry.Register(new AnyCondition());
        registry.Register(new NotCondition());
    }
}
