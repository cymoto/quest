using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story;

/// <summary>
/// Puts one event piece in one location for a run. The result is a copy of the piece with:
/// the location's words in its slots ({spot}, {path}, {cover}), its scene tags (the location's tags, the
/// event's tags and its kind, merged into one set), and the shared choices whose tags fit that scene.
/// </summary>
public sealed class EventComposer
{
    private readonly IReadOnlyList<SharedRule> _rules;

    public EventComposer(IReadOnlyList<SharedRule> rules) => _rules = rules;

    public StoryEvent Compose(StoryEvent piece, Location location, SeededRandom rng)
    {
        var ev = piece.Clone();
        ev.LocationId = location.Id;
        ev.SceneTags = SceneTagsOf(piece, location);
        AddSharedChoices(ev);
        FillSlots(ev, new SlotFiller(PickWords(location, rng)));
        return ev;
    }

    private static HashSet<string> SceneTagsOf(StoryEvent piece, Location location)
    {
        var tags = new HashSet<string>(location.Tags) { piece.Kind };
        tags.UnionWith(piece.Tags);
        return tags;
    }

    /// <summary>Shared choices in file order, while there is room, skipping any approach the event already has.</summary>
    private void AddSharedChoices(StoryEvent ev)
    {
        foreach (var rule in _rules.Where(r => r.FitsScene(ev.SceneTags)))
        {
            if (ev.Choices.Count >= StoryEvent.MaxChoices) return;
            if (!AlreadyOffers(ev, rule)) ev.Choices.Add(rule.Choice.Clone());
        }
    }

    private static bool AlreadyOffers(StoryEvent ev, SharedRule rule) =>
        ev.Choices.Any(c => c.Label == rule.Choice.Label || (rule.Approach != null && c.Tags.Contains(rule.Approach)));

    /// <summary>One word per slot, in a fixed slot order so the same seed always picks the same words.</summary>
    private static Dictionary<string, string> PickWords(Location location, SeededRandom rng) =>
        TextPlaceholders.LocationSlots
            .Where(location.HasWordsFor)
            .ToDictionary(slot => slot, slot => rng.Pick(location.Words[slot]));

    private static void FillSlots(StoryEvent ev, SlotFiller filler)
    {
        ev.Title = filler.Fill(ev.Title);
        ev.Text = filler.Fill(ev.Text);
        foreach (var choice in ev.Choices)
        {
            choice.Label = filler.Fill(choice.Label);
            filler.FillInPlace(choice.Chosen);
            filler.FillInPlace(choice.Outvoted);
        }
    }
}
