using System.Collections.Generic;
using System.Linq;
using Quest.Campaign;
using Quest.Core;
using Quest.Data;
using Quest.Story;
using Xunit;

namespace Quest.Tests;

/// <summary>Helpers for the tag tests: a small library of pieces and events written inline.</summary>
public static class TagKit
{
    /// <summary>Two locations, one shared "Leave it" rule, one shared sneak rule, and one villain with tags.</summary>
    public const string Pieces = """
    {
      "tags": {
        "location": { "road": "a road", "wild": "wild land", "cover": "somewhere to hide", "water": "water" },
        "thing": { "undead": "the walking dead", "person": "someone to talk to" },
        "kind": { "obstacle": "must be dealt with", "discovery": "can be left alone" },
        "approach": { "brave": "head on", "sneaky": "quietly", "leave": "walk away", "call": "call for help" },
        "run": { "wolf_friends": "the wolves remember you" }
      },
      "locations": [
        { "id": "road",   "tags": ["road"],          "words": { "spot": ["by the road"],   "path": ["the road"],        "cover": ["hedges"] } },
        { "id": "forest", "tags": ["wild", "cover"], "words": { "spot": ["under the pines"], "path": ["the forest path"], "cover": ["ferns"] } }
      ],
      "rules": [
        { "id": "leave_it", "needs": ["discovery"], "label": "Leave it", "tags": ["leave"],
          "chosen": [ "You keep to {path}." ] },
        { "id": "slip_past", "needs": ["obstacle", "cover"], "label": "Slip through the {cover}", "tags": ["sneaky"],
          "chosen": [ "{voters} slip past." ] },
        { "id": "wolves", "needs": ["wild"], "label": "Howl for the wolves", "tags": ["call"],
          "requires": { "hasTag": "wolf_friends" }, "chosen": [ "The wolves come." ] }
      ],
      "villainTags": { "the Lich": ["undead"] }
    }
    """;

    public static StoryLibrary Library(string events, string pieces = Pieces)
    {
        var library = new StoryLibrary();
        var loader = new EventLoader(StoryKit.Rules, library);
        loader.LoadFile(pieces, "pieces.json");
        loader.LoadFile(events, "events.json");
        loader.Finish();
        return library;
    }

    /// <summary>An event with two plain choices: Fight (brave) and Wait.</summary>
    public static string Event(string id, string extra = "", string text = "Something waits {spot}.") => $$"""
    { "id": "{{id}}", "title": "{{id}}", "text": "{{text}}" {{extra}},
      "choices": [ { "label": "Fight", "tags": ["brave"], "chosen": [ "You fight on {path}." ] },
                   { "label": "Wait", "chosen": [ "You wait." ] } ] }
    """;

    public static TuningData Tuning(double fitBoost = 3, double repeatCut = 0.25)
    {
        var tuning = TestData.Tuning();
        tuning.Root["story"]!["generator"]!["fitBoost"] = fitBoost;
        tuning.Root["story"]!["generator"]!["locationRepeatCut"] = repeatCut;
        return tuning;
    }

    public static RunData Run(string seed = "tags", string villain = "the Lich") =>
        new(seed, new[] { new PartyMember(1, "elf", TestData.Tuning()) }, 1) { Place = "Ashmoor", Villain = villain };

    public static List<StoryEvent> Pick(StoryLibrary library, RunData run, int count, TuningData tuning = null) =>
        new EventPicker(library, new EventResolver(StoryKit.Rules), tuning ?? Tuning()).PickRun(run, run.Rng.Fork("campaign"), count);
}

/// <summary>Seeded weighted picking: heavier items come up more, weight 0 never does, the same seed picks the same.</summary>
public class WeightedPickerTests
{
    [Fact]
    public void An_item_with_weight_zero_is_never_picked()
    {
        var items = new[] { "off", "on" };
        for (int i = 0; i < 200; i++)
            Assert.Equal("on", WeightedPicker.Pick(items, s => s == "off" ? 0 : 1, new SeededRandom($"w{i}")));
    }

    [Fact]
    public void Nothing_is_picked_when_every_weight_is_zero()
    {
        Assert.Null(WeightedPicker.Pick(new[] { "a", "b" }, _ => 0, new SeededRandom("zero")));
    }

    [Fact]
    public void A_heavier_item_is_picked_more_often()
    {
        var items = new[] { "light", "heavy" };
        int heavy = Enumerable.Range(0, 1000)
            .Count(i => WeightedPicker.Pick(items, s => s == "heavy" ? 3 : 1, new SeededRandom($"h{i}")) == "heavy");
        Assert.InRange(heavy, 700, 800);
    }

    [Fact]
    public void The_same_seed_picks_the_same_item()
    {
        var items = new[] { "a", "b", "c", "d" };
        Assert.Equal(WeightedPicker.Pick(items, _ => 1, new SeededRandom("same")),
                     WeightedPicker.Pick(items, _ => 1, new SeededRandom("same")));
    }
}

/// <summary>Loading pieces: the allowed tag list is checked, locations fill every slot, events need a location.</summary>
public class TagLoadingTests
{
    [Fact]
    public void Pieces_load_locations_rules_tags_and_villain_tags()
    {
        var library = TagKit.Library($"[{TagKit.Event("a")}]");
        Assert.Empty(library.Problems.All);
        Assert.Equal(new[] { "road", "forest" }, library.Locations.Select(l => l.Id));
        Assert.Equal(new[] { "leave_it", "slip_past", "wolves" }, library.Rules.Select(r => r.Id));
        Assert.Contains("ferns", library.Locations[1].Words["cover"]);
        Assert.Contains("undead", library.VillainTags["the Lich"]);
        Assert.Contains("wolf_friends", library.AllowedTags);
    }

    [Fact]
    public void Event_fields_for_tags_are_read()
    {
        var library = TagKit.Library($"""[{TagKit.Event("a", ", \"kind\": \"discovery\", \"tags\": [\"undead\"], \"needs\": [\"wild\"], \"forbids\": [\"road\"], \"weight\": 2")}]""");
        var ev = library.Event("a");
        Assert.Equal("discovery", ev.Kind);
        Assert.Equal(new[] { "undead" }, ev.Tags);
        Assert.Equal(new[] { "wild" }, ev.Needs);
        Assert.Equal(new[] { "road" }, ev.Forbids);
        Assert.Equal(2, ev.Weight);
    }

    [Fact]
    public void An_event_is_an_obstacle_with_weight_one_unless_it_says_otherwise()
    {
        var ev = TagKit.Library($"[{TagKit.Event("a")}]").Event("a");
        Assert.Equal(StoryEvent.Obstacle, ev.Kind);
        Assert.Equal(1, ev.Weight);
    }

    [Fact]
    public void An_unknown_tag_on_an_event_is_an_error_and_the_event_is_skipped()
    {
        var library = TagKit.Library($"[{TagKit.Event("typo", ", \"tags\": [\"undaed\"]")}, {TagKit.Event("fine")}]");
        Assert.Equal(new[] { "fine" }, library.Events.Select(e => e.Id));
        Assert.Contains(library.Problems.Errors, p => p.EventId == "typo" && p.Message.Contains("undaed"));
    }

    [Fact]
    public void An_unknown_approach_tag_on_a_choice_is_an_error()
    {
        var events = """[ { "id": "e", "title": "E", "text": "E.", "choices": [ { "label": "Go", "tags": ["braev"] } ] } ]""";
        var library = TagKit.Library(events);
        Assert.Contains(library.Problems.Errors, p => p.EventId == "e" && p.Message.Contains("braev"));
    }

    [Fact]
    public void An_unknown_run_tag_in_add_tag_or_has_tag_is_an_error()
    {
        var events = """
        [ { "id": "e", "title": "E", "text": "E.", "choices": [
            { "label": "Go", "requires": { "hasTag": "wolf_freinds" }, "chosen": [ { "addTag": "wolf_friends" } ] },
            { "label": "Stay", "chosen": [ { "addTag": "nope" } ] } ] } ]
        """;
        var library = TagKit.Library(events);
        Assert.Contains(library.Problems.Errors, p => p.EventId == "e" && p.Message.Contains("wolf_freinds"));
        Assert.Contains(library.Problems.Errors, p => p.EventId == "e" && p.Message.Contains("'nope'"));
    }

    [Fact]
    public void A_location_missing_a_slot_word_is_an_error()
    {
        var pieces = TagKit.Pieces.Replace("\"cover\": [\"hedges\"]", "\"cover\": []");
        var library = TagKit.Library($"[{TagKit.Event("a")}]", pieces);
        Assert.Contains(library.Problems.Errors, p => p.EventId == "road" && p.Message.Contains("cover"));
    }

    [Fact]
    public void An_event_no_location_fits_is_an_error()
    {
        var library = TagKit.Library($"[{TagKit.Event("nowhere", ", \"needs\": [\"water\"]")}]");
        Assert.Empty(library.Events);
        Assert.Contains(library.Problems.Errors, p => p.EventId == "nowhere" && p.Message.Contains("no location"));
    }
}

/// <summary>Putting one event together in one location: the words, the merged tags and the shared choices.</summary>
public class EventComposerTests
{
    private static StoryEvent Compose(string eventJson, string locationId, StoryLibrary library = null)
    {
        library ??= TagKit.Library($"[{eventJson}]");
        var location = library.Locations.Single(l => l.Id == locationId);
        return new EventComposer(library.Rules).Compose(library.Events.Single(), location, new SeededRandom("compose"));
    }

    [Fact]
    public void Location_words_fill_the_text_and_the_choices()
    {
        var ev = Compose(TagKit.Event("a"), "forest");
        Assert.Equal("Something waits under the pines.", ev.Text);
        Assert.Equal("You fight on the forest path.", ev.Choices[0].Chosen[0]!.GetValue<string>());
        Assert.Equal("forest", ev.LocationId);
    }

    [Fact]
    public void Composing_leaves_the_piece_itself_unchanged()
    {
        var library = TagKit.Library($"[{TagKit.Event("a")}]");
        Compose(TagKit.Event("a"), "forest", library);
        Assert.Equal("Something waits {spot}.", library.Event("a").Text);
    }

    [Fact]
    public void Scene_tags_merge_the_location_the_event_and_its_kind()
    {
        var ev = Compose(TagKit.Event("a", ", \"tags\": [\"undead\"]"), "forest");
        Assert.Equal(new[] { "cover", "obstacle", "undead", "wild" }, ev.SceneTags.OrderBy(t => t));
    }

    [Fact]
    public void A_shared_rule_adds_its_choice_when_the_scene_has_every_tag_it_needs()
    {
        var events = """
        { "id": "a", "title": "A", "text": "A.", "choices": [ { "label": "Fight", "chosen": [] }, { "label": "Wait", "chosen": [] } ] }
        """;
        Assert.Contains("Slip through the ferns", Compose(events, "forest").Choices.Select(c => c.Label));
        Assert.DoesNotContain("Slip through the hedges", Compose(events, "road").Choices.Select(c => c.Label));
    }

    [Fact]
    public void A_shared_rule_is_left_out_when_a_choice_already_takes_that_approach()
    {
        var events = """
        { "id": "a", "title": "A", "text": "A.", "choices": [ { "label": "Sneak", "tags": ["sneaky"], "chosen": [] }, { "label": "Wait", "chosen": [] } ] }
        """;
        Assert.DoesNotContain("Slip through the ferns", Compose(events, "forest").Choices.Select(c => c.Label));
    }

    [Fact]
    public void A_discovery_gets_leave_it_and_an_obstacle_does_not()
    {
        var discovery = Compose(TagKit.Event("a", ", \"kind\": \"discovery\""), "road");
        Assert.Equal("Leave it", discovery.Choices.Last().Label);
        Assert.Equal("You keep to the road.", discovery.Choices.Last().Chosen[0]!.GetValue<string>());
        Assert.DoesNotContain("Leave it", Compose(TagKit.Event("b"), "road").Choices.Select(c => c.Label));
    }

    [Fact]
    public void Shared_rules_never_push_an_event_past_four_choices()
    {
        var events = """
        { "id": "a", "title": "A", "text": "A.", "kind": "discovery", "choices": [
          { "label": "One" }, { "label": "Two" }, { "label": "Three" }, { "label": "Four" } ] }
        """;
        Assert.Equal(4, Compose(events, "forest").Choices.Count);
    }

    [Fact]
    public void A_shared_rule_gated_by_a_run_tag_shows_only_once_an_outcome_adds_that_tag()
    {
        var events = $"[{TagKit.Event("a")}]";
        var library = TagKit.Library(events);
        var ev = new EventComposer(library.Rules).Compose(library.Events.Single(), library.Locations[1], new SeededRandom("x"));
        var run = TagKit.Run();
        var resolver = new EventResolver(StoryKit.Rules);
        Assert.DoesNotContain("Howl for the wolves", resolver.VisibleChoices(ev, run).Select(c => c.Label));

        run.Tags.Add("wolf_friends");
        Assert.Contains("Howl for the wolves", resolver.VisibleChoices(ev, run).Select(c => c.Label));
    }
}

/// <summary>Run tags and reactions: outcomes add tags, and a stat-based chance decides how a choice turns out.</summary>
public class RunTagAndReactionTests
{
    [Fact]
    public void An_add_tag_effect_gives_the_run_that_tag()
    {
        var ev = StoryKit.Event("""
        { "id": "w", "title": "W", "text": "W.", "choices": [ { "label": "Feed", "chosen": [ { "addTag": "fed_wolves" } ] } ] }
        """);
        var run = StoryKit.Run("elf");
        StoryKit.Resolve(ev, run, StoryKit.Votes((1, 0)));
        Assert.Contains("fed_wolves", run.Tags);
    }

    [Fact]
    public void A_has_tag_condition_hides_a_choice_until_the_run_has_the_tag()
    {
        var ev = StoryKit.Event("""
        { "id": "w", "title": "W", "text": "W.", "choices": [
          { "label": "Go" }, { "label": "Howl", "requires": { "hasTag": "fed_wolves" } } ] }
        """);
        var run = StoryKit.Run("elf");
        var resolver = new EventResolver(StoryKit.Rules);
        Assert.Single(resolver.VisibleChoices(ev, run));
        run.Tags.Add("fed_wolves");
        Assert.Equal(2, resolver.VisibleChoices(ev, run).Count);
    }

    private static string ReactionEvent(double chanceBase, double perPoint) => $$"""
    { "id": "r", "title": "R", "text": "R.", "choices": [ { "label": "Sneak", "chosen": [
      { "if": { "statChance": "AGI", "base": {{chanceBase}}, "perPoint": {{perPoint}}, "who": "voters" },
        "then": [ "Unseen." ], "else": [ "Spotted." ] } ] } ] }
    """;

    [Fact]
    public void A_stat_chance_of_one_always_succeeds_and_of_zero_always_fails()
    {
        for (int i = 0; i < 20; i++)
        {
            var always = StoryKit.Resolve(StoryKit.Event(ReactionEvent(1, 0)), new RunData($"r{i}", StoryKit.Run("elf").Party, 1), StoryKit.Votes((1, 0)));
            var never = StoryKit.Resolve(StoryKit.Event(ReactionEvent(0, 0)), new RunData($"r{i}", StoryKit.Run("elf").Party, 1), StoryKit.Votes((1, 0)));
            Assert.Equal("Unseen.", always.Outcomes[0].Lines.Single());
            Assert.Equal("Spotted.", never.Outcomes[0].Lines.Single());
        }
    }

    [Fact]
    public void A_stat_chance_grows_with_the_best_voters_stat()
    {
        // The elf starts with 8 AGI, so 0 + 8 x 0.125 = a sure thing.
        var result = StoryKit.Resolve(StoryKit.Event(ReactionEvent(0, 0.125)), StoryKit.Run("elf"), StoryKit.Votes((1, 0)));
        Assert.Equal("Unseen.", result.Outcomes[0].Lines.Single());
    }

    [Fact]
    public void A_stat_chance_with_an_unknown_stat_is_an_error()
    {
        var library = new StoryLibrary();
        new EventLoader(StoryKit.Rules, library).LoadFile("""
        [ { "id": "r", "title": "R", "text": "R.", "choices": [ { "label": "Go", "chosen": [
          { "if": { "statChance": "LUCK", "base": 0.5 }, "then": [] } ] } ] } ]
        """, "inline");
        Assert.Contains(library.Problems.Errors, p => p.Message.Contains("LUCK"));
    }
}

/// <summary>Picking a run's events: weights, villain fit, location repeats, twins, and the same seed giving the same run.</summary>
public class EventPickerTests
{
    [Fact]
    public void An_event_with_weight_zero_is_never_picked()
    {
        var library = TagKit.Library($"[{TagKit.Event("off", ", \"weight\": 0")}, {TagKit.Event("on")}]");
        for (int i = 0; i < 50; i++) Assert.Equal("on", TagKit.Pick(library, TagKit.Run($"z{i}"), 1).Single().Id);
    }

    [Fact]
    public void Events_that_fit_the_villains_tags_come_up_more()
    {
        var library = TagKit.Library($"[{TagKit.Event("dead", ", \"tags\": [\"undead\"]")}, {TagKit.Event("alive")}]");
        int Fits(double boost) => Enumerable.Range(0, 400)
            .Count(i => TagKit.Pick(library, TagKit.Run($"fit{i}"), 1, TagKit.Tuning(fitBoost: boost)).Single().Id == "dead");
        Assert.InRange(Fits(1), 150, 250);
        Assert.InRange(Fits(4), 280, 360);
    }

    [Fact]
    public void A_location_is_not_used_twice_in_a_row_when_its_repeat_cut_is_zero()
    {
        var events = string.Join(",", Enumerable.Range(0, 6).Select(i => TagKit.Event($"e{i}")));
        var library = TagKit.Library($"[{events}]");
        for (int s = 0; s < 30; s++)
        {
            var picked = TagKit.Pick(library, TagKit.Run($"rep{s}"), 6, TagKit.Tuning(repeatCut: 0));
            for (int i = 1; i < picked.Count; i++) Assert.NotEqual(picked[i - 1].LocationId, picked[i].LocationId);
        }
    }

    [Fact]
    public void Each_event_is_placed_only_in_a_location_it_fits()
    {
        var library = TagKit.Library($"[{TagKit.Event("wild", ", \"needs\": [\"wild\"]")}, {TagKit.Event("tame", ", \"forbids\": [\"wild\"]")}]");
        for (int i = 0; i < 30; i++)
            foreach (var ev in TagKit.Pick(library, TagKit.Run($"fit-loc{i}"), 2))
                Assert.Equal(ev.Id == "wild" ? "forest" : "road", ev.LocationId);
    }

    [Fact]
    public void A_run_never_repeats_an_event_or_a_twin_group_while_others_are_left()
    {
        var events = string.Join(",", TagKit.Event("a", ", \"twin\": \"t\""), TagKit.Event("b", ", \"twin\": \"t\""), TagKit.Event("c"), TagKit.Event("d"));
        var library = TagKit.Library($"[{events}]");
        for (int i = 0; i < 30; i++)
        {
            var ids = TagKit.Pick(library, TagKit.Run($"tw{i}"), 3).Select(e => e.Twin ?? e.Id).ToList();
            Assert.Equal(3, ids.Distinct().Count());
        }
    }

    [Fact]
    public void Events_repeat_only_once_the_pool_runs_out()
    {
        var library = TagKit.Library($"[{TagKit.Event("a")}, {TagKit.Event("b")}]");
        var ids = TagKit.Pick(library, TagKit.Run(), 4).Select(e => e.Id).ToList();
        Assert.Equal(2, ids.Take(2).Distinct().Count());
        Assert.Equal(4, ids.Count);
    }

    [Fact]
    public void The_same_seed_composes_the_same_events_in_the_same_places()
    {
        var events = string.Join(",", Enumerable.Range(0, 6).Select(i => TagKit.Event($"e{i}")));
        var library = TagKit.Library($"[{events}]");
        string Describe(string seed) => string.Join("|", TagKit.Pick(library, TagKit.Run(seed), 5)
            .Select(e => $"{e.Id}@{e.LocationId}:{e.Text}:{string.Join(",", e.Choices.Select(c => c.Label))}"));
        Assert.Equal(Describe("replay"), Describe("replay"));
        Assert.NotEqual(Describe("replay"), Describe("other"));
    }
}

/// <summary>The real story data: every event fits somewhere, and every mix of event and location can be answered.</summary>
public class StarterPiecesTests
{
    [Fact]
    public void Every_starter_event_fits_at_least_one_location()
    {
        var library = TestData.Story();
        foreach (var ev in library.Events)
            Assert.True(library.Locations.Any(ev.FitsLocation), $"{ev.Id} fits no location");
    }

    [Fact]
    public void Every_mix_of_event_and_location_has_at_least_two_choices_anyone_can_pick()
    {
        var library = TestData.Story();
        var composer = new EventComposer(library.Rules);
        foreach (var ev in library.Events)
            foreach (var location in library.Locations.Where(ev.FitsLocation))
            {
                var mix = composer.Compose(ev, location, new SeededRandom("mix"));
                Assert.True(mix.Choices.Count(c => c.Requires == null) >= 2, $"{ev.Id} at {location.Id}");
                Assert.InRange(mix.Choices.Count, 2, 4);
            }
    }

    [Fact]
    public void No_slot_placeholder_is_left_unfilled_in_any_mix()
    {
        var library = TestData.Story();
        var composer = new EventComposer(library.Rules);
        foreach (var ev in library.Events)
            foreach (var location in library.Locations.Where(ev.FitsLocation))
            {
                var mix = composer.Compose(ev, location, new SeededRandom("slots"));
                var all = mix.Title + mix.Text + string.Join("", mix.Choices.Select(c => c.Label + c.Chosen.ToJsonString() + c.Outvoted.ToJsonString()));
                foreach (var slot in TextPlaceholders.LocationSlots) Assert.DoesNotContain("{" + slot + "}", all);
            }
    }

    [Fact]
    public void Every_villain_has_tags_and_every_discovery_can_be_left()
    {
        var library = TestData.Story();
        Assert.All(library.Villains, v => Assert.True(library.VillainTags.ContainsKey(v), v));
        var composer = new EventComposer(library.Rules);
        foreach (var ev in library.Events.Where(e => e.Kind == StoryEvent.Discovery))
        {
            var mix = composer.Compose(ev, library.Locations.First(ev.FitsLocation), new SeededRandom("leave"));
            Assert.Contains(mix.Choices, c => c.Tags.Contains("leave"));
        }
    }
}
