# CLAUDE.md

Godot 4.8 .NET (C#) four-hero co-op grid game. The brief is README.md and PLAN.md; working notes are in NOTES.md.

## Code style

Keep things small: small functions with clear names that say what they do, and good object-oriented design,
so the code is very easy for a person to read and change.

## Project rules

- Every gameplay number comes from data/tuning.json; never hard-code one.
- Rules code in scripts/Core, Data, Story, Campaign and Combat stays pure C# with no Godot types, so it is
  testable with `dotnet test tests/Quest.Tests` and the host can run it for everyone.
- `dotnet build` must pass before each commit.
