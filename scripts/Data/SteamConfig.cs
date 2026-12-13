using System.Text.Json.Nodes;

namespace Quest.Data;

/// <summary>
/// data/steam.json: which Steam app this build runs as. It isn't gameplay, so it lives apart from tuning.json.
/// Until the game has its own app id it is Valve's public test app 480 ("Spacewar"), which every Steam account
/// can use for lobbies and peer-to-peer connections.
/// </summary>
public sealed record SteamConfig(uint AppId)
{
    public const uint TestAppId = 480;
    public const string Path = "res://data/steam.json";

    /// <summary>Reads the file's text; anything missing or wrong falls back to the test app.</summary>
    public static SteamConfig Parse(string json)
    {
        try
        {
            var appId = JsonNode.Parse(json ?? "")?["appId"]?.GetValue<uint>() ?? 0;
            return new SteamConfig(appId == 0 ? TestAppId : appId);
        }
        catch (System.Exception)
        {
            return new SteamConfig(TestAppId);
        }
    }
}
