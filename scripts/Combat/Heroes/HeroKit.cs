using System.Linq;
using Quest.Combat.Prompts;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Heroes;

/// <summary>
/// A class's three abilities and any state they need (the Pirate's cannon, the Cleric's faith).
/// The simulation checks cooldowns and down state; a kit only says what each ability does.
/// Each Use method returns true when the ability happened and should go on cooldown.
/// </summary>
public abstract class HeroKit
{
    protected HeroKit(HeroUnit hero, CombatSim sim)
    {
        Hero = hero;
        Sim = sim;
    }

    protected HeroUnit Hero { get; }
    protected CombatSim Sim { get; }

    /// <summary>A number from this class's section of tuning.json, e.g. Num("basicDmg").</summary>
    protected double Num(string key) => Sim.Tuning.Num($"{Hero.ClassKey}.{key}");

    public virtual double CooldownLength(AbilitySlot slot) => slot switch
    {
        AbilitySlot.Basic => Num("basicCd"),
        AbilitySlot.Skill => Num("skillCd"),
        _ => Num("ultCd"),
    };

    /// <summary>False while the hero is locked in place (reloading, breathing fire).</summary>
    public virtual bool CanMove => true;
    /// <summary>False while the hero is busy and can't use abilities.</summary>
    public virtual bool CanAct => true;

    public abstract bool UseBasic();
    public abstract bool UseSkill();
    public abstract bool UseUlt();

    public bool Use(AbilitySlot slot) => slot switch
    {
        AbilitySlot.Basic => UseBasic(),
        AbilitySlot.Skill => UseSkill(),
        _ => UseUlt(),
    };

    public virtual void Update(double dt) { }

    /// <summary>Lets the kit catch an attack before it lands (the Paladin's parry). True when caught.</summary>
    public virtual bool TryIntercept(IncomingAttack attack) => false;

    /// <summary>The player let go of an ability's button (the Cleric's charged holy arrow fires on release).</summary>
    public virtual void Release(AbilitySlot slot) { }

    /// <summary>The hero went down: let go of anything the kit is holding (a parry queue, a lance on its way).</summary>
    public virtual void OnDown() { }
    /// <summary>The hero's player left the fight. The kit lets go of what it holds, the same as going down.</summary>
    public virtual void OnLeave() => OnDown();
    public virtual void OnEnemyRemoved(EnemyUnit enemy) { }
    /// <summary>Something drains faith (a wraith's hit). Only the Cleric has faith; for everyone else it does nothing.</summary>
    public virtual void LoseFaith(double amount) { }
    /// <summary>Something knocked the hero about (the Grave Admiral's anchor): a charge in progress is lost.</summary>
    public virtual void Interrupt() { }
    /// <summary>A holy wave picked this enemy up: forget any attack it had waiting.</summary>
    public virtual void OnEnemyCarried(EnemyUnit enemy) { }

    // ---- arrow prompts ----

    /// <summary>The prompt this hero must answer now, or null.</summary>
    public virtual ArrowPrompt ActivePrompt => null;

    /// <summary>The local player entered an arrow on this hero's prompt (host-side answering).</summary>
    public virtual void PressArrow(Arrow arrow) { }

    /// <summary>A remote player's game reports pass or fail for this hero's prompt.</summary>
    public virtual void ResolvePrompt(bool passed) { }

    /// <summary>Adds class-specific details (loaded, busy, faith, charge) to the hero's snapshot.</summary>
    public virtual void FillState(HeroState state) { }

    /// <summary>Damages every enemy in the square in front. Always swings, even at nothing.</summary>
    protected bool HitSquareInFront(double baseDamage)
    {
        foreach (var enemy in Sim.Grid.EnemiesAt(Hero.Ahead()).ToList()) Sim.DamageEnemy(enemy, baseDamage, Hero);
        return true;
    }
}
