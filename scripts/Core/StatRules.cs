namespace Quest.Core;

/// <summary>The four stat formulas from PLAN.md section 5.1, with their numbers from tuning.json "stats".</summary>
public sealed class StatRules
{
    private readonly TuningData _tuning;

    public StatRules(TuningData tuning) => _tuning = tuning;

    private double DamagePerStr => _tuning.Num("stats.dmgPerSTR");
    private double DefHalf => _tuning.Num("stats.defHalf");
    private double AgiPerPoint => _tuning.Num("stats.agiPerPoint");
    private double HpPerFai => _tuning.Num("stats.hpPerFAI");

    /// <summary>STR: damage dealt × (1 + STR × 0.03).</summary>
    public double DamageDealt(double baseDamage, int str) => baseDamage * (1 + str * DamagePerStr);

    /// <summary>DEF: damage taken × 50 / (50 + DEF), so 50 DEF halves it.</summary>
    public double DamageTaken(double damage, int def) => damage * DefHalf / (DefHalf + def);

    /// <summary>AGI: cooldowns count down at this speed; the Pirate's reload time is divided by it.</summary>
    public double CooldownRate(int agi) => 1 + agi * AgiPerPoint;

    /// <summary>FAI: max HP = base HP + FAI × 5.</summary>
    public double MaxHp(double baseHp, int fai) => baseHp + fai * HpPerFai;

    /// <summary>How much max (and current) HP moves when FAI changes by this much.</summary>
    public double HpForFaiChange(int faiDelta) => faiDelta * HpPerFai;
}
