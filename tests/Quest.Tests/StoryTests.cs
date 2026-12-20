using System.Collections.Generic;
using System.Linq;
using Quest.Campaign;
using Quest.Core;
using Quest.Data;
using Quest.Story;
using Xunit;

namespace Quest.Tests;

/// <summary>Helpers for story tests: a party, a run and events written inline.</summary>
public static class StoryKit
{
    public static readonly StoryRules Rules = StoryRules.CreateDefault();

    /// <summary>Players 1..n take the classes in order; player 1 is host.</summary>
    public static RunData Run(params string[] classes)
    {
        var tuning = TestData.Tuning();
        var party = classes.Select((c, i) => new PartyMember(i + 1, c, tuning));
        return new RunData("story-test", party, hostPlayerId: 1) { Place = "Ashmoor", Villain = "Lady Marrow" };
    }

    public static StoryEvent Event(string json)
    {
        var library = new StoryLibrary();
        new EventLoader(Rules, library).LoadFile($"[{json}]", "inline");
        Assert.Empty(library.Problems.Errors);
        return library.Events.Single();
    }

    public static Dictionary<int, int> Votes(params (int Player, int Choice)[] votes) =>
        votes.ToDictionary(v => v.Player, v => v.Choice);

    public static StoryResolution Resolve(StoryEvent ev, RunData run, Dictionary<int, int> votes) =>
        new EventResolver(Rules).Resolve(ev, votes, run);

    public const string TwoChoices = """
    { "id": "fork", "title": "A fork", "text": "Left or right?",
      "choices": [
        { "label": "Left",  "chosen": [ { "stat": "STR", "add": 2, "to": "voters" } ],
                            "outvoted": [ "{voters} sulk.", { "stat": "AGI", "add": 3, "to": "voters" } ] },
        { "label": "Right", "chosen": [ { "stat": "DEF", "add": 2, "to": "voters" } ],
                            "outvoted": [ { "stat": "FAI", "add": 1, "to": "voters" } ] }
      ] }
    """;
}

/// <summary>Story votes: which choice wins, how ties break, and what happens to the players who were outvoted.</summary>
public class VotingTests
{
    [Fact]
    public void Most_votes_wins()
    {
        var run = StoryKit.Run("paladin", "cleric", "elf");
        var result = StoryKit.Resolve(StoryKit.Event(StoryKit.TwoChoices), run, StoryKit.Votes((1, 0), (2, 1), (3, 1)));
        Assert.Equal(1, result.Vote.Winner);
        Assert.Equal("", result.Vote.TieBreak);
    }

    [Fact]
    public void A_tie_goes_to_the_hosts_pick()
    {
        var run = StoryKit.Run("paladin", "cleric");
        var result = StoryKit.Resolve(StoryKit.Event(StoryKit.TwoChoices), run, StoryKit.Votes((1, 1), (2, 0)));
        Assert.Equal(1, result.Vote.Winner);
        Assert.Equal(VoteCounter.HostPick, result.Vote.TieBreak);
    }

    [Fact]
    public void A_tie_the_host_did_not_vote_in_is_a_seeded_coin_flip()
    {
        var votes = new Dictionary<int, int> { [2] = 0, [3] = 1 };
        var first = VoteCounter.Count(2, votes, hostId: 1, new SeededRandom("flip"));
        var again = VoteCounter.Count(2, votes, hostId: 1, new SeededRandom("flip"));
        Assert.Equal(VoteCounter.CoinFlip, first.TieBreak);
        Assert.Equal(first.Winner, again.Winner);
        var winners = Enumerable.Range(0, 40).Select(i => VoteCounter.Count(2, votes, 1, new SeededRandom($"s{i}")).Winner).Distinct();
        Assert.Equal(2, winners.Count());
    }

    [Fact]
    public void Nobody_voting_picks_a_seeded_random_choice()
    {
        var result = VoteCounter.Count(3, new Dictionary<int, int>(), 1, new SeededRandom("none"));
        Assert.Equal(VoteCounter.NobodyVoted, result.TieBreak);
        Assert.InRange(result.Winner, 0, 2);
    }

    [Fact]
    public void Outvoted_effects_go_to_that_choices_own_voters()
    {
        var run = StoryKit.Run("paladin", "cleric", "elf");
        var result = StoryKit.Resolve(StoryKit.Event(StoryKit.TwoChoices), run, StoryKit.Votes((1, 1), (2, 1), (3, 0)));
        var elf = run.Member(3);
        Assert.Equal(8 + 3, elf.Stats.AGI);        // outvoted "Left" gives its own voter +3 AGI
        Assert.Equal(6, elf.Stats.STR);            // the winning choice's effects skip her
        Assert.Equal(10 + 2, run.Member(1).Stats.DEF);
        Assert.Equal(5, run.Member(2).Stats.AGI);  // the Cleric voted with the winners: no outvoted boost
        Assert.True(result.Outcomes[0].Won);       // the winning outcome comes first
        Assert.Contains("Elf sulk.", result.Outcomes[1].Lines);
        Assert.Contains("Elf +3 AGI", result.Outcomes[1].Chips);
    }

    [Fact]
    public void A_choice_with_no_votes_has_no_outvoted_outcome()
    {
        var run = StoryKit.Run("paladin", "cleric");
        var result = StoryKit.Resolve(StoryKit.Event(StoryKit.TwoChoices), run, StoryKit.Votes((1, 0), (2, 0)));
        Assert.Single(result.Outcomes);
    }

    private const string Beam = """
    { "id": "beam", "title": "Beam", "text": "A beam.",
      "choices": [
        { "label": "Lift together",
          "chosen": [ { "if": { "share": 0.75 },
                        "then": [ "It lifts.", { "stat": "STR", "add": 2, "to": "voters" } ],
                        "else": [ "It barely moves.", { "hurt": 5, "to": "voters" } ] } ] },
        { "label": "Walk on", "chosen": [ "You walk on." ] }
      ] }
    """;

    [Fact]
    public void Hidden_three_of_four_threshold_is_met_with_three_votes()
    {
        var run = StoryKit.Run("paladin", "cleric", "elf", "pirate");
        StoryKit.Resolve(StoryKit.Event(Beam), run, StoryKit.Votes((1, 0), (2, 0), (3, 0), (4, 1)));
        Assert.Equal(5 + 2, run.Member(1).Stats.STR);
        Assert.Equal(8, run.Member(4).Stats.STR);
    }

    [Fact]
    public void Hidden_three_of_four_threshold_fails_with_two_votes()
    {
        var run = StoryKit.Run("paladin", "cleric", "elf", "pirate");
        var result = StoryKit.Resolve(StoryKit.Event(Beam), run, StoryKit.Votes((1, 0), (2, 0), (3, 1)));
        Assert.Equal(0, result.Vote.Winner);
        Assert.Equal(5, run.Member(1).Stats.STR);
        Assert.Equal(135, run.Member(1).Hp, 6);
        Assert.Contains("It barely moves.", result.Outcomes[0].Lines);
    }

    private const string ClassChoice = """
    { "id": "sail", "title": "River", "text": "A river.",
      "choices": [
        { "label": "Pay", "chosen": [ "Paid." ] },
        { "label": "Sail it yourselves", "requires": "pirate", "chosen": [ "Sailed." ] }
      ] }
    """;

    [Fact]
    public void Choices_whose_requires_is_not_met_are_hidden()
    {
        var ev = StoryKit.Event(ClassChoice);
        var resolver = new EventResolver(StoryKit.Rules);
        Assert.Single(resolver.VisibleChoices(ev, StoryKit.Run("elf")));
        Assert.Equal(2, resolver.VisibleChoices(ev, StoryKit.Run("elf", "pirate")).Count);
    }

    [Fact]
    public void Events_whose_requires_is_not_met_never_appear()
    {
        var library = TestData.Story();
        var generator = new CampaignGenerator(library, StoryKit.Rules, TestData.Tuning());
        var run = generator.Generate("no-cleric", new[] { new RunPlayer(1, "elf") }, 1);
        var resolver = new EventResolver(StoryKit.Rules);
        Assert.All(run.Nodes.Where(n => n.IsStory), n => Assert.True(resolver.IsAvailable(n.Event, run.Data)));
    }

    [Fact]
    public void Placeholders_name_place_villain_and_voters_by_class()
    {
        const string json = """
        { "id": "p", "title": "P", "text": "T",
          "choices": [ { "label": "Go", "chosen": [ "{voters} reach {place}; {voter} spots {villain}." ] } ] }
        """;
        var run = StoryKit.Run("paladin", "elf", "pirate");
        var result = StoryKit.Resolve(StoryKit.Event(json), run, StoryKit.Votes((2, 0), (3, 0)));
        Assert.Equal("Elf and Pirate reach Ashmoor; Elf spots Lady Marrow.", result.Outcomes[0].Lines[0]);
    }
}

/// <summary>Whole runs: their shape, twin events, the same seed giving the same run, and what fights do to the run.</summary>
public class CampaignTests
{
    private static CampaignRun Generate(string seed, params string[] classes)
    {
        var generator = new CampaignGenerator(TestData.Story(), StoryKit.Rules, TestData.Tuning());
        return generator.Generate(seed, classes.Select((c, i) => new RunPlayer(i + 1, c)), 1);
    }

    [Fact]
    public void A_run_follows_the_campaign_shape_with_ten_different_events()
    {
        var run = Generate("shape", "paladin", "cleric", "elf", "pirate");
        Assert.Equal(15, run.Nodes.Count);
        Assert.Equal(new[] { 3, 8, 14 }, run.Nodes.Where(n => n.IsFight).Select(n => n.Index));
        Assert.Equal(new[] { 4, 9 }, run.Nodes.Where(n => n.IsShop).Select(n => n.Index));
        var events = run.Nodes.Where(n => n.IsStory).Select(n => n.Event.Id).ToList();
        Assert.Equal(10, events.Distinct().Count());
        Assert.False(string.IsNullOrEmpty(run.Data.Villain));
    }

    [Fact]
    public void A_run_uses_at_most_one_event_from_each_twin_group()
    {
        var library = TestData.Story();
        for (int i = 0; i < 60; i++)
        {
            var run = Generate($"twins-{i}", "paladin", "cleric", "elf", "pirate");
            var groups = run.Nodes.Where(n => n.IsStory).Select(n => TwinGroup(library, n.Event.Id)).ToList();
            Assert.Equal(groups.Count, groups.Distinct().Count());
        }
    }

    [Fact]
    public void Each_twin_can_be_the_one_picked()
    {
        var picked = new HashSet<string>();
        for (int i = 0; i < 200; i++)
            foreach (var node in Generate($"twin-pick-{i}", "elf").Nodes.Where(n => n.IsStory)) picked.Add(node.Event.Id);
        Assert.Contains("beggar", picked);
        Assert.Contains("beggar_thief", picked);
        Assert.Contains("shrine", picked);
        Assert.Contains("shrine_dark", picked);
    }

    private static string TwinGroup(Quest.Data.StoryLibrary library, string id) => library.Event(id).Twin ?? id;

    [Fact]
    public void The_same_seed_and_choices_give_the_same_run()
    {
        Assert.Equal(PlayThrough("same"), PlayThrough("same"));
        Assert.NotEqual(PlayThrough("same"), PlayThrough("different"));
    }

    /// <summary>Votes for the first choice at every story node and wins every fight; returns a fingerprint.</summary>
    private static string PlayThrough(string seed)
    {
        var run = Generate(seed, "elf");
        var log = new List<string> { run.Data.Place, run.Data.Villain, run.Data.Quest };
        while (!run.IsOver)
        {
            if (run.Current.IsStory)
            {
                var resolution = run.ResolveStory(StoryKit.Votes((1, 0)));
                log.Add(string.Join("|", resolution.Outcomes.SelectMany(o => o.Lines.Concat(o.Chips))));
            }
            else
            {
                log.Add(run.FightSetup().Seed + string.Join(",", run.Data.NextFight.Flags));
                run.ApplyFightResult(WonWith(run));
            }
            run.Advance();
        }
        log.Add(run.Data.Party[0].Stats.ToString());
        return string.Join("\n", log);
    }

    private static Quest.Combat.FightResult WonWith(CampaignRun run) => new()
    {
        Won = true,
        Heroes = run.Data.Party.Select(m => new Quest.Combat.HeroResult(m.PlayerId, m.ClassKey, m.Hp, false, 0, 0, 0, 0)).ToList(),
    };

    [Fact]
    public void After_a_fight_downed_heroes_get_up_with_twenty_hp_and_changes_clear()
    {
        var run = Generate("getup", "elf", "pirate");
        while (!run.Current.IsFight) { run.ResolveStory(StoryKit.Votes((1, 0), (2, 0))); run.Advance(); }
        run.Data.NextFight.Flags.Add("ambush");
        run.ApplyFightResult(new Quest.Combat.FightResult
        {
            Won = true,
            Heroes = { new(1, "elf", 0, true, 0, 0, 1, 0), new(2, "pirate", 33, false, 0, 0, 0, 0) },
        });
        Assert.Equal(20, run.Data.Member(1).Hp, 6);
        Assert.Equal(33, run.Data.Member(2).Hp, 6);
        Assert.True(run.Data.NextFight.IsEmpty);
    }

    [Fact]
    public void Losing_a_fight_ends_the_run_and_winning_the_boss_wins_it()
    {
        var lost = Generate("lose", "elf");
        while (!lost.Current.IsFight) { lost.ResolveStory(StoryKit.Votes((1, 0))); lost.Advance(); }
        lost.ApplyFightResult(new Quest.Combat.FightResult { Won = false, Heroes = { new(1, "elf", 0, true, 0, 0, 1, 0) } });
        Assert.Equal(RunOutcome.Lost, lost.Outcome);

        var won = Generate("win", "elf");
        while (!won.IsOver)
        {
            if (won.Current.IsStory) won.ResolveStory(StoryKit.Votes((1, 0)));
            else won.ApplyFightResult(WonWith(won));
            won.Advance();
        }
        Assert.Equal(RunOutcome.Won, won.Outcome);
    }

    [Fact]
    public void The_vote_log_records_the_split_and_tie_breaks()
    {
        var run = Generate("log", "paladin", "elf");
        run.ResolveStory(StoryKit.Votes((1, 0), (2, 1)));
        var entry = Assert.Single(run.VoteLog);
        Assert.Equal(VoteCounter.HostPick, entry.TieBreak);
        Assert.Contains("Elf", entry.Outvoted);
    }
}
