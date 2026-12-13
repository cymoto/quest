using System.Collections.Generic;
using System.Linq;

namespace Quest.Net;

/// <summary>The names players show in the lobby: their Steam name when they sent one, "Player N" when not.</summary>
public static class PlayerNames
{
    /// <summary>Longest name shown (guess, NOTES.md): long Steam names are cut so the lobby rows stay tidy.</summary>
    public const int Limit = 20;

    /// <summary>The name with spaces trimmed and cut to the limit; empty when nothing is left.</summary>
    public static string Clean(string name)
    {
        var trimmed = (name ?? "").Trim();
        return trimmed.Length > Limit ? trimmed[..Limit].TrimEnd() : trimmed;
    }

    /// <summary>A name nobody in the lobby has: the sent name, "Name (2)" if taken, or the lowest free "Player N".</summary>
    public static string Pick(string sentName, IReadOnlyCollection<string> taken)
    {
        var name = Clean(sentName);
        return name.Length == 0 ? FreeNumber(taken) : Unique(name, taken);
    }

    private static string Unique(string name, IReadOnlyCollection<string> taken)
    {
        if (!taken.Contains(name)) return name;
        int copy = 2;
        while (taken.Contains($"{name} ({copy})")) copy++;
        return $"{name} ({copy})";
    }

    /// <summary>"Player 2" to "Player 4": the lowest number nobody in the lobby has.</summary>
    private static string FreeNumber(IReadOnlyCollection<string> taken)
    {
        int number = 2;
        while (taken.Contains($"Player {number}")) number++;
        return $"Player {number}";
    }
}
