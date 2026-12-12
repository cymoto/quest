using System.Collections.Generic;

namespace Quest.Story;

/// <summary>What one choice did when it was resolved: its narration lines and effect chips.</summary>
public sealed class StoryOutcome
{
    public int ChoiceIndex;
    public string Label;
    public bool Won;
    public List<int> VoterIds = new();
    public List<string> Lines = new();
    /// <summary>Short summaries of effects, e.g. "Elf, Pirate +3 AGI" or "+2 Bone hound next fight".</summary>
    public List<string> Chips = new();
}
