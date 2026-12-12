using Quest.Core;

namespace Quest.Combat.Enemies;

/// <summary>The enemy types in PLAN.md section 6.2.</summary>
public static class StarterEnemies
{
    public const string Skeleton = "skeleton";
    public const string Spearman = "spearman";
    public const string Archer = "skeleton_archer";
    public const string Boss = "boss";

    public static void RegisterAll(EnemyRegistry registry, TuningData tuning)
    {
        registry.Register(new MeleeType(Skeleton, "skeleton"));
        registry.Register(new SpearmanType());
        registry.Register(new ArcherType());
        registry.Register(new BossType(tuning.Num("enemies.boss.drawScale")));
        registry.Register(new PlaceholderType("armored_skeleton", tuning.Has("enemies.armored_skeleton.hp")));
        registry.Register(new PlaceholderType("bone_hound", tuning.Has("enemies.bone_hound.hp")));
    }
}
