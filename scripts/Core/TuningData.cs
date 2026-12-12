using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json.Nodes;

namespace Quest.Core;

/// <summary>
/// Read-only view of data/tuning.json. Every gameplay number is looked up here by a dotted path,
/// e.g. "paladin.basicDmg" or "fights.fight2.waves". Pure C#, no Godot types, so rules tests can use it.
/// A missing key throws with the path in the message instead of silently using a default.
/// </summary>
public sealed class TuningData
{
    private readonly JsonObject _root;

    private TuningData(JsonObject root) => _root = root;

    public static TuningData Parse(string json)
    {
        var node = JsonNode.Parse(json, documentOptions: new System.Text.Json.JsonDocumentOptions
        {
            CommentHandling = System.Text.Json.JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
        });
        if (node is not JsonObject obj)
            throw new FormatException("tuning.json must hold a JSON object at the top level.");
        return new TuningData(obj);
    }

    public JsonObject Root => _root;

    public bool Has(string path) => Find(path) != null;

    public JsonNode Node(string path) =>
        Find(path) ?? throw new KeyNotFoundException($"tuning.json has no value at '{path}'.");

    public double Num(string path)
    {
        var n = Node(path);
        if (n is JsonValue v && double.TryParse(v.ToJsonString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d))
            return d;
        throw new FormatException($"tuning.json value at '{path}' is not a number.");
    }

    public int Int(string path) => (int)Math.Round(Num(path));

    public bool Bool(string path) => Node(path).GetValue<bool>();

    public string Str(string path) => Node(path).GetValue<string>();

    public double[] Nums(string path) =>
        Enumerable.Range(0, Node(path).AsArray().Count).Select(i => Num($"{path}.{i}")).ToArray();

    public int[] Ints(string path) => Nums(path).Select(x => (int)Math.Round(x)).ToArray();

    /// <summary>An object of whole numbers, e.g. {"skeleton": 4, "spearman": 2}, in file order. Keys starting with _ are notes.</summary>
    public List<(string Key, int Count)> Counts(string path) =>
        Node(path).AsObject().Where(p => !p.Key.StartsWith("_")).Select(p => (p.Key, Int($"{path}.{p.Key}"))).ToList();

    /// <summary>An object of numbers, e.g. {"bone_hound": 0.1, "wraith": 0.05}, in file order. Keys starting with _ are notes.</summary>
    public List<(string Key, double Value)> NumsByKey(string path) =>
        Node(path).AsObject().Where(p => !p.Key.StartsWith("_")).Select(p => (p.Key, Num($"{path}.{p.Key}"))).ToList();

    public string[] Strs(string path) =>
        Node(path).AsArray().Select(x => x.GetValue<string>()).ToArray();

    /// <summary>Number at path, or the fallback when the key is absent. Only for optional keys.</summary>
    public double NumOr(string path, double fallback) => Has(path) ? Num(path) : fallback;

    private JsonNode Find(string path)
    {
        JsonNode cur = _root;
        foreach (var part in path.Split('.'))
        {
            if (cur is JsonObject o)
            {
                if (!o.TryGetPropertyValue(part, out var next) || next == null) return null;
                cur = next;
            }
            else if (cur is JsonArray a && int.TryParse(part, NumberStyles.Integer, CultureInfo.InvariantCulture, out var i))
            {
                if (i < 0 || i >= a.Count) return null;
                cur = a[i];
            }
            else return null;
        }
        return cur;
    }
}
