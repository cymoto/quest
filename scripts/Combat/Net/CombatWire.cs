using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Quest.Combat.Net;

/// <summary>
/// Turns fight data into text and back for sending between machines: snapshots, events, commands and
/// results. JSON keeps it readable in logs; enums travel as names.
/// </summary>
public static class CombatWire
{
    public static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
    public static T Read<T>(string json) => JsonSerializer.Deserialize<T>(json, Options);

    public static string WriteEvents(List<CombatEvent> events) => Write(events);
    public static List<CombatEvent> ReadEvents(string json) => Read<List<CombatEvent>>(json) ?? new();
}
