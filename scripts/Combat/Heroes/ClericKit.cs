using System.Linq;
using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// Cleric: Censer (hits the square in front), Drain (slows enemies ahead in her row and heals her for each),
/// Heal (heals or revives the hero in front; a player-controlled Cleric must first enter an arrow prompt).
/// </summary>
public sealed class ClericKit : HeroKit
{
    private double _drainLeft;
    private double _drainTickTimer;
    private ArrowPrompt _healPrompt;
    private HeroUnit _healTarget;

    public ClericKit(HeroUnit hero, CombatSim sim) : base(hero, sim) { }

    public bool IsDraining => _drainLeft > 0;
    public override ArrowPrompt ActivePrompt => _healPrompt;

    public override bool UseBasic() => HitSquareInFront(Num("basicDmg"));

    // ---- Drain ----

    public override bool UseSkill()
    {
        _drainLeft = Num("drainDuration");
        _drainTickTimer = Num("drainTick");
        Sim.Emit(new CombatEvent(CombatEventKind.DrainStarted, Hero.Id, Pos: Hero.Pos));
        return true;
    }

    private System.Collections.Generic.List<EnemyUnit> DrainedEnemies() =>
        Sim.Grid.EnemiesAhead(Hero.Pos, Hero.Facing).ToList();

    public override void SlowEnemies()
    {
        if (!IsDraining) return;
        foreach (var enemy in DrainedEnemies()) enemy.SpeedFactor *= Num("drainSpeedMult");
    }

    private void UpdateDrain(double dt)
    {
        if (!IsDraining) return;
        _drainLeft -= dt;
        _drainTickTimer -= dt;
        while (_drainTickTimer <= 0)
        {
            _drainTickTimer += Num("drainTick");
            PayDrainHeal();
        }
        if (_drainLeft <= 0) StopDrain();
    }

    /// <summary>4 HP per drained enemy per second, paid every tick.</summary>
    private void PayDrainHeal()
    {
        int drained = DrainedEnemies().Count;
        if (drained > 0) Sim.HealHero(Hero, Num("drainHeal") * drained * Num("drainTick"), Hero);
    }

    private void StopDrain()
    {
        _drainLeft = 0;
        Sim.Emit(new CombatEvent(CombatEventKind.DrainEnded, Hero.Id, Pos: Hero.Pos));
    }

    // ---- Heal ----

    /// <summary>Fails without going on cooldown when nobody is in front.</summary>
    public override bool UseUlt()
    {
        var target = Sim.Grid.HeroAt(Hero.Ahead());
        if (target == null) return false;
        if (Hero.PlayerControlled) StartHealPrompt(target);
        else LandHeal(target);
        return true;
    }

    private void StartHealPrompt(HeroUnit target)
    {
        _healTarget = target;
        _healPrompt = ArrowPrompt.Random("heal", (int)Num("ultArrows"), Num("ultWindow"), Sim.Rng).WithAllowance(Hero, Sim);
        Sim.Emit(new CombatEvent(CombatEventKind.PromptStarted, Hero.Id, target.Id, Pos: Hero.Pos, Text: "heal"));
    }

    private void LandHeal(HeroUnit target)
    {
        if (target.IsDown) Sim.ReviveHero(target, Num("ultHeal"), Hero);
        else Sim.HealHero(target, Num("ultHeal"), Hero);
    }

    public override void PressArrow(Arrow arrow)
    {
        if (_healPrompt == null) return;
        var result = _healPrompt.Press(arrow);
        if (result == PromptPress.Completed) PassHeal();
        else if (result != PromptPress.Ignored)
            Sim.Emit(new CombatEvent(CombatEventKind.PromptProgress, Hero.Id, Amount: _healPrompt.Progress, Pos: Hero.Pos));
    }

    public override void ResolvePrompt(bool passed)
    {
        if (_healPrompt == null) return;
        if (passed) PassHeal();
        else FailHeal();
    }

    private void PassHeal()
    {
        var target = _healTarget;
        EndHealPrompt();
        Sim.Emit(new CombatEvent(CombatEventKind.PromptPassed, Hero.Id, target.Id, Pos: Hero.Pos, Text: "Heal!"));
        LandHeal(target);
    }

    /// <summary>Timer ran out: no heal, but the ult stays on cooldown.</summary>
    private void FailHeal()
    {
        EndHealPrompt();
        Sim.Emit(new CombatEvent(CombatEventKind.PromptFailed, Hero.Id, Pos: Hero.Pos, Text: "Heal failed"));
    }

    private void EndHealPrompt()
    {
        _healPrompt = null;
        _healTarget = null;
    }

    // ---- shared ----

    public override void Update(double dt)
    {
        UpdateDrain(dt);
        if (_healPrompt == null) return;
        _healPrompt.Tick(dt);
        if (_healPrompt.IsExpired) FailHeal();
    }

    public override void OnDown()
    {
        if (IsDraining) StopDrain();
        EndHealPrompt();
    }

    public override void FillState(HeroState state) => state.Draining = IsDraining;
}
