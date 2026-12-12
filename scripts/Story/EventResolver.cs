using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story;

/// <summary>What happened at one story event: the vote and every outcome, the winning one first.</summary>
public sealed class StoryResolution
{
    public StoryEvent Event;
    public List<StoryChoice> Choices;
    public VoteResult Vote;
    public List<StoryOutcome> Outcomes = new();
}

/// <summary>
/// Plays out a story event once the votes are in: the winning choice runs its "chosen" list with its own
/// voters, and every losing choice that got a vote runs its "outvoted" list with its own voters.
/// </summary>
public sealed class EventResolver
{
    private readonly StoryRules _rules;

    public EventResolver(StoryRules rules) => _rules = rules;

    /// <summary>The choices the party can see: those whose "requires" holds.</summary>
    public List<StoryChoice> VisibleChoices(StoryEvent ev, RunData run) =>
        ev.Choices.Where(c => _rules.Conditions.Test(c.Requires, NoVoteContext(run))).ToList();

    /// <summary>True when the event can appear for this party.</summary>
    public bool IsAvailable(StoryEvent ev, RunData run) =>
        _rules.Conditions.Test(ev.Requires, NoVoteContext(run)) && VisibleChoices(ev, run).Count > 0;

    private StoryContext NoVoteContext(RunData run) => new(_rules, run, new List<PartyMember>(), new StoryOutcome());

    /// <param name="votes">Player id → index into VisibleChoices.</param>
    public StoryResolution Resolve(StoryEvent ev, IReadOnlyDictionary<int, int> votes, RunData run)
    {
        var choices = VisibleChoices(ev, run);
        var vote = VoteCounter.Count(choices.Count, votes, run.HostPlayerId, run.Rng);
        var resolution = new StoryResolution { Event = ev, Choices = choices, Vote = vote };
        resolution.Outcomes.Add(RunChoice(choices, vote.Winner, won: true, vote, run));
        foreach (var losing in vote.VotersByChoice.Keys.Where(c => c != vote.Winner).OrderBy(c => c))
            resolution.Outcomes.Add(RunChoice(choices, losing, won: false, vote, run));
        return resolution;
    }

    private StoryOutcome RunChoice(List<StoryChoice> choices, int index, bool won, VoteResult vote, RunData run)
    {
        var choice = choices[index];
        var voterIds = vote.VotersFor(index);
        var outcome = new StoryOutcome { ChoiceIndex = index, Label = choice.Label, Won = won, VoterIds = voterIds };
        var voters = voterIds.Select(run.Member).Where(m => m != null);
        var ctx = new StoryContext(_rules, run, voters, outcome);
        _rules.Effects.RunList(won ? choice.Chosen : choice.Outvoted, ctx);
        return outcome;
    }
}
