using System.Collections.Generic;
using System.Linq;

namespace Quest.Story;

/// <summary>A problem found while checking story data. Errors skip the event; warnings only report.</summary>
public sealed record LoadProblem(string EventId, string Message, bool IsError)
{
    public override string ToString() => $"{(IsError ? "Error" : "Warning")} in event '{EventId}': {Message}";
}

/// <summary>Collects problems while checking one event. Handlers report through this.</summary>
public sealed class LoadProblems
{
    private readonly List<LoadProblem> _all = new();

    public IReadOnlyList<LoadProblem> All => _all;
    public IEnumerable<LoadProblem> Errors => _all.Where(p => p.IsError);
    public IEnumerable<LoadProblem> Warnings => _all.Where(p => !p.IsError);

    /// <summary>The event being checked; problems are reported against it.</summary>
    public string CurrentEventId { get; set; } = "?";

    public void Error(string message) => _all.Add(new LoadProblem(CurrentEventId, message, true));
    public void Warning(string message) => _all.Add(new LoadProblem(CurrentEventId, message, false));

    public bool HasErrorsFor(string eventId) => _all.Any(p => p.IsError && p.EventId == eventId);
}
