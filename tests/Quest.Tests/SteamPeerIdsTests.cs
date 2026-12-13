using Quest.Net;
using Quest.Net.Steam;
using Xunit;

namespace Quest.Tests;

/// <summary>Turning a 64-bit Steam id into the small player id the game uses, the same way on every machine.</summary>
public class SteamPeerIdsTests
{
    [Fact]
    public void A_players_id_is_their_steam_account_number()
    {
        Assert.Equal(2, SteamPeerIds.PeerIdFor(SteamPeerIds.IndividualAccount(2)));
        Assert.Equal(123456789, SteamPeerIds.PeerIdFor(SteamPeerIds.IndividualAccount(123456789)));
    }

    [Fact]
    public void Every_machine_works_out_the_same_id_for_a_player()
    {
        ulong steamId = 76561198012345678;
        Assert.Equal(SteamPeerIds.PeerIdFor(steamId), SteamPeerIds.PeerIdFor(steamId));
    }

    [Fact]
    public void A_client_id_is_never_the_hosts_id_or_zero_and_never_negative()
    {
        foreach (uint account in new uint[] { 0, 1, 0x7FFFFFFF, 0x80000000, 0x80000001, 0xFFFFFFFF })
        {
            int id = SteamPeerIds.PeerIdFor(SteamPeerIds.IndividualAccount(account));
            Assert.True(id > NetHub.HostId, $"account {account} became {id}");
        }
    }
}
