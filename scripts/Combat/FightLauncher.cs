using System;

namespace Quest.Combat;

/// <summary>
/// Hands a fight to the Combat screen and its result back to whoever started it (the campaign or a debug menu).
/// </summary>
public static class FightLauncher
{
    public static FightSetup Pending { get; private set; }
    /// <summary>True when the next fight runs on the host and this machine only draws it (an online client).</summary>
    public static bool IsRemote { get; private set; }
    private static Action<FightResult> _onFinished;

    public static void Prepare(FightSetup setup, Action<FightResult> onFinished)
    {
        Pending = setup;
        IsRemote = false;
        _onFinished = onFinished;
    }

    /// <summary>A client's next fight: the host runs it; the result reaches the run through the host.</summary>
    public static void PrepareRemote()
    {
        Pending = null;
        IsRemote = true;
        _onFinished = null;
    }

    /// <summary>True when the fight was started by the campaign (so the result goes back to it).</summary>
    public static bool HasCampaign => _onFinished != null || IsRemote;

    public static void Finish(FightResult result)
    {
        var callback = _onFinished;
        Pending = null;
        _onFinished = null;
        callback?.Invoke(result);
    }
}
