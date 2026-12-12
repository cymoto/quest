using System.Collections.Generic;
using System.Linq;
using Quest.Campaign;
using Xunit;

namespace Quest.Tests;

/// <summary>Where the party is on the run map, and how far the next fight is.</summary>
public class RunProgressTests
{
    // The campaign shape: fights at stops 4, 8 and 13 (indexes 3, 7 and 12), story everywhere else.
    private static List<CampaignNode> Shape() => Enumerable.Range(0, 13).Select(i => new CampaignNode
    {
        Index = i,
        Kind = i == 3 ? "fight1" : i == 7 ? "fight2" : i == 12 ? "boss" : CampaignNode.StoryKind,
    }).ToList();

    [Fact]
    public void At_the_start_the_first_fight_is_three_stops_away()
    {
        var progress = new RunProgress(Shape(), 0);
        Assert.Equal(1, progress.StopNumber);
        Assert.Equal(13, progress.TotalStops);
        Assert.Equal(3, progress.StopsToNextFight);
        Assert.Equal("fight1", progress.NextFightKind);
    }

    [Fact]
    public void On_a_fight_stop_the_next_fight_is_this_one()
    {
        var progress = new RunProgress(Shape(), 7);
        Assert.Equal(0, progress.StopsToNextFight);
        Assert.Equal("fight2", progress.NextFightKind);
    }

    [Fact]
    public void Past_every_fight_there_is_no_next_fight()
    {
        var nodes = Shape();
        nodes[12].Kind = CampaignNode.StoryKind;
        var progress = new RunProgress(nodes, 9);
        Assert.Null(progress.StopsToNextFight);
        Assert.Null(progress.NextFightKind);
    }

    [Theory]
    [InlineData(0, 5, StopState.Visited)]
    [InlineData(5, 5, StopState.Here)]
    [InlineData(9, 5, StopState.Ahead)]
    public void Each_stop_is_visited_here_or_ahead(int stop, int position, StopState expected)
    {
        Assert.Equal(expected, new RunProgress(Shape(), position).StateOf(stop));
    }
}
