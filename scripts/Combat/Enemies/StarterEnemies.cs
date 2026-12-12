using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>The enemy types in PLAN.md section 6.2.</summary>
public static class StarterEnemies
{
    public const string Skeleton = "skeleton";
    public const string Spearman = "spearman";
    public const string Archer = "skeleton_archer";
    public const string Boss = "boss";
    public const string RockTroll = "rock_troll";
    public const string ClubTroll = "club_troll";
    public const string IceWizard = "ice_wizard";
    public const string Necromancer = "necromancer";

    public static void RegisterAll(EnemyRegistry registry, TuningData tuning)
    {
        registry.Register(new MeleeType(Skeleton, "skeleton"));
        registry.Register(new SpearmanType());
        registry.Register(new ArcherType());
        registry.Register(new RockTrollType());
        registry.Register(new MeleeType(ClubTroll, "club_troll"));
        registry.Register(new IceWizardType());
        registry.Register(new NecromancerType());
        registry.Register(new BossType(tuning.Num("enemies.boss.drawScale")));
        registry.Register(new ArmoredType());
        registry.Register(new HoundType());
        registry.Register(new PowderKegType());
        registry.Register(new WraithType());
        registry.Register(new BogSlimeType());
        registry.Register(new GraveWormType());
        registry.Register(new MeleeType("slimeling", "slimeling"));
        registry.Register(new TrollKingType(tuning));
        registry.Register(new BoneLichType(tuning));
        registry.Register(new SoulCrystalType());
        registry.Register(new GraveAdmiralType(tuning));
    }
}
