namespace Quest.Combat.Enemies;

/// <summary>Names of type-specific timers kept on EnemyUnit.Timers.</summary>
public static class EnemyTimers
{
    /// <summary>Seconds left of an archer's aim before it shoots.</summary>
    public const string Aim = "aim";
    /// <summary>Seconds until an archer may start aiming again.</summary>
    public const string Reload = "reload";
    /// <summary>Seconds until the boss calls in more skeletons.</summary>
    public const string Summon = "summon";
}
