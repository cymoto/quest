using System.Linq;
using Quest.Campaign;
using Quest.Core;
using Quest.Data;
using Quest.Story;
using Xunit;

namespace Quest.Tests;

/// <summary>Time of day on story events, and the scenery a fight inherits from the story before it.</summary>
public class SceneryTests
{
    private static StoryLibrary Load(string json)
    {
        var library = new StoryLibrary();
        new EventLoader(StoryRules.CreateDefault(), library).LoadFile(json, "test.json");
        return library;
    }

    private static string OneEvent(string extraField) => $$"""
        [ { "id": "e", "title": "E", "text": "E.", "mood": "dusk", {{extraField}}
            "choices": [ { "label": "Go", "chosen": [] } ] } ]
        """;

    [Fact]
    public void An_event_reads_its_time_of_day()
    {
        var library = Load(OneEvent("\"timeOfDay\": \"night\","));
        Assert.Equal("night", library.Event("e").TimeOfDay);
        Assert.Equal(new Scenery("dusk", "night"), library.Event("e").Scenery);
    }

    [Fact]
    public void A_missing_time_of_day_is_day()
    {
        Assert.Equal("day", Load(OneEvent("")).Event("e").TimeOfDay);
    }

    [Fact]
    public void An_unknown_time_of_day_warns_and_uses_day()
    {
        var library = Load(OneEvent("\"timeOfDay\": \"noon\","));
        Assert.Equal("day", library.Event("e").TimeOfDay);
        Assert.Contains(library.Problems.Warnings, p => p.EventId == "e" && p.Message.Contains("noon"));
    }

    [Fact]
    public void Every_starter_event_says_its_time_of_day_and_twins_agree()
    {
        var text = TestData.Read("data/story/events.json");
        var json = System.Text.Json.Nodes.JsonNode.Parse(text)["events"].AsArray();
        Assert.All(json, e => Assert.NotNull(e["timeOfDay"]));

        var library = TestData.Story();
        foreach (var group in library.Events.Where(e => e.Twin != null).GroupBy(e => e.Twin))
            Assert.Single(group.Select(e => e.TimeOfDay).Distinct());
        Assert.Equal("day", library.Event("beggar").TimeOfDay);
        Assert.Equal("night", library.Event("knight_grave").TimeOfDay);
    }

    [Fact]
    public void A_fight_takes_the_scenery_of_the_last_story_event_before_it()
    {
        var run = new CampaignGenerator(TestData.Story(), StoryKit.Rules, TestData.Tuning())
            .Generate("scenery", new[] { new RunPlayer(1, "elf") }, 1);
        while (!run.Current.IsFight) { run.ResolveStory(StoryKit.Votes((1, 0))); run.Advance(); }

        var lastStory = run.Nodes[run.Position - 1].Event;
        Assert.Equal(lastStory.Scenery, run.FightSetup().Scenery);
    }

    [Fact]
    public void A_fight_with_no_story_before_it_is_in_the_day()
    {
        var run = new CampaignRun(new RunData("s", new[] { new PartyMember(1, "elf", TestData.Tuning()) }, 1),
            new() { new CampaignNode { Index = 0, Kind = "fight1" } }, null, TestData.Tuning());
        Assert.Equal(Scenery.Default, run.FightSetup().Scenery);
    }
}

/// <summary>Reading a scenery from text such as "forest/night".</summary>
public class SceneryParseTests
{
    [Theory]
    [InlineData("forest/night", "forest", "night")]
    [InlineData("crypt", "crypt", "day")]
    [InlineData("nonsense/noon", "day", "day")]
    [InlineData(null, "day", "day")]
    public void A_scenery_is_read_from_mood_slash_time(string text, string mood, string time)
    {
        Assert.Equal(new Scenery(mood, time), Scenery.Parse(text));
    }
}
