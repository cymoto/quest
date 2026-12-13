using System.Linq;
using Quest.Data;
using Quest.Story;
using Xunit;

namespace Quest.Tests;

/// <summary>Loading the story event files: every starter event loads, and broken events are reported.</summary>
public class EventLoaderTests
{
    [Fact]
    public void Starter_events_load_all_forty_nine_with_no_problems()
    {
        var library = TestData.Story();
        Assert.Empty(library.Problems.All);
        Assert.Equal(49, library.Events.Count);
    }

    [Fact]
    public void Twin_groups_are_read_from_the_twin_field()
    {
        var library = TestData.Story();
        Assert.Equal("beggar", library.Event("beggar_thief").Twin);
        Assert.Equal(9, library.Events.Where(e => e.Twin != null).Select(e => e.Twin).Distinct().Count());
    }

    [Fact]
    public void Every_starter_event_names_a_scene_picture_that_exists()
    {
        var root = TestData.ProjectDir;
        foreach (var ev in TestData.Story().Events)
        {
            Assert.False(string.IsNullOrEmpty(ev.Image), $"{ev.Id} has no image");
            Assert.True(System.IO.File.Exists(System.IO.Path.Combine(root, "assets/story/scenes", ev.Image + ".png")), $"{ev.Id}: {ev.Image}.png");
        }
    }

    [Fact]
    public void Starter_word_lists_and_enemies_load()
    {
        var library = TestData.Story();
        Assert.Equal(7, library.Places.Count);
        Assert.Equal(6, library.Villains.Count);
        Assert.Equal(4, library.Quests.Count);
        Assert.Contains("bone_hound", library.Enemies.Keys);
    }

    private const string BrokenFile = """
    {
      "events": [
        { "id": "good", "title": "Fine", "text": "All is well.",
          "choices": [ { "label": "Go on", "chosen": [ "You go on." ] } ] },
        { "id": "broken", "title": "Bad", "text": "Oops.",
          "choices": [ { "label": "Try", "chosen": [ { "explode": 5 } ] } ] },
        { "id": "too_many", "title": "Many", "text": "Pick.",
          "choices": [ {"label":"a"}, {"label":"b"}, {"label":"c"}, {"label":"d"}, {"label":"e"} ] },
        { "id": "no_label", "title": "Hm", "text": "Hm.", "choices": [ { "chosen": [] } ] }
      ]
    }
    """;

    [Fact]
    public void A_broken_event_is_reported_by_id_and_skipped()
    {
        var library = new StoryLibrary();
        new EventLoader(StoryRules.CreateDefault(), library).LoadFile(BrokenFile, "broken.json");

        Assert.Equal(new[] { "good" }, library.Events.Select(e => e.Id));
        Assert.Contains(library.Problems.Errors, p => p.EventId == "broken" && p.Message.Contains("unknown effect"));
        Assert.Contains(library.Problems.Errors, p => p.EventId == "too_many" && p.Message.Contains("5 choices"));
        Assert.Contains(library.Problems.Errors, p => p.EventId == "no_label" && p.Message.Contains("label"));
    }

    [Fact]
    public void Invalid_json_is_reported_not_thrown()
    {
        var library = new StoryLibrary();
        new EventLoader(StoryRules.CreateDefault(), library).LoadFile("{ not json", "bad.json");
        Assert.Single(library.Problems.Errors);
        Assert.Empty(library.Events);
    }

    [Fact]
    public void An_unknown_enemy_name_loads_with_a_warning()
    {
        const string file = """
        [ { "id": "wyrm", "title": "Wyrm", "text": "A wyrm.",
            "choices": [ { "label": "Fight", "chosen": [ { "spawn": "wyrm", "count": 1 } ] } ] } ]
        """;
        var library = new StoryLibrary();
        new EventLoader(StoryRules.CreateDefault(), library).LoadFile(file, "wyrm.json");
        Assert.Single(library.Events);
        Assert.Contains(library.Problems.Warnings, p => p.EventId == "wyrm" && p.Message.Contains("wyrm"));
    }
}
