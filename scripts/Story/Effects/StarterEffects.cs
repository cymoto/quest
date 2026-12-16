namespace Quest.Story.Effects;

/// <summary>The starter set of effects from EVENT_FORMAT.md.</summary>
public static class StarterEffects
{
    public static void RegisterAll(EffectRegistry registry)
    {
        registry.Register(new StatEffect());
        registry.Register(new HealEffect());
        registry.Register(new HurtEffect());
        registry.Register(new ReadyEffect());
        registry.Register(new SpawnEffect());
        registry.Register(new RemoveEffect());
        registry.Register(new FightFlagEffect());
        registry.Register(new BossEffect());
        registry.Register(new SayEffect());
        registry.Register(new IfEffect());
        registry.Register(new AddTagEffect());
    }
}
