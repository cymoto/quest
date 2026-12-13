namespace Quest.Net;

/// <summary>
/// Joins one machine's lobby and run so the co-op rules hold (PLAN.md sections 10 and 12): nobody joins a run
/// under way, a player who leaves takes their hero out of the run, and going offline (the host left, or we did)
/// ends the run. The game's autoloads and the tests both call this, so they wire it the same way.
/// </summary>
public static class CoopWiring
{
    public static void Connect(LobbySync lobby, RunSync run)
    {
        lobby.RunInProgress = () => run.Run != null;
        lobby.PlayerDropped += run.PlayerLeft;
        lobby.Ended += _ => run.EndRun();
    }
}
