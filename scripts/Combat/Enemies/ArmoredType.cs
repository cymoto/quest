using System;
using Quest.Combat.Units;

namespace Quest.Combat.Enemies;

/// <summary>
/// Armored skeleton: the shared melee step in steel plate. Every hit loses `armor` damage, never below
/// `minDamage`; holy damage goes straight through the plate.
/// </summary>
public sealed class ArmoredType : MeleeType
{
    public const string TypeId = "armored_skeleton";

    public ArmoredType() : base(TypeId, "armored_skeleton") { }

    private static double Num(CombatSim sim, string key) => sim.Tuning.Num($"enemies.{TypeId}.{key}");

    public override double DamageTaken(EnemyUnit enemy, double damage, DamageKind kind, CombatSim sim) =>
        kind == DamageKind.Holy ? damage : Math.Max(Num(sim, "minDamage"), damage - Num(sim, "armor"));
}
