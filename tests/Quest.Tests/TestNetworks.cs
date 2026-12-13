using Quest.Net;

namespace Quest.Tests;

/// <summary>
/// A network to run the co-op tests on. The same tests run twice: on the in-memory LoopbackNetwork and on
/// SteamTransport over a fake Steam, so the Steam transport has to behave exactly like the others.
/// </summary>
public interface ITestNetwork
{
    INetTransport Host();
    INetTransport Join();
    void Flush();
    bool DropFastMessages { get; set; }
}

/// <summary>The in-memory LoopbackNetwork as an ITestNetwork.</summary>
public sealed class LoopbackTestNetwork : ITestNetwork
{
    private readonly LoopbackNetwork _network = new();

    public INetTransport Host() => _network.Host();
    public INetTransport Join() => _network.Join();
    public void Flush() => _network.Flush();

    public bool DropFastMessages
    {
        get => _network.DropFastMessages;
        set => _network.DropFastMessages = value;
    }
}
