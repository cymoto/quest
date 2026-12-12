using System;
using System.Linq;
using Quest.Combat.Heroes;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat;

/// <summary>Heroes: joining the fight, moving, abilities, damage, healing, shields, down and revive.</summary>
public sealed partial class CombatSim
{
    public HeroUnit Hero(int id) => Heroes.FirstOrDefault(h => h.Id == id);
    public HeroUnit HeroOfPlayer(int playerId) => Heroes.FirstOrDefault(h => h.PlayerId == playerId);

    /// <summary>Adds a hero at its start square (or the nearest free one) with skill and ult cooling down.</summary>
    public HeroUnit AddHero(HeroSetup setup)
    {
        var hero = new HeroUnit(NextId(), setup, FreeSquareNear(setup.Start ?? ClassStart(setup.ClassKey)));
        hero.Kit = HeroKits.Create(hero, this);
        StartCooldown(hero, AbilitySlot.Skill, "skill");
        StartCooldown(hero, AbilitySlot.Ult, "ult");
        Heroes.Add(hero);
        return hero;
    }

    /// <summary>A player left the game mid-fight: their hero leaves the grid (no bot takes over).</summary>
    public void RemovePlayer(int playerId)
    {
        var hero = HeroOfPlayer(playerId);
        if (hero == null) return;
        hero.Kit.OnLeave();
        Heroes.Remove(hero);
        RemotePlayers.Remove(playerId);
        Log.Info($"{hero.DisplayName} left the fight.");
    }

    private GridPos ClassStart(string classKey)
    {
        var start = Tuning.Ints($"{classKey}.start");
        return new GridPos(start[0], start[1]);
    }

    private GridPos FreeSquareNear(GridPos wanted)
    {
        if (Grid.IsFreeForHero(wanted)) return wanted;
        var squares = from r in Enumerable.Range(0, Grid.Rows)
                      from c in Enumerable.Range(0, Grid.Cols)
                      select new GridPos(r, c);
        return squares.Where(Grid.IsFreeForHero).OrderBy(p => p.DistanceTo(wanted)).First();
    }

    /// <summary>Skill and ult start at a share of their cooldown, unless a story effect made them start ready.</summary>
    private void StartCooldown(HeroUnit hero, AbilitySlot slot, string slotName)
    {
        bool ready = Setup.Changes.StartsReady(hero.ClassKey, slotName);
        double share = ready ? 0 : Tuning.Num("general.startCooldownFraction");
        hero.SetCooldown(slot, hero.Kit.CooldownLength(slot) * share);
    }

    public double CooldownRate(HeroUnit hero) => Stats.CooldownRate(hero.Stats.AGI);

    private void UpdateHeroes(double dt)
    {
        foreach (var hero in Heroes)
        {
            hero.MoveCooldownLeft = Math.Max(0, hero.MoveCooldownLeft - dt * hero.AuraRate);
            hero.TickShield(dt);
            if (hero.IsDown) continue;
            hero.TickCooldowns(dt, CooldownRate(hero) * hero.AuraRate);
            hero.Kit.Update(dt);
        }
    }

    // ---- inputs ----

    /// <summary>Moves one square if the move delay has passed and the square is free. Left/right also turns.</summary>
    public bool TryMove(int heroId, int dRow, int dCol)
    {
        var hero = Hero(heroId);
        if (hero == null || hero.IsDown || !hero.Kit.CanMove || hero.MoveCooldownLeft > 0) return false;
        if (dCol != 0) hero.Facing = Math.Sign(dCol);
        var target = hero.Pos.Step(dRow, dCol);
        if (!Grid.IsFreeForHero(target)) return false;
        var from = hero.Pos;
        hero.Pos = target;
        hero.MoveCooldownLeft = Tuning.Num("general.moveCooldown");
        Emit(new CombatEvent(CombatEventKind.HeroMoved, hero.Id, Pos: target, Amount: hero.Facing));
        CheckShotsMetByHero(hero, from);
        return true;
    }

    /// <summary>Uses an ability if the hero is up, not busy and the ability is off cooldown.</summary>
    public bool UseAbility(int heroId, AbilitySlot slot)
    {
        var hero = Hero(heroId);
        if (hero == null || hero.IsDown || !hero.Kit.CanAct || !hero.IsReady(slot)) return false;
        if (!hero.Kit.Use(slot)) return false;
        hero.SetCooldown(slot, hero.Kit.CooldownLength(slot));
        Emit(new CombatEvent(CombatEventKind.HeroAbility, hero.Id, Pos: hero.Pos, Text: slot.ToString()));
        return true;
    }

    /// <summary>The player let go of an ability's button.</summary>
    public void ReleaseAbility(int heroId, AbilitySlot slot)
    {
        var hero = Hero(heroId);
        if (hero == null || hero.IsDown) return;
        hero.Kit.Release(slot);
    }

    // ---- damage, healing, shields ----

    /// <summary>An enemy attack reaches a standing hero. The hero's kit may catch it (parry) first.</summary>
    public void AttackHero(HeroUnit hero, IncomingAttack attack)
    {
        if (hero.IsDown) return;
        if (hero.Kit.TryIntercept(attack)) return;
        LandAttack(hero, attack);
    }

    /// <summary>
    /// An attack that wasn't parried hits the hero, then its on-hit effect happens: the shot's own (an anchor drags)
    /// or else its attacker's (a wraith drains faith).
    /// </summary>
    public void LandAttack(HeroUnit hero, IncomingAttack attack)
    {
        DamageHero(hero, attack.Damage, attack.SourceId);
        if (attack.Projectile?.OnHitHero != null) attack.Projectile.OnHitHero(hero);
        else attack.Attacker?.Type.OnHitHero(attack.Attacker, hero, this);
    }

    /// <summary>DEF reduces the damage, then the shield absorbs what it can, then HP takes the rest.</summary>
    public void DamageHero(HeroUnit hero, double rawDamage, int sourceId)
    {
        if (hero.IsDown) return;
        double afterDef = Stats.DamageTaken(rawDamage, hero.Stats.DEF);
        double toHp = hero.AbsorbWithShield(afterDef);
        hero.Hp -= toHp;
        if (hero.Invulnerable) hero.Hp = Math.Max(1, hero.Hp);
        Emit(new CombatEvent(CombatEventKind.HeroDamaged, hero.Id, sourceId, afterDef, hero.Pos));
        if (hero.Hp <= 0) DownHero(hero);
    }

    public void HealHero(HeroUnit target, double amount, HeroUnit healer)
    {
        if (target.IsDown) return;
        double healed = Math.Min(amount, target.MaxHp - target.Hp);
        target.Hp += healed;
        if (healer != null) healer.Totals.HealingDone += healed;
        Emit(new CombatEvent(CombatEventKind.HeroHealed, target.Id, healer?.Id ?? 0, healed, target.Pos));
    }

    public void GiveShield(HeroUnit hero, double amount, double seconds)
    {
        if (hero.IsDown) return;
        hero.AddShield(amount, seconds);
        Emit(new CombatEvent(CombatEventKind.HeroShielded, hero.Id, Amount: hero.Shield, Pos: hero.Pos));
    }

    private void DownHero(HeroUnit hero)
    {
        hero.GoDown();
        hero.Kit.OnDown();
        Emit(new CombatEvent(CombatEventKind.HeroDown, hero.Id, Pos: hero.Pos));
    }

    public void ReviveHero(HeroUnit target, double hp, HeroUnit healer)
    {
        if (!target.IsDown) return;
        target.Revive(hp);
        if (healer != null) healer.Totals.HealingDone += target.Hp;
        Emit(new CombatEvent(CombatEventKind.HeroRevived, target.Id, healer?.Id ?? 0, target.Hp, target.Pos));
    }
}
