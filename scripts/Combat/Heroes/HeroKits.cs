using System;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Heroes;

/// <summary>Makes the right kit for a hero's class.</summary>
public static class HeroKits
{
    public static HeroKit Create(HeroUnit hero, CombatSim sim) => hero.ClassKey switch
    {
        HeroClasses.Paladin => new PaladinKit(hero, sim),
        HeroClasses.Cleric => new ClericKit(hero, sim),
        HeroClasses.Elf => new ElfKit(hero, sim),
        HeroClasses.Pirate => new PirateKit(hero, sim),
        _ => throw new ArgumentException($"No kit for class '{hero.ClassKey}'."),
    };
}
