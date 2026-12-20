namespace Quest.Combat;

/// <summary>What happened, for scenes to draw and the host to send to clients.</summary>
public enum CombatEventKind
{
    HeroMoved, HeroAbility, HeroDamaged, HeroHealed, HeroDown, HeroRevived, HeroShielded,
    EnemySpawned, EnemyMoved, EnemyTurned, EnemyStruck, EnemyDamaged, EnemyShieldBroken, EnemyDied,
    EnemyAiming, EnemyShot, EnemyCast, EnemyCarried, EnemyLeapt, EnemyFuseLit, Explosion, EnemySurfaced,
    EnemyImmune, BossPhaseChanged, ScreenShake, BoulderLanded, FrostBeam, TideWave, HeroPushed,
    ProjectileSpawned, ProjectileHit, ProjectileEnded, ProjectileStuck,
    FireStarted, FireEnded, ChargeStarted, ChargeReleased, FaithChanged, ReloadStarted, ReloadDone,
    HolyLance, HolyWaveStarted, HammerLanded, GrapeShot, PromptStarted, PromptProgress, PromptPassed, PromptFailed,
    WaveStarted, FightWon, FightLost,
}

/// <summary>
/// One thing that happened in the simulation. A flat record so it is easy to log and to send over the network.
/// UnitId is the hero or enemy it is about; OtherId is the second party (attacker, projectile) when there is one.
/// </summary>
public sealed record CombatEvent(
    CombatEventKind Kind,
    int UnitId = 0,
    int OtherId = 0,
    double Amount = 0,
    GridPos Pos = default,
    string Text = "")
{
    public override string ToString() => $"{Kind} unit {UnitId} other {OtherId} amount {Amount:0.#} at {Pos} {Text}";
}
