namespace Quest.Net.Steam;

/// <summary>
/// The game names players by small int ids (the host is 1), but Steam names them by 64-bit Steam ids.
/// A client's id is the account number inside its Steam id, so the host and the client both work it out on
/// their own and always agree, with no extra message to hand out numbers.
/// </summary>
public static class SteamPeerIds
{
    /// <summary>The fixed top half of every ordinary Steam user's id (public universe, individual account).</summary>
    private const ulong IndividualAccountBase = 0x0110000100000000;

    /// <summary>Steam's account numbers fill 32 bits; an int id keeps the lower 31 so it is never negative.</summary>
    private const uint PositiveIntMask = 0x7FFFFFFF;

    /// <summary>The player id the game uses for this Steam user. Never 0 or the host's 1.</summary>
    public static int PeerIdFor(ulong steamId)
    {
        int id = (int)((uint)steamId & PositiveIntMask);
        return id <= NetHub.HostId ? id + NetHub.HostId + 1 : id;
    }

    /// <summary>The Steam id of an ordinary user with this account number (used by tests and logs).</summary>
    public static ulong IndividualAccount(uint accountNumber) => IndividualAccountBase | accountNumber;
}
