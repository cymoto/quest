# Project notes

Working notes kept by Claude Code while building the game from PLAN.md.

## Versions

- Godot 4.8 .NET (from `project.godot` features and `Godot.NET.Sdk/4.8.0`), .NET 10.
- Renderer: Compatibility. Texture filter: Nearest.

## Screen setup (PLAN.md section 13)

- Base resolution 480 by 270, `canvas_items` stretch, `keep` aspect, `integer` scale mode, so pixels stay
  whole and other window shapes get black bars.
- The window opens at 1440 by 810 (3x) so it fits a laptop screen; full screen or a 1080p window shows 4x.
- UI is built in code at base resolution; text sizes are in base pixels (see `scripts/UI/Ui.cs`).

## Input

Input actions are registered in code by the `Settings` autoload (`scripts/Autoload/Settings.cs`), not in
`project.godot`, so remapping and "reset to defaults" live in one place. Debug keys:

| Key | Action |
|---|---|
| F1 | Show the debug log overlay |
| F2 | Switch which hero you play (combat) |
| F3 | Reload data/tuning.json |
| F4 | Heroes can't die (combat) |
| F6 | Add idle heroes to the grid (combat) |

## Code layout

- `scripts/Core`, `Data`, `Story`, `Campaign`, `Combat`: pure C# rules with no Godot types. They are compiled
  into the game and also into the test project, so rules tests run with plain `dotnet test`.
- `scripts/Autoload`, `Net`, `UI`, `Scenes`: Godot nodes.
- `tests/Quest.Tests`: rules tests (xUnit). Run `dotnet test tests/Quest.Tests` from the project folder.
  The plan suggested a runner inside Godot such as GdUnit4; a plain .NET test project was chosen instead
  because the rules code has no Godot types, so tests run fast from Rider or the command line without the editor.

## Exporting

Add `*.json` to the export preset's "non-resource files" filter so data/ and the sprite JSON ship with the game.

## Guesses taken while building

These are in addition to PLAN.md section 17. Each sits behind one tuning value or one small rule.

| Guess | Where |
|---|---|
| Skill and ult start each fight on full cooldown unless a story `ready` effect readies them | `general.startCooldownFraction` |
| A remote player's prompt gets 0.5 s extra before the host counts it as a fail | `general.promptLagAllowance` |
| Stats never go below zero | `StatBlock` |
| The story target `you` means every player's hero (the whole party), since there are no bots | `StarterTargets` |
| `{voters}` with nobody voting reads "The party" | `TextPlaceholders` |
| Armored skeleton: 80 HP, 10 damage, speed 0.6; bone hound: 25 HP, 6 damage, speed 2 | `enemies.armored_skeleton`, `enemies.bone_hound` |
| Only melee attacks leave the parry queue when their attacker dies; a stuck arrow stays queued | `ParryQueue.DropAttacksFrom` |
| A parried arrow flies back the opposite way it came | `ParryQueue.ReturnShot` |
| A downed Pirate stops reloading (and stays unloaded); his fire keeps burning out | `PirateKit.OnDown` |
| Fire fails (no cooldown) when the Pirate faces the grid edge | `PirateKit.UseUlt` |
| Ties for the nearest hero row go to the upper row | `CombatGrid.NearestRowWithStandingHero` |
| Spawn roll: one roll picks archer, then spearman, else skeleton; an archer over the cap becomes a skeleton | `WaveDirector.PickRandomType` |
