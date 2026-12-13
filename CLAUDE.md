# CLAUDE.md

Godot 4.8 .NET (C#) four-hero co-op grid game. README.md is for people; this file is for Claude Code.

## Working on this project

- Read PLAN.md from top to bottom before starting. It is the brief: every rule, the milestones (section 16)
  and the guesses still to confirm (section 17).
- Build the milestones in order, one at a time. After each one: `dotnet build` passes, the rules tests pass
  (`dotnet test tests/Quest.Tests`), and explain how to test it in Godot (F5). Stop after each milestone unless
  the user has asked you to keep going.
- Anything marked **guess** in the plan is a placeholder: keep it behind one tuning value or one small rule so
  it is cheap to change, and record what you assumed in NOTES.md.
- Leave PLAN.md and the data files in place; the game loads data/ at runtime.
- Keep README.md in sync with the code (folders, main scripts, how to run, status) as milestones land.

## Test-driven development

Use TDD wherever possible: write a failing test first (run it and see it fail), then the smallest code that
makes it pass, then refactor with the tests green. For a bug, the first step is a test that reproduces it.
Rules code (scripts/Core, Data, Story, Campaign, Combat, Net) is always done this way, tested in tests/Quest.Tests.
Graphics and purely visual work (drawing, layout, colours, the theme, animation) are the exception: check those
by running the game or with `--screenshot` instead.

## Code style

Keep things small: small functions with clear names that say what they do, and good object-oriented design,
so the code is very easy for a person to read and change.

Comment the Godot code generously for a reader who knows programming in general but is new to game development
and Godot. Wherever the code uses a Godot or game-dev idea, explain it in a short comment at that spot: what a
node, scene, autoload, signal, tween, CanvasLayer, theme or resource is; when _Ready, _EnterTree, _Process,
_Draw and _UnhandledInput run; what delta time is and why speeds and timers multiply by it; why something is
an autoload; input actions, focus, anchors and containers. Explain why, not only what. This applies to
everything in scripts/Autoload, scripts/Platform (the Steamworks adapters), scripts/Scenes and scripts/UI, both existing code you touch and anything new.
The pure rules code keeps ordinary comments.

## Project rules

- Every gameplay number comes from data/tuning.json; never hard-code one.
- Rules code in scripts/Core, Data, Story, Campaign, Combat and Net stays pure C# with no Godot types, so it is
  testable with `dotnet test tests/Quest.Tests` and the host can run it for everyone.
- Screens draw from `CombatSnapshot`s and events, never from the simulation directly, so online clients work.
- `dotnet build` must pass before each commit.
