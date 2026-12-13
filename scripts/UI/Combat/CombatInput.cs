using Godot;
using Quest.Combat;
using Quest.Combat.Prompts;
using Quest.Combat.Units;

namespace Quest.UI.Combat;

/// <summary>
/// Reads the local player's keys each frame and turns them into combat commands.
/// While the player's own prompt is up, the direction keys answer it instead of moving.
///
/// Polling vs events: Godot can deliver input as events (_Input/_UnhandledInput) or you can ask the Input
/// singleton every frame what is held. Here we poll, which suits held keys:
/// - IsActionPressed: the action is held down right now (true every frame while held).
/// - IsActionJustPressed / IsActionJustReleased: it went down / up since the previous frame (true for one frame).
/// Actions such as "move_up" are named in Settings.cs, so remapping keys never changes this code.
/// </summary>
public sealed class CombatInput
{
    private static readonly (string Action, int DRow, int DCol, Arrow Arrow)[] Directions =
    {
        ("move_up", -1, 0, Arrow.Up),
        ("move_down", 1, 0, Arrow.Down),
        ("move_left", 0, -1, Arrow.Left),
        ("move_right", 0, 1, Arrow.Right),
    };

    // Called once a frame by the Combat screen. It never changes the fight itself: it only sends commands to the
    // session, which applies them here (solo, host) or sends them to the host (online client).
    public void Poll(ICombatSession session, bool promptIsUp)
    {
        int player = session.LocalPlayerId;
        if (promptIsUp) SendArrows(session, player);
        else SendMove(session, player);
        SendAbilities(session, player);
    }

    private static void SendArrows(ICombatSession session, int player)
    {
        foreach (var (action, _, _, arrow) in Directions)
            if (Input.IsActionJustPressed(action)) session.Send(CombatCommand.Press(player, arrow));
    }

    /// <summary>Holding a direction keeps moving; the simulation enforces the move delay.</summary>
    private static void SendMove(ICombatSession session, int player)
    {
        foreach (var (action, dRow, dCol, _) in Directions)
        {
            if (!Input.IsActionPressed(action)) continue;
            session.Send(CombatCommand.Move(player, dRow, dCol));
            return;
        }
    }

    /// <summary>Holding basic repeats it; skill and ult fire once per press. Letting go of skill fires a charged skill.</summary>
    private static void SendAbilities(ICombatSession session, int player)
    {
        if (Input.IsActionPressed("basic")) session.Send(CombatCommand.Use(player, AbilitySlot.Basic));
        if (Input.IsActionJustPressed("skill")) session.Send(CombatCommand.Use(player, AbilitySlot.Skill));
        if (Input.IsActionJustReleased("skill")) session.Send(CombatCommand.LetGo(player, AbilitySlot.Skill));
        if (Input.IsActionJustPressed("ult")) session.Send(CombatCommand.Use(player, AbilitySlot.Ult));
    }
}
