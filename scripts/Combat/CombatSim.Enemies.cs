using System;
using System.Linq;
using Quest.Combat.Enemies;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>Enemies: spawning, stepping, moving, striking, taking damage and dying.</summary>
public sealed partial class CombatSim
{
    public EnemyUnit Enemy(int id) => Enemies.FirstOrDefault(e => e.Id == id);

    public int LivingArcherCount() => Enemies.Count(e => !e.IsDead && e.Type.IsArcher);

    /// <summary>How many enemies of this type id are alive (the boss isn't counted).</summary>
    public int LivingCount(string typeId) => Enemies.Count(e => !e.IsDead && !e.IsBoss && e.Type.Id == typeId);

    /// <summary>Spawns an enemy on the spawn column in a random row with no hero. Null when every row is taken.</summary>
    public EnemyUnit SpawnEnemy(string typeId)
    {
        int col = SpawnColumn;
        var rows = Grid.RowsWithNoHeroAt(col);
        if (rows.Count == 0) return null;
        return SpawnEnemyAt(Registry.Get(typeId), new GridPos(Rng.Pick(rows), col));
    }

    public EnemyUnit SpawnEnemyAt(EnemyType type, GridPos pos, double hpPercent = 0)
    {
        var enemy = new EnemyUnit(NextId(), type, pos, type.Stats(this).WithHpPercent(hpPercent));
        Enemies.Add(enemy);
        type.OnSpawn(enemy, this);
        Emit(new CombatEvent(CombatEventKind.EnemySpawned, enemy.Id, Pos: pos, Text: type.Id));
        return enemy;
    }

    /// <summary>The fight's boss type arrives with its wave, named after the run's villain, HP changed by story events.</summary>
    public EnemyUnit SpawnBoss()
    {
        var rows = Grid.RowsWithNoHeroAt(SpawnColumn);
        if (rows.Count == 0) rows = Enumerable.Range(0, Grid.Rows).ToList();
        var boss = SpawnEnemyAt(Registry.Get(Plan.BossType), new GridPos(Rng.Pick(rows), SpawnColumn), Setup.BossHpPercent);
        boss.IsBoss = true;
        boss.DisplayName = Setup.BossName;
        return boss;
    }

    /// <summary>The row auras of this frame (ice wizard slow, necromancer buff).</summary>
    public RowAuras Auras { get; private set; } = new();

    /// <summary>
    /// Works out this frame's auras and applies them to every hero and enemy. A hero slowed by both a row aura and
    /// a timed slow (the lich's frost lance) gets the stronger of the two, not both.
    /// </summary>
    private void UpdateAuras(double dt)
    {
        Auras = new RowAuras();
        foreach (var enemy in Enemies.Where(e => !e.IsDead)) enemy.Type.AddAuras(enemy, Auras, this);
        foreach (var hero in Heroes)
        {
            hero.TickTimedSlow(dt);
            hero.AuraRate = Math.Min(Auras.HeroRate(hero.Pos.Row), hero.TimedSlowRate);
        }
    }

    /// <summary>Enemies act at full speed, slower during the fight-start slow, faster when buffed.</summary>
    private void UpdateEnemySpeeds()
    {
        double startSlow = StartSlowLeft > 0 ? Tuning.Num("story.fightStart.slowMult") : 1;
        foreach (var enemy in Enemies)
        {
            var (damage, speed) = Auras.BuffFor(enemy);
            enemy.DamageMult = damage;
            enemy.SpeedFactor = startSlow * speed * enemy.Type.SpeedMult(enemy);
        }
    }

    private void UpdateEnemies(double dt)
    {
        foreach (var enemy in Enemies.ToList())
        {
            if (!enemy.IsDead) enemy.Type.UpdateAlways(enemy, dt * enemy.SpeedFactor, this);
            if (enemy.IsDead || enemy.Frozen || enemy.Carried) continue;
            double localDt = dt * enemy.SpeedFactor;
            enemy.Type.Update(enemy, localDt, this);
            enemy.StepTimer += localDt;
            if (enemy.StepTimer < enemy.StepInterval) continue;
            enemy.StepTimer -= enemy.StepInterval;
            enemy.Type.Act(enemy, this);
        }
    }

    public void MoveEnemy(EnemyUnit enemy, GridPos to)
    {
        var from = enemy.Pos;
        enemy.Pos = to;
        Emit(new CombatEvent(CombatEventKind.EnemyMoved, enemy.Id, Pos: to, Amount: enemy.Facing));
        CheckShotsMetByEnemy(enemy, from);
    }

    public void TurnEnemy(EnemyUnit enemy)
    {
        enemy.Facing = -enemy.Facing;
        Emit(new CombatEvent(CombatEventKind.EnemyTurned, enemy.Id, Pos: enemy.Pos, Amount: enemy.Facing));
    }

    public void EnemyStrikes(EnemyUnit enemy, HeroUnit hero)
    {
        double damage = enemy.AttackDamage;
        Emit(new CombatEvent(CombatEventKind.EnemyStruck, enemy.Id, hero.Id, damage, enemy.Pos));
        AttackHero(hero, new IncomingAttack(enemy, null, damage));
    }

    /// <summary>
    /// A hero damages an enemy: the hero's STR scales it, the enemy's own defences (armor) reduce it, its shield
    /// soaks it next, and leftover damage from the hit that breaks the shield goes to HP. Nothing happens when this
    /// kind of damage can't touch it (a faded wraith).
    /// </summary>
    public void DamageEnemy(EnemyUnit enemy, double baseDamage, HeroUnit source, DamageKind kind = DamageKind.Normal)
    {
        if (enemy.IsDead || !enemy.Type.CanBeHit(enemy, kind)) return;
        double damage = source != null ? Stats.DamageDealt(baseDamage, source.Stats.STR) : baseDamage;
        damage = enemy.Type.DamageTaken(enemy, damage, kind, this);
        double toHp = DamageEnemyShield(enemy, damage);
        enemy.Hp = Math.Max(0, enemy.Hp - toHp);
        if (source != null) source.Totals.DamageDealt += damage;
        Emit(new CombatEvent(CombatEventKind.EnemyDamaged, enemy.Id, source?.Id ?? 0, damage, enemy.Pos));
        if (enemy.IsDead) OnEnemyDied(enemy);
    }

    /// <summary>Kills an enemy outright (a powder keg that has blown itself up).</summary>
    public void KillEnemy(EnemyUnit enemy)
    {
        if (enemy.IsDead) return;
        enemy.Hp = 0;
        OnEnemyDied(enemy);
    }

    private void OnEnemyDied(EnemyUnit enemy)
    {
        Emit(new CombatEvent(CombatEventKind.EnemyDied, enemy.Id, Pos: enemy.Pos));
        enemy.Type.OnDeath(enemy, this);
    }

    private double DamageEnemyShield(EnemyUnit enemy, double damage)
    {
        if (enemy.Shield <= 0) return damage;
        double absorbed = Math.Min(enemy.Shield, damage);
        enemy.Shield -= absorbed;
        if (enemy.Shield <= 0) BreakShield(enemy);
        return damage - absorbed;
    }

    private void BreakShield(EnemyUnit enemy)
    {
        enemy.Shield = 0;
        if (enemy.Type.BrokenSheet != null) enemy.Sheet = enemy.Type.BrokenSheet;
        Emit(new CombatEvent(CombatEventKind.EnemyShieldBroken, enemy.Id, Pos: enemy.Pos, Text: enemy.Sheet));
    }

    private void RemoveDeadEnemies()
    {
        var dead = Enemies.Where(e => e.IsDead).ToList();
        foreach (var enemy in dead)
        {
            Enemies.Remove(enemy);
            foreach (var hero in Heroes) hero.Kit.OnEnemyRemoved(enemy);
        }
    }
}
