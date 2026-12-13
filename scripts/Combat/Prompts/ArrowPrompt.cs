using System.Collections.Generic;
using System.Linq;
using Quest.Combat.Units;
using Quest.Core;

namespace Quest.Combat.Prompts;

/// <summary>One arrow in a prompt (the arrow keys, or W, S, A and D).</summary>
public enum Arrow { Up, Down, Left, Right }

/// <summary>
/// What one key press did to a prompt: the right next arrow, a wrong one (which fails the prompt), the last
/// arrow (prompt done), or nothing because the prompt had already ended.
/// </summary>
public enum PromptPress { Correct, Wrong, Completed, Ignored }

/// <summary>
/// A row of random arrows to enter before a circular timer runs out (the Paladin's parry and the Cleric's heal).
/// A wrong arrow sends progress back to the first arrow.
/// </summary>
public sealed class ArrowPrompt
{
    public ArrowPrompt(string purpose, IEnumerable<Arrow> arrows, double seconds)
    {
        Purpose = purpose;
        Arrows = arrows.ToList();
        Duration = seconds;
        TimeLeft = seconds;
    }

    /// <summary>Unique within a fight, so a client can tell a new prompt from the one before.</summary>
    public int Id { get; private set; }
    public string Purpose { get; }
    public IReadOnlyList<Arrow> Arrows { get; }
    public int Progress { get; private set; }
    public double Duration { get; }
    public double TimeLeft { get; private set; }
    /// <summary>For remote players: extra seconds the host waits for their answer.</summary>
    public double Allowance { get; set; }
    /// <summary>How many attacks wait behind this one (parry queue), for the screen.</summary>
    public int QueueLength { get; set; }

    public bool IsComplete => Progress >= Arrows.Count;
    public bool IsExpired => TimeLeft + Allowance <= 0;

    public static ArrowPrompt Random(string purpose, int count, double seconds, SeededRandom rng) =>
        new(purpose, Enumerable.Range(0, count).Select(_ => (Arrow)rng.NextInt(4)), seconds);

    /// <summary>
    /// Gives the prompt its id, and remote players a little extra time for their answer to arrive
    /// (PLAN.md section 12). Every prompt goes through here before it is shown.
    /// </summary>
    public ArrowPrompt WithAllowance(HeroUnit hero, CombatSim sim)
    {
        Id = sim.NextId();
        if (sim.IsRemotePlayer(hero.PlayerId)) Allowance = sim.Tuning.Num("general.promptLagAllowance");
        return this;
    }

    public void Tick(double dt) => TimeLeft -= dt;

    public PromptPress Press(Arrow arrow)
    {
        if (IsComplete || TimeLeft <= 0) return PromptPress.Ignored;
        if (Arrows[Progress] != arrow)
        {
            Progress = 0;
            return PromptPress.Wrong;
        }
        Progress++;
        return IsComplete ? PromptPress.Completed : PromptPress.Correct;
    }

    public PromptState ToState(HeroUnit hero) => new()
    {
        Id = Id,
        HeroId = hero.Id,
        PlayerId = hero.PlayerId,
        Purpose = Purpose,
        Arrows = Arrows.Select(a => a.ToString().ToLowerInvariant()).ToList(),
        Progress = Progress,
        TimeLeft = System.Math.Max(0, TimeLeft),
        Duration = Duration,
        QueueLength = QueueLength,
    };
}
