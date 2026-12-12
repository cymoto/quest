using System.Linq;
using System.Text.Json.Nodes;
using Quest.Combat;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Tests;

/// <summary>Builds small fights for rules tests.</summary>
public static class CombatTestKit
{
    /// <summary>Real tuning with waves held off, so tests place enemies themselves.</summary>
    public static TuningData QuietTuning()
    {
        var tuning = TestData.Tuning();
        tuning.Root["general"]!["startPause"] = 100000;
        return tuning;
    }

    public static CombatSim Fight(TuningData tuning, params (string ClassKey, int Row, int Col)[] heroes)
    {
        var setup = new FightSetup { FightKey = "fight1", Seed = "test" };
        int player = 1;
        foreach (var (classKey, row, col) in heroes)
        {
            var hero = HeroSetup.Fresh(player++, classKey, tuning);
            hero.Start = new GridPos(row, col);
            setup.Heroes.Add(hero);
        }
        return new CombatSim(setup, tuning);
    }

    public static CombatSim Solo(string classKey, int row, int col) => Fight(QuietTuning(), (classKey, row, col));

    public static HeroUnit OnlyHero(this CombatSim sim) => sim.Heroes.Single();

    public static EnemyUnit Spawn(this CombatSim sim, string type, int row, int col, int facing = Facing.Left)
    {
        var enemy = sim.SpawnEnemyAt(sim.Registry.Get(type), new GridPos(row, col));
        enemy.Facing = facing;
        return enemy;
    }

    /// <summary>Clears every cooldown so the next ability use goes through.</summary>
    public static void Ready(this HeroUnit hero)
    {
        foreach (var slot in new[] { AbilitySlot.Basic, AbilitySlot.Skill, AbilitySlot.Ult }) hero.SetCooldown(slot, 0);
    }

    public static bool Use(this CombatSim sim, HeroUnit hero, AbilitySlot slot)
    {
        hero.Ready();
        return sim.UseAbility(hero.Id, slot);
    }

    /// <summary>Enters a prompt's arrows correctly.</summary>
    public static void AnswerPrompt(this HeroUnit hero)
    {
        foreach (var arrow in hero.Kit.ActivePrompt.Arrows.Skip(hero.Kit.ActivePrompt.Progress).ToList()) hero.Kit.PressArrow(arrow);
    }

    /// <summary>An arrow that is not the next one the prompt wants.</summary>
    public static Quest.Combat.Prompts.Arrow WrongArrow(this HeroUnit hero)
    {
        var prompt = hero.Kit.ActivePrompt;
        return (Quest.Combat.Prompts.Arrow)(((int)prompt.Arrows[prompt.Progress] + 1) % 4);
    }

    /// <summary>Steps the fight in small slices for this many seconds.</summary>
    public static void Run(this CombatSim sim, double seconds) => sim.Step(seconds);

    /// <summary>Waits out the hero's move delay so the next move goes through.</summary>
    public static bool Move(this CombatSim sim, HeroUnit hero, int dRow, int dCol)
    {
        hero.MoveCooldownLeft = 0;
        return sim.TryMove(hero.Id, dRow, dCol);
    }

    public static void Set(this TuningData tuning, string path, double value)
    {
        var parts = path.Split('.');
        JsonNode node = tuning.Root;
        foreach (var part in parts[..^1]) node = node![part];
        node![parts[^1]] = value;
    }
}
