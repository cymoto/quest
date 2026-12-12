# Start here

This zip is the brief for a four-hero Steam co-op grid game in Godot 4 with C#. It holds a plan, sprite sheets and data files, and no game code.

**First instruction for Claude Code:** read README.md and PLAN.md, build milestone 1 only, then stop and explain how to test it.

How to use it:

1. The designer unzips this straight into the Godot .NET project folder, so PLAN.md, README.md, assets and data sit next to project.godot. The project already uses the Compatibility renderer, Nearest texture filtering and a C# solution.
2. Read PLAN.md from top to bottom before starting. Section 16 lists the milestones; build them in order, one at a time, and after each one stop and explain how to test it before going on.
3. Load every gameplay number from data/tuning.json; never hard-code one.
4. Anything marked **guess** in the plan is a placeholder decision; keep it easy to change. Section 17 lists every guess for the designer to confirm.
5. Leave this README, PLAN.md and the data files where they are. They are the brief, and the data files are loaded by the game.

What's inside:

- **PLAN.md:** the full game plan, version 2, built from the designer's story mode and grid combat prototypes.
- **data/tuning.json:** every number: hero stats and abilities, enemies, fights and waves, story fight-start effects, the campaign shape. Entries marked `_guess` were not prototyped.
- **data/story/events.json:** 19 starter story events, plus places, villains, quest lines and known enemy types.
- **data/story/EVENT_FORMAT.md:** how story events are written: fields, effects, targets, conditions, placeholders and bot tags.
- **assets/sprites/heroes:** Paladin (white and red), Cleric, Elf and Pirate sheets. Heroes face right.
- **assets/sprites/enemies:** skeleton, shield spearman, spearman without shield, skeleton archer, and a crowned purple skeleton for the boss. Enemies face left.
- **assets/sprites/effects:** arrow, cannonball and smoke puff.
- **assets/sprites/all_sprites_preview.png:** every frame at 4x with labels.

Every sheet is one row of 40 by 30 pixel frames, at 1x (use in game) and 3x (for portraits and previews), with a JSON file giving frame names, suggested animations, the feet anchor and other anchor points in 1x pixels.
