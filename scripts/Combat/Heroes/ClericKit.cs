using System;
using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.Combat.Heroes;

/// <summary>
/// Cleric (the priest): Censer (hits the square in front); Holy arrow (hold to kneel and pray for up to 5 s,
/// release to fire an arrow through every enemy ahead, weak but filling her faith meter per enemy hit);
/// Heal (no cooldown: empties the faith meter to heal or revive the hero in front, scaled by how full it was,
/// after an 8-arrow prompt when a player controls her).
/// </summary>
public sealed class ClericKit : HeroKit
{
    private readonly FaithMeter _faith;
    private readonly ChargeCurve _curve;
    private double _chargeSeconds = NotCharging;
    private ArrowPrompt _healPrompt;
    private HeroUnit _healTarget;
    private double _healAmount;

    private const double NotCharging = -1;

    public ClericKit(HeroUnit hero, CombatSim sim) : base(hero, sim)
    {
        _faith = new FaithMeter(Num("faith.startOfFight"), Num("faith.max"));
        _curve = new ChargeCurve(Num("holyArrow.maxCharge"), Num("holyArrow.curveBase"));
    }

    public FaithMeter Meter => _faith;
    public double Faith => _faith.Value;
    public bool IsCharging => _chargeSeconds >= 0;
    public double ChargeSeconds => Math.Max(0, _chargeSeconds);
    public override ArrowPrompt ActivePrompt => _healPrompt;

    /// <summary>Seconds she is still busy after firing (she stands back up).</summary>
    private double _busyLeft;

    /// <summary>She can't move or use other abilities while kneeling to charge, or just after firing.</summary>
    public override bool CanMove => !IsCharging && _busyLeft <= 0;
    public override bool CanAct => !IsCharging && _busyLeft <= 0;

    /// <summary>The holy arrow's cooldown starts when she fires; the heal has none.</summary>
    public override double CooldownLength(AbilitySlot slot) => slot switch
    {
        AbilitySlot.Skill => Num("holyArrow.cd"),
        AbilitySlot.Ult => 0,
        _ => base.CooldownLength(slot),
    };

    public override bool UseBasic() => HitSquareInFront(Num("basicDmg"));

    // ---- holy arrow ----

    /// <summary>Starts charging. Returns false because the cooldown only starts when she fires.</summary>
    public override bool UseSkill()
    {
        _chargeSeconds = 0;
        Sim.Emit(new CombatEvent(CombatEventKind.ChargeStarted, Hero.Id, Pos: Hero.Pos));
        return false;
    }

    public override void Release(AbilitySlot slot)
    {
        if (slot != AbilitySlot.Skill || !IsCharging) return;
        double charge = _chargeSeconds;
        _chargeSeconds = NotCharging;
        FireHolyArrow(charge);
        _busyLeft = Num("holyArrow.afterFireBusy");
        Hero.SetCooldown(AbilitySlot.Skill, CooldownLength(AbilitySlot.Skill));
        Sim.Emit(new CombatEvent(CombatEventKind.ChargeReleased, Hero.Id, Amount: charge, Pos: Hero.Pos));
    }

    private void FireHolyArrow(double charge)
    {
        double damage = _curve.Value(Num("holyArrow.minDmg"), Num("holyArrow.maxDmg"), charge);
        double faithPerHit = _curve.Value(Num("holyArrow.minFaith"), Num("holyArrow.maxFaith"), charge);
        var arrow = Sim.ShootFromHero(Hero, ProjectileKind.HolyArrow, Hero.Pos.Row, Num("holyArrow.speed"), damage, pierces: true);
        arrow.SizeStep = SizeStep(charge);
        arrow.OnHitEnemy = _ => AddFaith(faithPerHit);
    }

    /// <summary>One art size per equal slice of the full charge (11 sizes: one per half second).</summary>
    private int SizeStep(double charge)
    {
        int steps = (int)Num("holyArrow.sizeSteps");
        return (int)Math.Round(charge / _curve.FullCharge * (steps - 1));
    }

    public override void LoseFaith(double amount) => AddFaith(-amount);

    private void AddFaith(double amount)
    {
        _faith.Add(amount);
        Sim.Emit(new CombatEvent(CombatEventKind.FaithChanged, Hero.Id, Amount: _faith.Value, Pos: Hero.Pos));
    }

    // ---- heal ----

    /// <summary>
    /// Needs enough faith, a hero in front and no heal prompt already waiting, else it fails and the meter
    /// stays. Casting empties the meter; the heal is the full amount times how full it was.
    /// </summary>
    public override bool UseUlt()
    {
        var target = Sim.Grid.HeroAt(Hero.Ahead());
        if (_healPrompt != null || target == null || _faith.Value < Num("faith.ultMinFaith")) return false;
        double amount = Num("faith.ultHealAtFull") * _faith.Empty();
        Sim.Emit(new CombatEvent(CombatEventKind.FaithChanged, Hero.Id, Amount: 0, Pos: Hero.Pos));
        if (Hero.PlayerControlled) StartHealPrompt(target, amount);
        else LandHeal(target, amount);
        return true;
    }

    private void StartHealPrompt(HeroUnit target, double amount)
    {
        _healTarget = target;
        _healAmount = amount;
        _healPrompt = ArrowPrompt.Random("heal", (int)Num("ultArrows"), Num("ultWindow"), Sim.Rng).WithAllowance(Hero, Sim);
        Sim.Emit(new CombatEvent(CombatEventKind.PromptStarted, Hero.Id, target.Id, Pos: Hero.Pos, Text: "heal"));
    }

    private void LandHeal(HeroUnit target, double amount)
    {
        if (target.IsDown) Sim.ReviveHero(target, amount, Hero);
        else Sim.HealHero(target, amount, Hero);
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
        var (target, amount) = (_healTarget, _healAmount);
        EndHealPrompt();
        Sim.Emit(new CombatEvent(CombatEventKind.PromptPassed, Hero.Id, target.Id, Pos: Hero.Pos, Text: "Heal!"));
        LandHeal(target, amount);
    }

    /// <summary>Timer ran out: no heal, and the meter stays empty.</summary>
    private void FailHeal()
    {
        EndHealPrompt();
        Sim.Emit(new CombatEvent(CombatEventKind.PromptFailed, Hero.Id, Pos: Hero.Pos, Text: "Heal failed"));
    }

    private void EndHealPrompt()
    {
        _healPrompt = null;
        _healTarget = null;
        _healAmount = 0;
    }

    // ---- shared ----

    public override void Update(double dt)
    {
        if (IsCharging) _chargeSeconds = Math.Min(_chargeSeconds + dt, _curve.FullCharge);
        _busyLeft = Math.Max(0, _busyLeft - dt);
        if (_healPrompt == null) return;
        _healPrompt.Tick(dt);
        if (_healPrompt.IsExpired) FailHeal();
    }

    /// <summary>Being hooked cancels a charge with no cooldown and no arrow.</summary>
    public override void Interrupt()
    {
        if (!IsCharging) return;
        _chargeSeconds = NotCharging;
        Sim.Emit(new CombatEvent(CombatEventKind.ChargeReleased, Hero.Id, Amount: 0, Pos: Hero.Pos, Text: "interrupted"));
    }

    /// <summary>Going down cancels a charge with no cooldown, and any heal prompt.</summary>
    public override void OnDown()
    {
        _chargeSeconds = NotCharging;
        EndHealPrompt();
    }

    public override void FillState(HeroState state)
    {
        state.Faith = _faith.Value;
        state.FaithMax = _faith.Max;
        state.ChargeSeconds = IsCharging ? _chargeSeconds : -1;
        state.ChargeMax = _curve.FullCharge;
    }
}
