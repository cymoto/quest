# Start here

This zip is the brief for a four-hero Steam co-op grid game in Godot 4 with C#.

For Claude Code in Rider:

1. Read PLAN.md from top to bottom before starting.
2. Copy the assets folder into the Godot project as res://assets, keeping its structure.
3. Build the milestones in section 14 in order. Finish each one's acceptance checks before starting the next.
4. Anything marked "assumption" in the plan is a placeholder decision; keep it easy to change. Section 16 lists the questions still open for the designer.
5. Every number in section 13 is a placeholder; load them from data files, never hard-code them.

What's inside:

- PLAN.md: the full game plan (no code).
- assets/sprites/heroes: paladin, priest, elf and pirate sprite sheets at 1x and 3x, each with a JSON file of frames, animations and anchor points. Heroes face right.
- assets/sprites/enemies: skeleton and a crowned skeleton used as the placeholder boss, same format. Enemies face left.
- assets/sprites/effects: arrow, cannonball and smoke puff, with a JSON file.
- assets/sprites/all_sprites_preview.png: every frame at 4x with labels.
