using Quest.Data;
using Xunit;

namespace Quest.Tests;

/// <summary>data/steam.json: the one place the Steam app id lives (480 until the game has its own).</summary>
public class SteamConfigTests
{
    [Fact]
    public void Reads_the_app_id()
    {
        Assert.Equal(1234567u, SteamConfig.Parse("{ \"appId\": 1234567 }").AppId);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ not json")]
    [InlineData("{ }")]
    [InlineData("{ \"appId\": \"abc\" }")]
    [InlineData("{ \"appId\": 0 }")]
    public void A_missing_or_bad_app_id_means_the_test_app_480(string json)
    {
        Assert.Equal(SteamConfig.TestAppId, SteamConfig.Parse(json).AppId);
        Assert.Equal(480u, SteamConfig.TestAppId);
    }
}
