using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Quest.Story;

/// <summary>Small, forgiving readers for story JSON fields.</summary>
public static class JsonRead
{
    public static bool IsString(JsonNode node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.String;
    public static bool IsNumber(JsonNode node) => node is JsonValue v && v.GetValueKind() == JsonValueKind.Number;
    public static bool IsBool(JsonNode node) =>
        node is JsonValue v && v.GetValueKind() is JsonValueKind.True or JsonValueKind.False;

    public static string String(JsonNode node) => IsString(node) ? node.GetValue<string>() : null;
    public static double Number(JsonNode node, double fallback = 0) => IsNumber(node) ? node.GetValue<double>() : fallback;
    public static int Int(JsonNode node, int fallback = 0) => (int)System.Math.Round(Number(node, fallback));

    /// <summary>The strings in a JSON list (anything else is skipped); an empty list when it isn't a list.</summary>
    public static List<string> Strings(JsonNode node) =>
        node is JsonArray list ? list.Select(String).Where(s => s != null).ToList() : new List<string>();

    public static string String(JsonObject obj, string key) => String(obj[key]);
    public static double Number(JsonObject obj, string key, double fallback = 0) => Number(obj[key], fallback);
    public static int Int(JsonObject obj, string key, int fallback = 0) => Int(obj[key], fallback);
}
