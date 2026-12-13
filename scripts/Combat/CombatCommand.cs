using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.Combat;

/// <summary>
/// The kinds of request a player can send to the fight: step to a square, start an ability, let go of a held
/// (charged) ability, press an arrow in a prompt, or report how a prompt ended.
/// </summary>
public enum CombatCommandKind { Move, Ability, Release, Arrow, PromptResult }

/// <summary>
/// A player's request to the fight. Clients send these to the host; the host's simulation decides.
/// Commands name the player, not the hero, because that is all a client knows for sure.
/// </summary>
public sealed record CombatCommand(
    CombatCommandKind Kind,
    int PlayerId,
    int DRow = 0,
    int DCol = 0,
    AbilitySlot Slot = AbilitySlot.Basic,
    Arrow Arrow = Arrow.Up,
    bool Passed = false)
{
    public static CombatCommand Move(int player, int dRow, int dCol) => new(CombatCommandKind.Move, player, dRow, dCol);
    public static CombatCommand Use(int player, AbilitySlot slot) => new(CombatCommandKind.Ability, player, Slot: slot);
    public static CombatCommand LetGo(int player, AbilitySlot slot) => new(CombatCommandKind.Release, player, Slot: slot);
    public static CombatCommand Press(int player, Arrow arrow) => new(CombatCommandKind.Arrow, player, Arrow: arrow);
    public static CombatCommand Answer(int player, bool passed) => new(CombatCommandKind.PromptResult, player, Passed: passed);

    /// <summary>Carries the command out on the host's simulation.</summary>
    public void ApplyTo(CombatSim sim)
    {
        var hero = sim.HeroOfPlayer(PlayerId);
        if (hero == null) return;
        switch (Kind)
        {
            case CombatCommandKind.Move: sim.TryMove(hero.Id, DRow, DCol); break;
            case CombatCommandKind.Ability: sim.UseAbility(hero.Id, Slot); break;
            case CombatCommandKind.Release: sim.ReleaseAbility(hero.Id, Slot); break;
            case CombatCommandKind.Arrow: hero.Kit.PressArrow(Arrow); break;
            case CombatCommandKind.PromptResult: hero.Kit.ResolvePrompt(Passed); break;
        }
    }
}
