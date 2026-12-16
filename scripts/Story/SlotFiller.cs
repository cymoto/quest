using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;

namespace Quest.Story;

/// <summary>
/// Puts a location's words into the slots of an event's text, labels and effect lists: "{cover}" becomes
/// "ferns". Only the location slots are touched; {place}, {voters} and the rest are filled later as before.
/// </summary>
public sealed class SlotFiller
{
    private readonly IReadOnlyDictionary<string, string> _words;

    /// <param name="words">Slot name → the one word picked for this event.</param>
    public SlotFiller(IReadOnlyDictionary<string, string> words) => _words = words;

    public string Fill(string text) =>
        text == null ? null : _words.Aggregate(text, (filled, slot) => filled.Replace("{" + slot.Key + "}", slot.Value));

    /// <summary>Fills every string inside a JSON list or object, however deep (narration, "say", if/then/else).</summary>
    public void FillInPlace(JsonNode node)
    {
        switch (node)
        {
            case JsonArray list:
                for (int i = 0; i < list.Count; i++)
                    if (JsonRead.IsString(list[i])) list[i] = Filled(list[i]); else FillInPlace(list[i]);
                break;
            case JsonObject obj:
                foreach (var key in obj.Select(p => p.Key).ToList())
                    if (JsonRead.IsString(obj[key])) obj[key] = Filled(obj[key]); else FillInPlace(obj[key]);
                break;
        }
    }

    private JsonValue Filled(JsonNode text) => JsonValue.Create(Fill(text.GetValue<string>()));
}
