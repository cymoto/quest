using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story;

/// <summary>
/// What effect, condition and target handlers see while one choice's list runs:
/// the run, the voters for this choice, and the outcome being written.
/// </summary>
public sealed class StoryContext
{
    public StoryContext(StoryRules rules, RunData run, IEnumerable<PartyMember> voters, StoryOutcome outcome)
    {
        Rules = rules;
        Run = run;
        Voters = voters.ToList();
        Outcome = outcome;
    }

    public StoryRules Rules { get; }
    public RunData Run { get; }
    public IReadOnlyList<PartyMember> Voters { get; }
    public StoryOutcome Outcome { get; }

    public IReadOnlyList<PartyMember> Party => Run.Party;
    public SeededRandom Rng => Run.Rng;

    public IEnumerable<PartyMember> NonVoters => Party.Where(m => !Voters.Contains(m));

    public void Narrate(string text) => Outcome.Lines.Add(TextPlaceholders.Fill(text, this));
    public void AddChip(string chip) => Outcome.Chips.Add(chip);

    /// <summary>Runs a nested effect list (for if/then/else).</summary>
    public void RunList(System.Text.Json.Nodes.JsonNode list) => Rules.Effects.RunList(list, this);
}
