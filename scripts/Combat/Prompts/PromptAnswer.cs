using System.Collections.Generic;
using System.Linq;

namespace Quest.Combat.Prompts;

/// <summary>
/// A client's own copy of its hero's prompt (PLAN.md section 12): the host sends the arrows, this machine
/// checks the presses locally, so lag never eats a key, and only the pass is sent back. A wrong arrow
/// goes back to the start, as on the host. Running out of time is the host's call.
/// </summary>
public sealed class PromptAnswer
{
    private readonly List<string> _arrows;

    public PromptAnswer(PromptState prompt)
    {
        PromptId = prompt.Id;
        _arrows = prompt.Arrows.ToList();
    }

    public int PromptId { get; }
    public int Progress { get; private set; }
    public bool IsComplete => Progress >= _arrows.Count;

    /// <summary>Returns true on the press that completes the prompt.</summary>
    public bool Press(Arrow arrow)
    {
        if (IsComplete) return false;
        if (_arrows[Progress] != arrow.ToString().ToLowerInvariant())
        {
            Progress = 0;
            return false;
        }
        Progress++;
        return IsComplete;
    }
}
