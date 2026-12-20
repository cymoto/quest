# Game plan: four-hero Steam co-op grid adventure (Godot 4, C#)

Version 2, 2026-12-12. Written for Claude Code working in JetBrains Rider.

This version is built from two browser prototypes the designer played and refined: a story mode demo and a grid combat demo. Their rules are settled unless marked **guess**. Every guess is also listed in section 17, with what was assumed, so the designer can change it later. Keep each guess behind one tuning value or one small, separate rule so it is cheap to change.

This plan contains no game code. It describes what to build, how to lay it out, and the order to build it in. Two data files come with it and are meant to be loaded by the game as they are: the tuning numbers and the starter story events (section 4).

---

## 1. The game in one paragraph

One to four players team up online through Steam. Each picks a different hero: Paladin, Cleric, Elf or Pirate. A run is a randomly generated campaign of 15 stops: 3 story events, a fight, a weapon shop, 3 story events, a fight, a weapon shop, 4 story events, then a boss. At each story event everyone votes on what to do at the same time; the winning choice happens, and losing choices that got votes can still have their own effects, such as stat boosts for the players who voted that way. Fights are real-time on a grid 6 rows tall and 10 columns wide, against waves of skeletons, shielded spearmen, archers, troll giants, ice wizards and necromancers. Each hero has STR, DEF, AGI and FAI stats, plus a basic attack, a skill and an ult on cooldowns. The Paladin parries with arrow-key prompts, and the Cleric's healing ult needs an arrow sequence too. Nothing carries over between runs.

## 2. Design pillars

1. **Co-op first.** Every class does something the others can't. Nobody can pick a class someone else has.
2. **Readable real-time combat.** Everything lives on a 6 by 10 grid; enemies step about one square a second.
3. **Every vote counts.** Outvoted players can still get their own outcome, and hidden vote thresholds reward agreeing.
4. **Fresh every run, written in data.** Campaigns come from a seed; story events are plain JSON; every number is in one tuning file.

## 3. Tech stack

- **Engine:** Godot 4, .NET edition, C# only. The designer has made an empty Compatibility-renderer project with the texture filter set to Nearest and a C# solution, and opens it in Rider. Use whatever 4.x version is installed; record it in the project's notes.
- **Steam:** a Steamworks library that works with Godot 4 C#. Candidates to check when the Steam milestone starts: GodotSteam with its C# bindings (includes a Steam multiplayer peer), or Steamworks.NET or Facepunch.Steamworks from NuGet plus a small custom multiplayer peer over Steam networking sockets. Pick one, note why, and keep it behind the session layer in section 12 so it can be swapped. Use Steam's public test app id 480 until the designer has a real app id, kept in one config value.
- **Tests:** a C# test runner that runs inside Godot (for example GdUnit4) for rules tests.
- **Keep dependencies small.** No other gameplay frameworks.

## 4. What comes in this zip and where it goes

The designer unzips this into the Godot project folder, so these sit next to `project.godot`:

- **PLAN.md** – this plan. **README.md** – the short start-here note.
- **assets/sprites/** – all sprite sheets (section 14).
- **data/tuning.json** – every gameplay number: hero stats and abilities, enemy stats, fight sizes, story fight-start effects, campaign shape. The game must read every number from here, never hard-code one. Entries marked `_guess` were not prototyped.
- **data/story/events.json** – 49 starter story events (9 look-alike twin pairs among them), each with a pixel art scene in **assets/story/scenes/**, plus lists of places, villains and quest lines, and the known enemy types.
- **data/story/EVENT_FORMAT.md** – the story event format: fields, effects, targets, conditions and text placeholders. It is the specification for the story event loader in section 9.

Suggested folders for code and scenes (create them in milestone 1):

- **scenes/** – one scene per screen (Boot, MainMenu, Lobby, ClassSelect, Story, Combat, RunEnd) and reusable pieces (Grid, HeroUnit, EnemyUnit, Projectile, ArrowPrompt, PartyPanel, AbilityBar).
- **scripts/** – grouped as Core (run state, seeded random, tuning loader), Data (JSON loading and checking), Story (events, effects, conditions, voting), Campaign (generator), Combat (simulation, heroes, abilities, enemy types, waves, prompts), Net (session layer, messages), UI.
- **tests/** – rules tests.

Suggested autoloads: **Tuning** (loads data/tuning.json once), **GameSession** (players, classes, who is host), **RunState** (seed, the run's stops, position, party HP and stats, pending next-fight changes), **NetSession** (section 12).

Keep the combat simulation free of nodes and drawing, as the combat demo did: one plain C# class that holds the grid, heroes, enemies, shots and timed zones and advances by a time step, sending out events (hero moved, enemy hit, shield broke, parry prompt started, and so on). Scenes only draw what the simulation reports and send it inputs. This makes the rules testable and lets the host run them for everyone.

## 5. Heroes and stats

### 5.1 Stats

Every hero has four stats. Starting values are per class (table below); story events add or remove points for the rest of the run.

| Stat | Rule (values in tuning.json) |
|---|---|
| STR | Damage dealt × (1 + STR × 0.03) |
| DEF | Damage taken × 50 / (50 + DEF), so 50 DEF halves it. Applied before shields. |
| AGI | Every cooldown (basic, skill, ult) counts down at (1 + AGI × 0.02) speed, and the Pirate's reload time is divided by the same rate. |
| FAI | Max HP = base HP + FAI × 5. When a story event changes FAI, current HP changes by the same amount. |

| Class | STR | DEF | AGI | FAI | Base HP | Max HP at start |
|---|---|---|---|---|---|---|
| Paladin | 5 | 10 | 3 | 8 | 100 | 140 |
| Cleric | 3 | 4 | 5 | 10 | 40 | 90 |
| Elf | 6 | 2 | 8 | 3 | 65 | 80 |
| Pirate | 8 | 5 | 2 | 5 | 85 | 110 |

The class key in all data is lower case: `paladin`, `cleric`, `elf`, `pirate`. The display names are Paladin, Cleric, Elf and Pirate.

### 5.2 Paladin (white armor, red accents)

- **Basic, Lance:** hits the square in front, 14 damage, 0.8 s cooldown. Hits every enemy in that square.
Redesigned 2026-12-12, after M6 was built and played in the combat demo; `PaladinKit` was reworked to the rules below in milestone M6.5 and the old shield keys were removed. Every number is in `paladin.holyLance`, `paladin.holyWave`, `skillCd` and `ultCd` in tuning.json.

- **Skill, Holy lance:** his lance fills with holy light and strikes every enemy in the next 3 squares of his row in the direction he faces, 22 damage each (scaled by STR), 7 s cooldown. It hits every enemy stacked on a square and passes through heroes standing in the way. Damage lands 0.15 s after he uses it, as the beam (`effects/holy_lance`) reaches full length. Sheet: play `attack`.
- **Ult, Holy wave:** a wall of holy light (`effects/holy_wave`) sweeps the whole grid from the left edge to the right at 14 squares a second. Every enemy it passes is carried along to the far-right column, or to the farthest free square left of a hero standing in that row. It does no damage (`holyWave.dmg` is 0, tunable; if set, it hits each enemy once). Heroes aren't moved. 25 s cooldown.
  - A carried enemy drops any attack it has waiting in the Paladin's parry queue (no penalty) and waits 0.4 s before its next step. Enemy arrows and rocks already in the air keep flying.
- **Parry (only when a player controls him):** whenever an attack is about to hit him, a prompt of 8 random arrows (up, down, left, right) appears above his head with a circular 4 s timer (changed from 4 arrows in 2 s by the designer 2026-12-12; the 4 s is a **guess** that keeps half a second per arrow, like the Cleric's heal prompt). Pressing a wrong arrow sends progress back to the first arrow.
  - Pass: he takes no damage and deals 20 damage back (scaled by STR). A parried melee hit damages the attacker. A parried arrow flies back down his row at 12 squares a second and hits the first enemy in the way.
  - **Parry queue:** every attack aimed at him joins a queue. Melee attackers freeze in their wind-up frame; enemy arrows stop on him and stay there. He answers one prompt per queued attack, in order, each with fresh arrows and a fresh timer. If he misses one, every attack still in the queue hits him at once.
  - If a queued attacker dies, its attack leaves the queue with no penalty and the next prompt starts. If the Paladin goes down, the queue clears.
  - Build the queue so any future enemy projectile can stop on him the same way.

### 5.3 Cleric (players call her the priest)

Redesigned 2026-12-12, after M4 was built; `ClericKit` was reworked to the rules below the same day and the old Drain code and its `drain*`, `skillCd`, `ultCd` and `ultHeal` keys were removed. Every number is in `cleric.holyArrow` and `cleric.faith` in tuning.json.

- **Basic, Censer:** hits the square in front, 9 damage, 0.9 s cooldown. Hits every enemy in that square.
- **Skill, Holy arrow (charged):** hold the skill button to charge for up to 5 s. While charging she kneels in prayer (sheet animations `kneel` then `pray`) and can't move or use her other abilities. Release to stand and fire (`shoot`, with the angel wings) one holy arrow down her row at 8 squares a second. It passes through heroes and hits every enemy ahead in her row.
  - **Damage is low on purpose:** 1 at a tap up to 20 at a full 5 s charge. It grows exponentially with the charge time, doubling each second, so short charges are very weak.
  - **Its real job is the faith meter:** every enemy it hits adds faith, 3 at a tap up to 25 at full charge, on the same curve.
  - The arrow doesn't heal anyone. Her only healing is the ult, so she has to hit enemies to heal.
  - Curve for both: value = min + (max − min) × (2^t − 1) / (2^5 − 1), with t the charge time in seconds.
  - The arrow's size grows with the charge: `effects/holy_arrow` has 11 sizes, one per half second.
  - 4 s cooldown, starting when she fires. She is busy for 0.3 s after firing (can't move or act; **guess** from the demo, `holyArrow.afterFireBusy`).
- **Faith meter:** 0 to 100, shown on her HUD. Only her holy arrow fills it.
- **Ult, Heal:** **no cooldown.** It can be used whenever she has at least 10 faith and a hero is in the square in front. Casting empties the whole meter and heals that hero by 80 × (faith ÷ 100), or **revives them at that much HP if they are down**, so a fuller meter means a bigger heal. If no hero is in front, it fails and the meter stays as it was.
  - When a player controls her, casting the heal starts a prompt of 8 random arrows with a circular 4 s timer. Enter them all in time and the heal lands on the hero who was in front when she cast it. Miss the timer and the heal doesn't happen, but the meter still empties.

### 5.4 Elf

- **Basic, Arrow:** an arrow down her row, 10 damage, 10 squares a second, stops at the first enemy. 0.7 s cooldown.
- **Skill, Pierce:** an arrow that hits every enemy in her row in the direction she faces, 18 damage, 6 s cooldown.
- **Ult, Volley:** one arrow in every row at once, starting from her column, 30 damage each, each stopping at the first enemy. 22 s cooldown.

### 5.5 Pirate

- **Basic, Cannon:** a heavy cannonball down his row with unlimited range, 45 damage, 9 squares a second, stops at the first enemy. **He can only fire when loaded,** and firing empties the cannon. He starts every fight loaded. Its 0.3 s cooldown only guards against double clicks.
- **Skill, Reload:** takes 2 s (divided by his AGI rate) and locks him in place while it runs. Fails if he's already loaded. No cooldown beyond the reload itself.
- **Ult, Fire:** fire covers every square of the row ahead of him for 2 s, 30 damage per second to every enemy in it, ticking 4 times a second. He is stuck in place and can't act while it burns. 24 s cooldown.

### 5.6 Shared ability rules

- An ability can't be used while it's cooling down or while its hero is busy (reloading, breathing fire).
- "The square in front" is the square next to the hero in the direction they face. "Down the row" means from the hero toward the grid edge they face. (Section 6.6, facing up and down, was dropped.)
- Shields absorb damage after DEF. A new shield keeps the larger of the old and new amounts and the longer time.
- No friendly fire.
- A hero at 0 HP is down: they lie in their square, can't act and can't be hit. Only the Cleric's ult revives during a fight. After a fight, downed heroes get up with 20 HP (**guess**, from the story demo). If every hero is down at once, the fight is lost and the run ends.

## 6. Grid combat

### 6.1 Grid and movement

- 6 rows by 10 columns. Column 0 is the left edge, column 9 the right edge.
- Heroes move freely one square at a time in any direction, with a 0.15 s move delay, and face the way they last moved left or right (they start facing right). Sprites face right; flip them to face left. (Section 6.6 would have extended this to four directions; it was dropped.)
- A hero can't enter a square that holds another hero (standing or down) or any enemy.
- Starting squares (row, column, counting from 0 at the top left): Paladin (2, 3), Cleric (2, 2), Elf (1, 1), Pirate (4, 1).
- **Enemies can share a square with each other.** Nothing blocks an enemy except a standing hero and the grid edge. Enemies walk over downed heroes. Enemies in a shared square are drawn fanned out slightly so each stays visible.
- Draw units in lower rows in front of units in higher rows.

### 6.2 Enemies (an extensible registry)

Enemy types live in a registry keyed by type id. Each entry gives its sprite sheet, its stats from tuning.json, an optional setup step when it spawns, and an **act** step the simulation calls once per enemy step (every 1 / speed seconds, slowed by the fight-start slow). New enemy types are added as new entries with their own act step; the combat system never checks for a type by name. The designer plans to write custom behaviours, so keep the shared helpers (move toward a hero row, melee strike, shoot along a row) easy to reuse.

Shared melee step (skeleton and spearman). (Section 6.6 would have replaced it with a four-direction step; it was dropped.)

1. If its row has no standing hero, it moves one row toward the nearest row that has one, unless a standing hero is in that square. That uses up the step.
2. Otherwise, it looks up to its reach ahead and strikes the first standing hero there (against a player-controlled Paladin the strike joins the parry queue instead).
3. Otherwise, if the next square ahead is off the grid, it turns around. Melee enemies turn at both edges.
4. Otherwise it walks one square forward.

| Type id | Sheet | HP | Damage | Speed | Behaviour |
|---|---|---|---|---|---|
| skeleton | skeleton | 40 | 8 | 1 | Melee step, reach 1 |
| spearman | spearman, then spearman_broken | 50, plus a 150 HP shield | 12 | 0.6 | Melee step, reach 1 (was 2; changed by the designer 2026-12-12 after playtesting). The shield soaks all damage first, from any side; leftover damage from the breaking hit goes to HP. Swap to the broken sheet when it breaks. |
| skeleton_archer | archer | 30 | 6 per arrow | 1 | Never walks forward. Stays on the back column, steps up or down one row at a time toward the nearest row with a standing hero, and once in such a row aims for 0.4 s then shoots left down the row every 2.5 s. Arrows fly at 6 squares a second and hit the first standing hero they reach. |
| rock_troll | rock_troll | 140 | 20 per rock | 0.4 | **guess**, see below. Ranged like the archer: holds the back column and steps up or down one row at a time toward the nearest row with a standing hero. In such a row it lifts a boulder for 0.8 s (`attack_windup`) and throws it left down the row every 4 s (`attack_strike`). Rocks (`effects/rock`) fly at 5 squares a second and hit the first standing hero. Rocks join the parry queue like arrows; a parried rock flies back gold. |
| club_troll | club_troll | 200 | 30 | 0.35 | **guess**. Melee step, reach 1. Slow and tough, one huge hit (shake the screen). No knockback or stun. |
| ice_wizard | ice_wizard | 45 | 5 | 0.8 | **guess**. Melee step, reach 1, except he stops walking forward once he reaches column 5 and holds there (he still changes rows and pokes a hero right in front). **While he is alive, every hero in his row moves and recharges cooldowns at ×0.6** (the Pirate's reload and other busy timers aren't slowed). Two wizards in one row don't stack. |
| necromancer | necromancer | 60 | none | 0.5 (one pulse every 2 s) | **guess**. Never moves or turns from the square he spawns on (column 9). No attack. **While he is alive, every other enemy in his row deals ×1.5 damage and steps ×1.3 faster.** Each step is a visible buff pulse (`cast`) when another enemy shares his row. Two necromancers in one row don't stack. |
| armored_skeleton | armored_skeleton | 90 | 12 | 0.6 | **guess** (M6.7). Melee step, reach 1. **Plate armor:** every hit loses 8 damage, never below 1. Holy damage (holy lance, holy arrow, holy wave) ignores the armor. |
| bone_hound | bone_hound | 25 | 6 | 2 | **guess** (M6.7). Melee step, reach 1. **Leap, once per life:** when a standing hero is in the square ahead and the square behind that hero is free, it jumps over the hero, lands facing back, and bites on its next step. |
| powder_keg | powder_keg | 20 | 35 (blast) | 0.7 | **guess** (M6.7). Walks like the melee step. When a standing hero is in reach it stops and lights its fuse; 1.5 s later it explodes, hitting every hero **and every enemy** in the 3 by 3 squares around it, and dies. Killed before that, it explodes 0.2 s later where it fell. The blast can't be parried. |
| wraith | wraith | 35 | 10 | 0.8 | **guess** (M6.7). Melee step, reach 1, but heroes don't block it: it walks through them. It is solid for 2.5 s, then faded for 2 s, over and over. While faded, only holy damage hits it and shots fly through it. Its hit also takes 15 faith from the Cleric's meter. |
| bog_slime | bog_slime | 80 | 10 | 0.5 | **guess** (M6.7). Melee step, reach 1. When it dies it splits into 2 slimelings, one in the row above and one in the row below (on its own square where a row is off the grid). |
| slimeling | slimeling | 20 | 5 | 1.5 | **guess** (M6.7). Melee step, reach 1. Doesn't split. Only appears from a bog slime. |
| grave_worm | grave_worm | 70 | 12 bite, 15 burst | 1.5 underground | **guess** (M6.7). Spawns burrowed (the `walk` animation, a dirt mound): it can't be hit and nothing blocks it, and it moves toward the nearest hero row. In that row, it shakes the ground for 0.8 s in the free square in front of the frontmost standing hero, then bursts out there, hitting that hero for 15. From then on it never moves and bites at reach 1 every 1.5 s. |
| soul_crystal | soul_crystal | 60 | none | none | **guess** (M6.7). Only in the bone lich's fight (6.8). Never moves or attacks. |
| boss | skeleton_boss | see 6.4 | | | **guess**, see 6.4 |
| troll_king, bone_lich, grave_admiral | troll_king, bone_lich, grave_admiral | see 6.7 to 6.9 | | | **guess**, bosses with their own fights |

Notes on the four new types (added 2026-12-12 from the combat demo; every rule and number is a **guess**, see section 17):

- **Giants** (both trolls) take up one square for the rules like everyone else; only their art is bigger: 60 by 42 frames with the feet anchor at x 30, y 41.
- The **ice wizard's slow** and the **necromancer's buff** are auras checked every frame from who is alive and in which row, not timed effects, so they end the moment he dies or someone changes rows. Show them: a pale blue tint on the slowed heroes' row and a frost ring under each slowed hero; a purple tint on the buffed enemies' row and green motes rising from each buffed enemy.
- The necromancer's buff multiplies the damage of every attack a buffed enemy starts, including arrows and rocks, and divides its step time.
- Add a shared ranged step for the archer and the rock troll (hold column 9, seek a hero row, wind up, shoot down the row), and an optional hold column for the melee step, so the new types reuse the existing helpers.

Notes on the six new types (added 2026-12-12 for M6.7; every rule and number is a **guess**, see section 17). Each one is meant to push a different hero's kit:

- **Armored skeleton** rewards the Pirate's cannon and the Paladin's holy attacks, and shrugs off the Elf's basic arrows and the censer. It replaces the grey-tinted placeholder; story events already name it.
- **Bone hound** goes for the back line (often the Cleric and the Elf). It also replaces its placeholder. A hound in mid-leap is in the air for 0.25 s and can't be hit; it can't leap onto a square that holds an enemy, off the grid, or over two heroes.
- **Powder keg** is best shot from range: the Pirate or the Elf can pop it while it walks among other enemies, and its blast hurts them too (chain blasts set off other kegs). Show its 3 by 3 blast area with `danger_tile` while the fuse burns. The holy wave carries it like any enemy and its fuse keeps burning.
- **Wraith** is the holy damage check: the Cleric's holy arrow and the Paladin's holy lance hit it while it fades. Draw it at about 35% opacity while faded. It ignores the parry queue only while faded (a faded wraith can't attack).
- **Bog slime** punishes piercing attacks a little less than it looks: the slimelings land in the rows above and below, so a hero who was safe one row over gets company.
- **Grave worm** can't be stopped by blocking a row; the burrow is the warning to move. While burrowed, the holy wave doesn't carry it and its bite doesn't use the parry queue until it has surfaced (its burst does; a parried burst still lets it surface).
- **Spawn without code yet:** until an enemy's own act step is written, the registry spawns it as a placeholder with its own sheet, HP, damage and speed from tuning.json, using the shared melee step. Any unknown enemy name in an event must load without crashing and be reported in the debug log.

### 6.3 Waves and fights

- Enemies spawn on column 9, in a random row whose column-9 square has no hero, facing left.
- A fight is a list of waves from tuning.json. A wave spawns one enemy every 1.5 s. When a wave is fully spawned and every enemy is dead, there's a 3 s pause before the next. There's a 1.5 s pause before wave 1.
- Each spawn picks its type by chance: archer chance (only while fewer than the archer cap are alive), spearman chance, otherwise skeleton.
- Wave sizes are multiplied by 0.5 + 0.125 × number of heroes, rounded, never below 1 (confirmed by the designer; the demo always used full-size waves). There are no bot companions, so in solo one hero fights the 5/8-size waves alone; expect to tune the solo factor once fights are playable.
- The fight is won when all waves are cleared, and lost when every hero is down.
- **Any type by chance (M6.7, guess):** a fight may list `enemyChances` (type id to chance per spawn) and `maxAlive` (type id to the most that can be alive at once) in tuning.json. Each spawn first rolls these in order, then the archer and spearman chances, otherwise skeleton. Fight 1 now has a few bone hounds and armored skeletons; fight 2 and the boss fights mix in the M6.7 types. The rock troll, club troll, ice wizard and necromancer still only come from story events and the boss fights that list them.
- **Second mixed test fight** (`fights.mixedTest2`, guess): one wave of exactly 2 armored skeletons, 2 bone hounds, 2 powder kegs, 2 wraiths, a bog slime and a grave worm, offered from the main menu like the mixed test fight.
- **Boss test** (`fights.bossTest`, guess): a main menu option that opens any one of the boss fights (6.7 to 6.9) straight away with all four heroes, for testing.
- **Mixed test fight** (`fights.mixedTest`, from the demo): one wave with exactly 4 skeletons, 2 spearmen, 1 archer, 1 rock troll, 2 club trolls, 1 ice wizard and 1 necromancer in random order, one every 1.2 s, not scaled by party size. Offer it from the main menu next to the quick fight (**guess**). The demo's AI party of four won it in about 25 s.
- Fight 2 uses the demo's tested fight: 5 waves of 8, 12, 16, 20 and 24, with 20% archers (at most 3 alive) and 25% spearmen. With all four heroes run by the demo's simple AI, the party won every time in about 140 to 150 s; one hero alone lost in wave 1 or 2. Fight 1 is lighter (confirmed by the designer): 3 waves of 8, 12, 16 with no archers and 15% spearmen.

### 6.4 The boss

No boss was prototyped. The designer confirmed this design; all numbers are in tuning.json:

- The boss is named after the run's villain (from the villains list) and uses the crowned purple skeleton sheet drawn at 2x size, while still occupying one square for the rules.
- 600 HP, 20 damage, speed 0.5, melee reach 1, using the shared melee step. Every 10 s it calls in 2 skeletons at column 9.
- The boss fight has 2 waves of adds (6 and 10, same type chances as fight 2, at most 2 archers); the boss arrives with wave 1. The fight is won when the boss and every add are dead.
- Story events can raise or lower the boss's HP by a percent.

**Which boss (added 2026-12-12 for M6.7, guess).** The campaign's final `boss` node opens the fight that `campaign.villainBoss` in tuning.json names for the run's villain; villains not listed get the fight above (`fights.boss`). Every boss is still named after the villain.

| Villain | Fight | Boss | Section |
|---|---|---|---|
| King Ossian the Hollow | boss_troll | troll_king (the Mountain King) | 6.7 |
| Lady Marrow, Mother Ossuary | boss_lich | bone_lich | 6.8 |
| the Grave Admiral | boss_admiral | grave_admiral | 6.9 |
| the Bone Abbot, the Rattling Bishop | boss | the crowned skeleton above | 6.4 |

**What the new bosses share (guess).** All in the rules core, all numbers in `enemies.<boss>` in tuning.json:

- **Drawn big, one square for the rules,** like the crowned skeleton (`drawScale` 2). Each has its own fight in `fights` with `bossType` naming it, and `bossArrivesWithWave` as before. The fight is won when the boss and every add are dead.
- **Telegraphed attacks.** A boss attack aimed at squares first marks them with `danger_tile` for its warning time, then hits whoever is standing there when it lands. A hero can step out. The marked squares are part of the snapshot so online clients draw them. These attacks don't use the parry queue unless the section says so.
- **Phases.** A boss changes phase the first time its HP drops to a share of max HP (`phase2At`), with a short roar or cast (0.8 s, during which it doesn't act) and a screen shake. The phase is in the snapshot.
- **Boss HP changes from story events** scale the new bosses the same way.

### 6.5 What a fight receives from the story, and returns

A fight node opens the grid combat and passes in:

- The party: each hero's class, current HP, max HP and stats (with story boosts).
- The fight's waves from tuning.json, scaled for party size.
- All enemy changes since the last fight: `spawn` adds enemies of that type to wave 1 (**guess**); `remove` takes that many spawns out of wave 1, never below 1 (**guess**).
- Start-state flags: **ambush** (enemies spawn 2 columns closer, on column 7), **headstart** (wave 1 starts 2 s later; the story demo said "2 squares further", which can't happen when enemies already spawn on the edge, so this is a **guess**), **shield** (every hero starts with a 30 HP shield for 6 s), **slow** (enemies move at half speed for the first 5 s). The values are in tuning.json.
- Heroes whose skill or ult starts the fight ready.
- The boss HP change in percent.

It returns: won or lost, each hero's HP and down state after the fight, and a summary for the end screen (damage dealt, healing done, times downed, parries). The story map then clears the next-fight changes, gets downed heroes up with 20 HP (confirmed by the designer), and moves on.

### 6.6 Facing up, down, left and right (added 2026-12-12, dropped 2026-12-12)

**Dropped:** the designer decided not to do up and down facing. Nothing in this section is built or planned; units keep facing left or right. The up and down sprite sheets stay in the assets, unused. The rest of this section is kept only as a record.

The designer asked for heroes and enemies to attack up and down as well as sideways. Every unit now faces one of four directions, and every rule that says "the square in front", "ahead", "down the row" or "in her row" works along the line the unit faces. Built in milestone M6.6. Numbers are in `facing` in tuning.json; every rule marked **guess** is also in section 17.

**Facing as data**

- Replace the ±1 `Facing` int with a small value type, for example `Dir` (Left, Right, Up, Down) with `DRow`, `DCol`, `Opposite` and `IsVertical`. `GridPos.Ahead(dir, n)` steps along it.
- **The line ahead** of a unit is the squares from its square to the grid edge in its facing direction: the rest of its row when it faces left or right (up to 9 squares), the rest of its column when it faces up or down (up to 5 squares).
- Projectiles carry a `Dir` and move along their line. A shot flying left or right keeps its row and moves along the columns, as now; a shot flying up or down keeps its column and moves along the rows. The "a unit that steps onto or past a shot is hit" rule works the same way on both axes.
- `CombatSnapshot` carries every hero's and enemy's `Dir`, and so do the events that already carry facing (hero moved, enemy moved, enemy turned, holy lance, shots). Screens pick sprites from the snapshot, never from the simulation.

**How heroes turn**

- A direction key moves the hero one square that way and turns them to face it, in all four directions (before, only left and right changed facing).
- If that square can't be entered (grid edge, another hero, an enemy), the hero turns to face it without moving.
- **Turn key:** while Turn is held (Shift; controller left shoulder), a direction key turns the hero in place without moving (**guess**). This is how a player changes row and then faces back along it.
- Turning in place waits on the same timer as moving (`facing.turnDelay`, 0.15 s, the move delay; **guess**).
- A hero who can't move can't turn either: the Cleric while charging, the Pirate while reloading or breathing fire, anyone busy or down (**guess**).
- Abilities read the facing at the moment they're used. Turning afterwards doesn't redirect a lance that is about to land, a shot in flight, a fire zone or the Cleric's heal target.
- While a player's own arrow prompt is up, direction keys answer it and don't move or turn the hero (as now).

**Hero abilities facing up or down** (anything not listed works the same, along the column)

- **Paladin:** the lance hits every enemy in the square above or below. The holy lance hits every enemy in the next 3 squares up or down his column (`holyLance.reach`; fewer near the edge), with `effects/holy_lance_vertical`. The holy wave doesn't use his facing: it always sweeps the whole grid left to right (**guess**).
- **Parry:** works whatever way he faces, from any side, as now. A parried melee hit damages its attacker. A parried arrow or rock flies back along the line it arrived on, the opposite way, and hits the first enemy in the way: an arrow that came down his column flies back up it.
- **Cleric:** the censer hits the square in front; the holy arrow flies along her column and hits every enemy ahead in it; the heal ult heals or revives the hero in the square in front, **which can now be the square above or below her**.
- **Elf:** basic arrow and pierce along her column. Volley facing up or down: one arrow in every column at once, starting from her row and flying the way she faces, each stopping at the first enemy (**guess**: that is 10 arrows instead of 6).
- **Pirate:** the cannonball flies along his column. The fire ult burns every square of the column ahead of him (up to 5 squares).
- Everything that passes through heroes still does.

**Enemies facing up or down**

The shared melee step becomes this. It builds on the tracking already in `EnemyMoves.MeleeStep` (nearest standing hero, change row, turn toward, strike, walk), adding vertical strikes:

1. **Strike:** if a standing hero is within reach in the line ahead, strike the first one (against a player-controlled Paladin it joins the parry queue). Only enemies may stand between.
2. **Turn to a hero in reach:** otherwise, if a standing hero is within reach straight up, down, left or right of it, turn to face that hero. Turning uses up the step (`facing.enemyTurnUsesStep`, **guess**), so the player sees the turn before the hit; next step rule 1 strikes if the hero is still there. If more than one is in reach, face the nearest; on a tie, prefer the one in its own row, then the one above.
3. **Change row:** otherwise, if the nearest standing hero is in another row, step one square up or down toward that row, **facing the way it steps** (so it shows its up or down sheet while it walks between rows). If a standing hero fills that square, that hero is within reach and rule 2 has already turned it to them, so the old sidestep around a hero in the way is only needed as a fallback when reach is 0.
4. **Face along the row:** otherwise (the hero is in its row), if it isn't facing toward that hero, turn to face them. This uses up the step, as the current `TurnToward` does, and includes turning from up or down to left or right after arriving in a row.
5. **Walk:** otherwise walk one square forward, unless it is holding at its hold column (the ice wizard).
6. **Nobody standing:** wander left and right as now. An enemy facing up or down first turns to face left (**guess**).

Other enemy rules:

- **Ranged step (skeleton archer, rock troll):** they still keep to column 9. New first rule: if no standing hero is in its row but one stands in column 9 above or below it, it turns to face the nearest such hero, aims, and shoots along the column (**guess**, `facing.rangedShootAlongColumn`; it makes column 9 unsafe for heroes). Turning restarts the aim. Otherwise as now: seek a hero row, face left, aim, shoot left.
- Enemy arrows and rocks flying up or down hit the first standing hero in their column and join the parry queue like any other.
- Reach counts squares along the line in all four directions (the spearman's reach 1 reaches the square above, below, left or right).
- **Unchanged:** the ice wizard's slow and the necromancer's buff still cover their row; the ice wizard's hold column still limits only left and right walking; the necromancer never moves or turns (his up and down sheets exist for later); the spearman's shield still blocks from every side.
- **Holy wave:** it carries enemies right whatever way they face. A carried enemy faces left when it lands (**guess**).

**Drawing**

- Every hero and enemy sheet has two more: `<name>_down_sheet` (front view, facing the player) and `<name>_up_sheet` (back view). They have the same frame names, frame count and animations as the side sheet, so swapping the texture when the facing changes keeps the animation playing. Left and right use the side sheet, flipped as now. Never flip the up and down sheets.
- Up and down frames are taller, so weapons can reach into the square above or below: 40 by 48 with the feet anchor at (20, 37), and 60 by 60 for the trolls with the feet anchor at (30, 49). Put the feet anchor on the square's floor as with side sheets. Each sheet's JSON lists its anchors (lance tip, muzzle, arrow start, staff gem and so on); the dead frame is the side sheet's.
- Shots and beams going up or down: `effects/arrow_vertical`, `effects/holy_arrow_vertical`, `effects/holy_lance_vertical` (96 px, three squares of 32), all drawn pointing up; flip them vertically when they go down. Cannonballs and rocks are round and work any way. The Cleric's wings facing up or down use `effects/angel_wings_front`: behind her when she faces down, in front of her when she faces up (her back is toward us).
- Squares are 40 wide and 32 tall, so a shot moving N squares a second covers 40N px a second sideways but 32N px a second up or down. The simulation works in squares; only the drawing converts.
- `assets/sprites/vertical_sprites_preview.png` shows every side, down and up sheet together. `tools/art/make_vertical_sprites.py` rebuilds them.

### 6.7 The Mountain King (troll king boss, added 2026-12-12)

A huge troll in a crown and fur cape with a stone hammer (`troll_king` sheet). Used for King Ossian the Hollow. Built in M6.7; every number is a **guess** in `enemies.troll_king`.

- **900 HP, speed 0.3,** melee step with reach 1 for 30 damage (this hammer swing uses the parry queue).
- **Ground slam, every 8 s:** a 1.2 s wind-up (`slam` frames 0 to 1) marks the 3 by 3 squares in front of him, then hits every hero there for 25. Not parryable: the answer is to step back. Shake the screen.
- **Boulder toss, every 6 s:** marks the squares of 2 random standing heroes (1.5 s warning), then drops a boulder on each for 20. Each boulder leaves `rubble` on its square for 8 s. Rubble blocks walking for heroes and enemies, but not shots. A hero standing on the square when it lands is hit and pushed to a free square next to it (left first).
- **Phase 2 at half HP:** roars (`roar`), calls in 1 club troll and 1 rock troll at column 9, then slams every 5 s and moves 1.5 times as fast.
- **The fight** (`fights.boss_troll`): 2 waves of 5 and 8, with armored skeletons and at most one club troll alive from the waves; he arrives with wave 1.
- **How it plays:** the Paladin holds him at the front and parries the hammer; everyone else watches the floor. The holy wave carries him back to column 9 like any enemy, which buys time between slams; the cannon and the holy arrow are the damage.

### 6.8 The bone lich (added 2026-12-12)

A floating skeletal queen with a bone crown and a frost staff (`bone_lich` sheet). Used for Lady Marrow and Mother Ossuary. Built in M6.7; every number is a **guess** in `enemies.bone_lich`.

- **700 HP. She never walks;** she stays on column 9 and has no melee attack.
- **Soul crystals:** when she arrives, 3 `soul_crystal` enemies appear on columns 6, 7 and 8, each in a different row. **While any crystal is alive she can't be hurt** (hits show "immune"). Draw a thin violet line from each crystal to her.
- **Frost lance, every 5 s:** picks the row of a random standing hero, marks the whole row for 1.5 s, then fires `frost_beam` along it: every hero in the row takes 18 and moves and recharges at ×0.6 for 3 s (like the ice wizard's slow, not stacking with it). Not parryable.
- **Raise the dead, every 12 s:** 2 skeletons appear at column 9.
- **Phase 2, when the last crystal breaks:** she can be hurt, and every 6 s she teleports to a random row of column 9 (`teleport`, 0.4 s). At half HP, 2 crystals grow back once, on columns 7 and 8.
- **The fight** (`fights.boss_lich`): 2 waves of 6 and 8, with archers, wraiths and at most one ice wizard alive; she arrives with wave 1.
- **How it plays:** a race to break the crystals spread across rows (the Elf's volley and pierce shine), while staying out of the marked row. The Cleric's heal matters after each frost lance.

### 6.9 The Grave Admiral (added 2026-12-12)

A drowned ghost captain with a tricorn hat, a cutlass and an anchor on a chain (`grave_admiral` sheet). Built in M6.7; every number is a **guess** in `enemies.grave_admiral`.

- **800 HP, speed 0.5.** He walks in like the melee step but holds at column 8, striking at reach 1 for 15 (parryable).
- **Anchor hook, every 9 s:** after a 0.8 s wind-up (`throw`) he throws the anchor along the row of the standing hero who is furthest back (lowest column), at 8 squares a second. It hits the first standing hero in that row for 10 and drags them up to 3 squares toward him (stopping before any occupied square), and it cancels a Cleric's charge. It uses the parry queue like a rock: a parried anchor drops and does nothing.
- **Broadside, every 10 s:** he raises his cutlass (`signal`) and marks 2 random columns between 0 and 5 for 1.5 s, then cannon fire hits every hero in them for 25 (`explosion` on each marked square). Not parryable. For 2 s after each broadside he fades like a wraith (only holy damage hits him).
- **Phase 2 at half HP:** every 8 s a `tide_wave` sweeps the grid from right to left and pushes every standing hero 1 square left (not off the grid, not into an occupied square); it doesn't hurt. Every 7 s he calls a powder keg or a wraith at column 9.
- **The fight** (`fights.boss_admiral`): 2 waves of 6 and 10, with archers, wraiths and at most 2 powder kegs alive; he arrives with wave 1.
- **How it plays:** the back line is the target, so heroes keep moving and the Paladin stands in the hooked row to parry. The tide pushes everyone toward the left edge, where the broadside can pin them; the holy wave pushes his adds back.

## 7. Controls

- Move: WASD or the arrow keys. Basic: J, Space, or hold the left mouse button (holding repeats it). Skill: K or the right mouse button. Ult: L or Q.
- (Dropped with section 6.6.) Turn in place: hold Shift and press a direction (section 6.6; **guess**). Pressing a direction toward a square you can't enter also turns you without moving.
- Arrow prompts (parry, heal) are answered with WASD or the arrow keys. While a player's own prompt is up, those keys answer the prompt and don't move them.
- Controller (**guess**, not prototyped): left stick or d-pad to move and answer prompts, A basic, X skill, Y ult, hold left shoulder to turn in place.
- Every input is remappable in Settings.

## 8. Campaign

- The run shape is in tuning.json: story, story, story, fight1, shop, story, story, story, fight2, shop, story, story, story, story, boss.
- The host picks a seed string and shares it. Every random roll in a run (which events appear, `chance` conditions, `random` targets, tie coin flips) comes from one generator seeded with it, so every machine builds the same run.
- Each run picks a place, a villain (the boss) and a quest line from the lists in events.json, then 10 different events from the pool, each placed in a location by tags and weights (9.4).
- Events whose `requires` the party can't meet are left out of the pool. Choices whose `requires` isn't met are hidden.
- Within a run, HP and stat changes carry forward. Nothing carries over between runs.
- Add a debug option to start a run from a typed seed.

### 8.1 The weapon shop (added 2026-12-20)

Asked by the designer: "after every boss battle add a store where players can buy or upgrade weapons". The only boss is the run's last stop, so (**guess**) a shop stop follows fight 1 and fight 2 instead. Every number and name is in `shop`, `paladin.lance`, `paladin.hammer`, `pirate.cannon` and `pirate.grapeshot` in tuning.json.

- **Gold (guess):** every hero gets `shop.goldPerFight` for each fight the party wins (100 for fight 1, 150 for fight 2). Gold carries forward through the run.
- **Weapons** are bought once and then swapped back and forth for free. **Upgrades** have one price per level (their `prices` list), need their weapon owned, and stay with that weapon when the hero swaps.
- **Paladin (asked by the designer):** he can swap his lance and shield (the designer calls it the sword) for a **war hammer**. The hammer's basic attack is a big, slow overhead swing: 45 damage to every enemy in the square in front, landing 0.4 s after he starts, 2.2 s cooldown, and he can't move or act while it comes down (**guesses**). With the hammer a passed parry still blocks the hit but doesn't hit back: no damage to a melee attacker, and a parried shot just drops. **Sharper parry** upgrades the lance: +10 parry damage per level, 3 levels (**guess**). Skills and ult are unchanged; with the hammer he points it forward for the holy lance.
- **Pirate (asked by the designer):** he can convert his long cannon to a **grape shot cannon**: shorter range, but every shot hits every enemy in a block 2 squares deep and 2 rows tall right in front of him (his row and the one below, or above on the bottom row; the designer said "4 block square", read as 2 by 2, **guess**), 22 damage. It still needs loading. **Heavier shot** adds 8 damage per level, 3 levels. **Longer barrel** upgrades the long cannon's range: the ball now drops after 6 squares (it used to fly to the edge), +2 per level, 2 levels (**guesses**).
- The Cleric and the Elf have nothing to buy yet.
- **Co-op:** each player shops for their own hero. A purchase goes to the host, who checks it and tells everyone; every machine then makes the same purchase. The run moves on when every player has pressed Done (a player who leaves isn't waited for).

## 9. Story mode

### 9.1 The event system

- Events are loaded from JSON in the format in data/story/EVENT_FORMAT.md. Writers can add files of events without touching code.
- **Effects, conditions and targets are each a registry of small handlers keyed by name.** Adding a new kind of effect, condition or target means adding one handler; the JSON format doesn't change. The starter set: stat change, heal, hurt (never below 1 HP), spawn, remove, fight start flag, ready skill or ult, boss HP percent, narration, and if/then/else. Targets: party, voters, nonvoters, random, random_voter, weakest, strongest, host, you, or a class. Conditions: class in party, has classes, votes at least, share at least, unanimous, party size, seeded chance, stat in range, and all, any, not. EVENT_FORMAT.md has the exact names and fields.
- Text placeholders: {place}, {villain}, {voters}, {voter}. Name voters by class ("Elf and Pirate").
- On load, check every event and report problems with the event's id and a plain message (unknown effect, missing label, more than 4 choices, and so on). A bad event is skipped, never a crash.

### 9.2 Voting

- Everyone votes at the same time and sees each other's votes as they come in: a vote bubble over each hero and small portraits on the choice. A player's vote locks once cast.
- Optional vote timer: 10 s, 20 s, or off, chosen by the host in the lobby (default 20 s). A player who doesn't vote in time doesn't count. In solo, the timer is off and the pick resolves at once.
- Most votes wins. A tie goes to the host's pick. If the host voted for neither tied choice, it's a seeded coin flip between them (**guess**). If nobody voted, a seeded random choice wins (**guess**).
- The winning choice runs its `chosen` list, where voters means the players who voted for it.
- Every losing choice that got at least one vote runs its `outvoted` list, where voters means that choice's own voters.
- Conditions are never shown, so `share`, `votes` and `unanimous` act as hidden thresholds.
- **Twins** (added 2026-12-12, needs code): events can carry an optional `twin` group name. Twins share the title, text, scene and choice labels but have different outcomes (an honest beggar who blesses you, or a pickpocket who robs you and costs faith). When the campaign picks its story events, it shuffles the available ones as now and then keeps only the first event of each `twin` group, so each version is equally likely and a run never meets both. A small change in `CampaignGenerator.PickEvents` plus `StoryEvent.Twin` read by the parser; rules test: over many seeds no run holds two events of one group, and every member of a group gets picked. Until it's coded, both twins can rarely show up in one run, which is harmless.
- The result screen shows the winning outcome first, then each outvoted outcome, each with effect chips such as "Elf, Pirate +3 AGI" or "+2 Bone hound next fight". Everyone sees all outcomes (**guess**).

### 9.3 Story screen layout (as built in the demo)

- A progress track across the top: every stop of the run, with the current one highlighted.
- A scene strip with the party walking a side-scrolling road, a background per event mood (day, dusk, night, forest, crypt), and a small crown on the host's hero.
- The event's scene picture above the text (added 2026-12-12): `image` names a 96 by 54 PNG in assets/story/scenes/, shown scaled up in whole steps with Nearest filtering; an event with no picture, or an unknown name, shows the text with no gap.
- The story text and up to 4 lettered choices, with each player's vote shown on the choice.
- A side panel: each hero's HP bar and stats (with plus or minus against their base), and a preview of the next fight's enemies and start-state changes.
- After the boss, an end screen with a log of every vote: the split, tie-breaks, and who was outvoted.

### 9.4 Tags and random events (added 2026-12-16)

The designer asked for the story events to use tags with random generation. Each event in events.json is now a piece: it has a `kind` (`obstacle` or `discovery`), thing `tags` (undead, person, treasure...), and `needs`/`forbids` lists of location tags. data/story/pieces.json holds the rest:

- **Allowed tags**, grouped (location, thing, kind, approach, run). The loader reports any tag that isn't on the list and skips that event, so typos can't make dead ends.
- **Locations** (road, forest, pass, river, coast, village, graveyard, ruins, marsh, catacombs), each with a weight, tags, and words for the slots `{spot}`, `{path}` and `{cover}` that event and choice text can use.
- **Shared choices (rules)** that join any event whose scene fits: "Leave it be" for discoveries, "Slip through the {cover}" for obstacles with cover (its outcome rolls on the voters' best AGI), "Howl for the wolves" and "Send your skeleton scout ahead" (only shown once an earlier choice gave the run that tag), and a Cleric prayer on holy ground. An event never goes past 4 choices and never gets a second choice with the same approach.
- **Villain tags**: events that share a tag with the run's villain are likelier.

How a run picks (all from the run's seed, so every machine builds the same run): for each story stop, weigh every unused event the party can meet by its `weight` (default 1, 0 turns it off) times `story.generator.fitBoost` if it fits the villain; roll a number between 0 and the total and take the event whose share the roll lands in. Then do the same over the locations the event fits, with the last stop's location cut to `story.generator.locationRepeatCut` of its weight. Twins still count as one group. Run tags come from the `addTag` effect and are read by the `hasTag` condition.

## 10. No bot companions

The designer decided against bots. Nobody plays a class that no player picked: a party of one is one hero alone, a party of two is two heroes, and so on. Only players vote. Fights get smaller for fewer heroes through the party-size scaling in section 6.3. The story demo's bot voters and the combat demo's AI allies are not part of the game.

## 11. Screens and flow

Boot → Main Menu (Play solo, Host game, Join, Settings, Quit) → Lobby → Class Select → campaign loop (Story, Combat or Shop for each node) → Run End (victory or defeat, the vote log, per-hero totals) → back to the Lobby with the same group.

- **Lobby:** player list with Steam names, the host's options (vote timer, seed field for debugging), Start for the host only.
- **Class Select:** four class cards with the idle sprite, stats and three abilities. A class someone picked is greyed out with their name. Players can change until they lock. The host starts when everyone has locked.
- **Combat HUD:** a frame per hero (portrait, HP, shield, down marker, Pirate's loaded marker or reload bar); the local player's three abilities with cooldown rings and their keys; wave number; enemy HP bars (and the spearman's shield bar) when damaged; floating damage and heal numbers; the arrow prompt with its circular timer above the prompted hero.
- **Settings:** volume, fullscreen, input remapping, screen shake on or off.

## 12. Online co-op

- **Host-authoritative.** The host's machine runs the campaign, the votes and the combat simulation. Other players send requests (move, use an ability, vote, prompt result) and the host decides.
- **Swappable transport (built 2026-12-13).** Everything networked talks to one message hub (`NetHub`, in `scripts/Net`): players send *requests* to the host, the host sends *results* to everyone, and the two kinds have separate handlers, so a client can never send a result. The hub sits on an `INetTransport`, a plain packet pipe with a star shape (clients talk only to the host, id 1): no transport offline for solo (same code path, the host is the only player), `LoopbackTransport` in memory for the unit tests, `ENetTransport` for local-network and direct-IP play (several game windows on one PC), and later a `SteamTransport` (lobbies plus relayed networking, no port forwarding) that only has to implement the same interface. Only `NetSession` (the autoload) picks and polls the transport. The lobby (`LobbySync`), the run (`RunSync`) and fights (`CombatLink`) are plain C# with unit tests; the autoloads only change screens.
- **Combat sync:** clients send inputs only. The host sends a state snapshot about 20 times a second (positions as squares, HP, shields, cooldowns, slows, loaded state) plus reliable one-off events (ability used, projectile spawned, hit, down, death, wave start, fight end). Clients animate between snapshots.
- **Prompts in co-op:** each player answers only their own hero's prompt. The host creates the prompt (arrows and time limit) and sends it to that player; the player's game shows it and sends back pass or fail. The host waits for the answer up to the time limit plus a small allowance for lag, and treats no answer as a fail (**guess**). If nobody plays the Paladin, there are no parries.
- **Story sync:** the host sends the event, votes as they arrive, the timer and the resolved outcome. Everyone builds the same run from the shared seed, but the host's results are final.
- **Steam lobby:** host creates a friends-only lobby with 4 seats; friends join through the Steam overlay invite or the friends list. No joining once the run starts.
- **Disconnects (confirmed by the designer):** if a client leaves mid-run, their hero is removed from the run (no bot takes over). If the host leaves, the run ends for everyone and they return to the main menu.

## 13. Pixel and screen setup

- Use the 1x sheets in game and scale the whole picture up by a whole number so pixels stay sharp (texture filter Nearest, already set by the designer).
- Suggested base resolution 480 by 270, scaled 4x to 1920 by 1080, with integer scaling and black bars on other shapes.
- Suggested square size 40 by 32 pixels at 1x, so the grid is 400 by 192 and leaves room for the HUD.
- Build animations by slicing each sheet left to right using its JSON. Put each sprite's origin at its feet anchor (x 20, y 29) and place that point on the square's floor. Anchor points in the JSON are in 1x pixels from the frame's top-left; mirror their x when a sprite is flipped.

## 14. Art in the zip

Every sheet is one horizontal row of 40 by 30 pixel frames at 1x and at 3x, with a JSON file giving frame names, suggested animations, anchor points and notes. Heroes face right; enemies face left.

**Up and down sheets (added 2026-12-12):** every hero and enemy below also has a `_down_sheet` (front view) and an `_up_sheet` (back view) with the same frames, in 40 by 48 frames (trolls 60 by 60). Section 6.6 was dropped, so these sheets are unused for now. It describes them, plus the vertical effects `arrow_vertical`, `holy_arrow_vertical`, `holy_lance_vertical` and `angel_wings_front`.

- **heroes/paladin** (white and red): idle, walk_step, attack_windup, attack_thrust, shield. Anchors: lance tip, shield centre, prompt position.
- **heroes/cleric** (redesigned 2026-12-12): idle, swing, crouch, pray, shoot. Animations: idle, attack, kneel, pray (loops while charging), shoot, recover. Anchors: censer vent in each pose, swing pivot, charge glow centre, prayer hands, arrow start, prompt position.
- **heroes/elf:** idle, draw. Anchor: arrow start.
- **heroes/pirate:** idle, fire (already shifted back for recoil). Anchor: muzzle.
- **enemies/skeleton**, **enemies/skeleton_boss**, **enemies/spearman**, **enemies/spearman_broken:** walk_1, walk_2, attack_windup, attack_strike, dead.
- **enemies/archer:** walk_1, walk_2, aim, release, dead. Used by the `skeleton_archer` enemy type.
- **enemies/rock_troll**, **enemies/club_troll** (60 by 42 frames, feet anchor x 30, y 41): walk_1, walk_2, attack_windup, attack_strike, dead. Stone-grey troll carrying a boulder; mossy green troll with a studded club.
- **enemies/ice_wizard**, **enemies/necromancer** (40 by 30): walk_1, walk_2, cast_windup, cast, dead, with a staff gem anchor for aura particles. Blue hat, robe and ice staff; purple hood, robe and green soul-gem staff.
- **effects:** arrow (13 by 1; tint red for enemy arrows and gold for a parried arrow), cannonball, smoke puff (4 frames), holy arrow (11 sizes by charge), angel wings (2 frames, drawn behind the Cleric when she fires), rock (spun in code), holy lance (3 frames, a beam 3 squares long), holy wave (3 shimmer frames, exactly as tall as the grid).
- **enemies/armored_skeleton**, **enemies/bog_slime**, **enemies/slimeling**, **enemies/wraith** (added for M6.7, 40 by 30): walk, windup, attack, death. Steel-plated skeleton with a red plume; big green slime with a skull inside, and its small version; hooded teal ghost (draw at about 35% opacity while faded).
- **enemies/bone_hound:** walk (running), leap, attack (bite), death. **enemies/powder_keg:** walk, fuse (also as windup), death; anchor at the fuse. **enemies/grave_worm:** walk (burrowed mound), erupt, idle (surfaced), attack (bite), death. **enemies/soul_crystal:** walk (its resting glow; it never moves), hurt (cracked), death.
- **enemies/troll_king**, **enemies/bone_lich**, **enemies/grave_admiral** (40 by 30, drawn at 2x like skeleton_boss): the troll king has walk, attack, slam, throw, roar, death; the lich has walk (hovering), cast, windup, teleport, death, with a staff gem anchor; the admiral has walk, attack, throw (anchor), signal (broadside), death, with an anchor-hand anchor.
- **effects (M6.7):** danger_tile (a warning square, 2 frames), explosion (5 frames), anchor and chain_link, frost_beam (a 40 px tile repeated along the row, 3 frames), tide_wave (as tall as the grid, front on the left, 3 frames), rubble. These new sheets are side view only; the designer dropped up and down facing.
- **all_sprites_preview.png:** every frame at 4x with labels (made before the trolls, wizards, necromancer and holy effects were added).

**Missing art** (use simple placeholders with clear names so they're easy to swap): grid tiles and story backgrounds for the five moods, the fire ult, the Cleric's charge glow and faith meter, the ice wizard's frost ring and the necromancer's buff motes, shield glows, downed poses, arrow prompt icons and timer ring, a reload bar, portraits (crop from the 3x sheets), UI frames, the host crown, vote bubbles, and all sound and music. Sounds and music go through one audio service so they can be dropped in later.

## 15. Tuning

Every number in this plan is a placeholder and lives in data/tuning.json, grouped as general, stats, the four heroes, enemies, fights, story fight-start effects and campaign. Load the file once at startup; add a debug key that reloads it while the game runs, so the designer can tune without restarting.

## 16. Milestones (build in this order)

Each milestone ends with a playable or testable build and its acceptance checks passing. **Do one milestone at a time, then stop and explain to the designer how to test it.**

**Deferred (designer's decision, 2026-12-12): online co-op.** The full game is built offline first: one player,
story mode with votes, grid combat with every hero, enemy, skill and ult, the fights, the boss and the quick
fights. **M7** (local-network multiplayer) and **M8** (Steam) are put aside for later. Groundwork from M7 is
in (2026-12-13, asked for by the designer): the networking code with unit tests, on a swappable transport
(section 12): the lobby, class picks, votes and the vote timer, the story outcomes, fights with snapshots, events
and each player's own prompts, and the disconnect rules, tested over an in-memory network with up to four
machines, and played end to end over ENet by the headless smoke runs (two and three game windows, a player
quitting mid-fight, a join refused once the run started, the host closing). What's still to do for M7 is the
four-window playtest in the acceptance check by a person; M8 (the Steam transport and lobby) is untouched. Until then,
keep co-op cheap to finish: rules and state stay separate from input and visuals, players act only through
command objects (`CombatCommand`, votes, picks), the party is always a list of players even with one, and
networking stays behind `ICombatSession` and `NetSession`. M9 (polish) and M10 (checklist) go ahead offline.

**M1 – Project basics and art import**
- Works in the empty Godot .NET project the designer made, right after unzipping into it.
- Check the project settings: texture filter Nearest, base resolution and integer scaling from section 13, and the main input actions from section 7.
- Create the folders from section 4 and the autoloads as empty shells, with Tuning loading data/tuning.json.
- Import every sheet in assets/sprites with Nearest filtering, and build each sheet's animations from its JSON.
- A gallery scene, set as the main scene for now, showing every hero and enemy animating at the game's scale on a dark background, with their names.
- Acceptance: pressing F5 in Godot opens the gallery with no errors in the output panel; every sprite is crisp (no blur); heroes face right and enemies face left; the solution builds in Rider with no errors.

**M2 – Rules core and tests**
- The test runner, the seeded random generator, the stat formulas, and the event data loader with its checks.
- Acceptance: rules tests pass for STR, DEF, AGI (cooldowns and reload) and FAI (including current HP moving with FAI); the same seed always gives the same random sequence; data/story/events.json loads all 49 events with no problems reported, and a deliberately broken test event is reported by id and skipped.

**M3 – Grid combat with one hero and skeletons**
- The combat simulation (section 4) and Combat scene: grid, hero movement and facing, the enemy registry with the skeleton, the shared melee step, waves, win and lose. A debug key to switch which hero you play.
- Acceptance: the hero reaches every square and can't leave the grid or enter an occupied square; skeletons step once a second, share squares, move toward the nearest row with a hero, turn at both edges and hit the hero in front; clearing all waves shows a win and losing all heroes shows a loss.

**M4 – All four heroes**
- Every ability in section 5, shields, the Cleric's charged holy arrow and faith meter, the Pirate's loaded and reload states, fire, down and revive, and both arrow prompts, including the full parry queue. Debug options to make heroes unable to die and to place extra, idle heroes on the grid, so abilities that target allies (heal, revive, shields) can be tested alone.
- Acceptance: rules tests for every ability in sections 5.2 to 5.5, including: melee hits every enemy in the square in front; basic arrows and cannonballs stop at the first enemy; pierce hits all enemies ahead in the row; the volley fires in all six rows; the Pirate can't fire unloaded or move while reloading or burning; the holy arrow's damage and faith follow the charge curve and it hits every enemy ahead in her row; the heal scales with faith, empties the meter, revives a downed hero and keeps the meter with nobody in front; a missed heal prompt still empties the meter; a wrong arrow resets a prompt; a missed parry lands every queued attack at once; a queued attacker dying drops only its attack.

**M5 – All enemies**
- The spearman (shield, broken sheet, reach 1), the skeleton archer (back column, row seeking, aim, arrows into the parry queue, parried arrows flying back), placeholder armored skeleton and bone hound, the spawn chances and archer cap, fight 1 and fight 2 from tuning.json.
- Acceptance: the spearman's shield absorbs damage until broken and the leftover goes to HP; archers never leave column 9 and only shoot rows with a standing hero; fight 1 and fight 2 play through to a win or a loss with one hero at solo wave size, and the designer gets a note of how far the hero got and how long it took, for tuning.

**M6 – Story mode and the full campaign, solo**
- The Story screen (section 9.3), voting with solo instant pick, all effects, conditions and targets, the campaign generator, fight nodes opening the Combat scene with the handoff in 6.5, the boss, and the Run End screen with the vote log.
- Acceptance: a full solo run with one hero plays from Main Menu to Run End; the same seed and choices give the same run; rules tests cover a clear win, a tie broken by the host, the coin flip, outvoted effects going to their own voters, a hidden 3 of 4 threshold, choices hidden by `requires`, and each fight-start flag changing the fight as described.

**M6.5 – Paladin rework and the new enemies** (added 2026-12-12, after M6)
- Rework `PaladinKit` to the holy lance and holy wave (section 5.2) and remove the old shield keys from tuning.json; add the rock troll, club troll, ice wizard and necromancer to the enemy registry with their auras (section 6.2); the mixed test fight in the main menu (section 6.3); the new sheets and effects in the gallery.
- Acceptance: rules tests that the holy lance hits enemies 1 to 3 squares ahead (all stacked ones) and not 4; the holy wave carries every enemy to column 9 (or the farthest free square before a hero), moves no hero and drops their queued parry attacks; rocks join the parry queue; the ice wizard stops at column 5 and slows only heroes in his row, and only while alive; a necromancer never moves and buffs only other enemies in his row; two of either in a row don't stack. The mixed test fight plays through to a win or a loss.

**M6.6 – Facing up and down** (added 2026-12-12, after M6.5; test-first) **Dropped 2026-12-12: not to be built.**
- Four-way facing for heroes and enemies (section 6.6): the `Dir` type, the line ahead, vertical shots, the Turn input action, every hero ability along a column, the new melee step with vertical strikes, the ranged step's column shot, facing in snapshots and events, and the up and down sprite sheets and vertical effects in the Combat scene and the gallery.
- Write each rule test before its code. Acceptance: rules tests that
  - a direction key moves and faces that way in all four directions; pressing toward an edge, a hero or an enemy only turns; Turn plus a direction only turns; a charging Cleric, a reloading or burning Pirate and a downed hero can't turn;
  - the Paladin's lance hits every enemy in the square above (and below) and not one two squares away; the holy lance facing up hits enemies 1 to 3 squares up the column and not 4, and stops at the grid edge;
  - an Elf arrow fired up stops at the first enemy in her column and ignores enemies in other columns; pierce facing down hits every enemy below her in the column; the volley facing up fires one arrow in each of the 10 columns;
  - a cannonball fired down hits the first enemy below; the fire ult facing up covers every square above the Pirate in his column and nothing else;
  - the holy arrow facing down passes a hero and hits every enemy below in the column; the Cleric's heal facing up heals (and revives) the hero in the square above;
  - a skeleton with a standing hero right above it turns up on one step and strikes on the next; a skeleton whose nearest hero is two rows down steps down and faces down while doing it; after arriving in the hero's row it turns toward the hero; with two heroes in reach it faces the nearest (ties: own row first, then above);
  - a skeleton archer with no hero in its row but a hero above it in column 9 turns up and its arrow flies up the column; an enemy arrow flying down is caught by the Paladin's parry and a parried one flies back up the column;
  - a unit stepping onto a square a vertical shot is passing is hit (the shot-collision rule on the column axis);
  - the snapshot reports each unit's facing, and the holy wave leaves every carried enemy facing left.
- In Godot (F5): the gallery shows every side, down and up sheet; in a quick fight, walking up and down shows the back and front views, Shift turns in place, and enemies visibly turn and strike up and down.

**M6.7 – New enemies and boss fights** (added 2026-12-12; test-first)
- The six new enemy types and the slimeling (section 6.2) as registry entries with their own act steps, replacing the armored skeleton and bone hound placeholders; `enemyChances` and `maxAlive` in fights (6.3); boss choice by villain and the shared boss parts (6.4); the troll king, bone lich and Grave Admiral fights (6.7 to 6.9); `danger_tile`, rubble, the frost beam, the anchor and chain, the tide and explosions in the Combat scene; the second mixed test fight and the boss test in the main menu; the new sheets and effects in the gallery.
- Write each rule test before its code. Acceptance: rules tests that
  - armor takes 8 off a basic hit, never below 1, and takes nothing off holy lance or holy arrow damage;
  - a bone hound leaps over the hero in front only when the square behind is free, only once, and lands facing back;
  - a powder keg's blast hits heroes and enemies in its 3 by 3 and nothing outside it; killing it early still blows it up after 0.2 s; one blast sets off a keg next to it;
  - a wraith walks through a hero; while faded a cannonball and an Elf arrow fly through it and the holy arrow hits it; its hit drains 15 faith;
  - a bog slime's death makes 2 slimelings in the rows above and below (its own square at the top or bottom edge), and slimelings don't split;
  - a burrowed worm can't be hit or blocked, surfaces in front of the frontmost hero in its row after the warning, and then never moves;
  - `enemyChances` and `maxAlive` are respected over many seeded spawns;
  - each villain gets the boss fight in `campaign.villainBoss`, and an unlisted villain gets the crowned skeleton;
  - a telegraphed attack hits a hero who stays on a marked square and misses one who stepped off before it landed;
  - the lich takes no damage while a crystal lives, takes damage once all are broken, and regrows 2 crystals once at half HP;
  - the troll king's rubble blocks walking but not an arrow, and goes after 8 s; his phase 2 starts once at half HP and calls a club troll and a rock troll;
  - the anchor drags the hooked hero up to 3 squares, stops before an occupied square, cancels a charge, and does nothing when parried; the tide pushes every standing hero 1 square left and never off the grid.
- In Godot (F5): the gallery shows every new sheet; the second mixed test fight and each boss test play to a win or a loss, with the warnings visible before every boss attack.

**M7 – Multiplayer over local network**
- NetSession with offline and ENet transports, Lobby, Class Select with unique picks, synced voting, synced combat, prompts for each player's own hero, and disconnect handling.
- Built (2026-12-13): `INetTransport` with `LoopbackTransport` (tests) and `ENetTransport` (LAN), `NetHub`, `LobbySync`, `RunSync`, `CombatLink` and `CoopWiring` in `scripts/Net`, unit tested in `tests/Quest.Tests` (NetHubTests, LobbySyncTests, RunSyncTests, CombatLinkTests). Left: the four-window playtest below.
- Acceptance: four game windows on one PC can host and join, pick four different classes, vote with the timer, and finish a run; each player answers only their own prompts; closing a client mid-fight removes their hero (section 12); closing the host returns everyone to the menu.

**M8 – Steam**
- The Steam transport, lobbies, invites, Steam names (planned step by step in STEAM_PLAN.md). The transport is a new class implementing `INetTransport` (send a packet to a peer or to all, reliable or fast, poll, connected / disconnected / failed events), with the Steam lobby giving the host's id to join; nothing else in the game needs to change.
- Built (2026-12-13, see STEAM_PLAN.md): Steamworks.NET.AnyCPU; `SteamTransport` and `SteamLobbyFlow` in `scripts/Net/Steam`, tested on a fake Steam (the lobby, run and fight tests run over it too); `SteamService` autoload, Host on Steam, invites (Steam's window and an in-game friends list), `+connect_lobby`, Steam names. Left: the two-PC playtest below.
- Acceptance: two PCs on different networks, on different Steam accounts, can host, invite, join and finish a run using app id 480; solo still works with Steam closed.

**M9 – HUD, polish and settings**
- Everything in section 11, placeholder effects and sounds, screen shake, settings and remapping, the tuning reload key.
- Acceptance: a new player can tell from the screen alone what each of their abilities does and when it's ready, whether the Pirate is loaded, and what everyone is voting for.

**M10 – Test pass**
- A written checklist played in solo and with 4 players: every ability, every effect type, both prompts, each enemy, a disconnect on each screen, one run won and one lost.
- Acceptance: the checklist passes, and any failure is listed with steps to reproduce.

## 17. Guesses and decisions

Items marked confirmed or decided are settled. The rest are still guesses to confirm with the designer.

1. **Fight 1 and the boss fight (confirmed 2026-12-12):** fight 1 is 3 waves (8, 12, 16) with no archers; the boss fight is 2 waves (6, 10) with the boss arriving in wave 1.
2. **The boss (confirmed 2026-12-12):** 600 HP, 20 damage, speed 0.5, calls 2 skeletons every 10 s, drawn as the crowned purple skeleton at 2x, named after the run's villain.
3. **Party size (confirmed 2026-12-12):** waves shrink for fewer heroes (5/8 size with one hero, 3/4 with two, 7/8 with three, full size with four).
4. **Story enemy changes:** `spawn` adds to wave 1, and `remove` takes spawns out of wave 1.
5. **Fight-start flags:** ambush spawns enemies on column 7; headstart delays wave 1 by 2 s; shield gives every hero 30 HP for 6 s; slow halves enemy speed for 5 s.
6. **Bot companions (decided 2026-12-12): none.** Solo is one hero alone; empty classes stay empty and only players vote (section 10).
7. **Downed heroes after a fight (confirmed 2026-12-12)** get up with 20 HP.
8. **Ties:** if the host voted for neither tied choice it's a seeded coin flip; if nobody voted, a seeded random choice wins.
9. **Outvoted outcomes** are shown to everyone, not just the players who were outvoted.
10. **Melee:** the Paladin's lance and the Cleric's censer hit every enemy in the square in front.
11. **Parried arrows** fly back down the row and hit the first enemy, not the archer who shot them.
12. **The spearman's shield** blocks hits from every side, and his spear reaches 2 squares.
13. **Armored skeleton and bone hound** stood in as tinted skeletons until they were designed; replaced by guess 33 (2026-12-12).
14. **Prompts online:** each player's own game runs their prompt and reports pass or fail; no answer in time counts as a fail.
15. **Disconnects (decided 2026-12-12):** a leaving player's hero is removed, with no bot taking over; the host leaving ends the run.
16. **Controller buttons:** left stick or d-pad, A basic, X skill, Y ult.
17. **Pirate reload:** there's no reload frame; it's shown with a bar on the idle frame.
18. **Cleric rework (confirmed 2026-12-12):** the skill is a holy arrow charged up to 5 s, weak unless charged; it does little damage and fills a faith meter for each enemy it hits; the ult has no cooldown and empties the meter to heal, more for a fuller meter. Also confirmed: the arrow doesn't heal heroes it passes; the ult keeps its 8-arrow prompt and its revive; a missed prompt still empties the meter; the meter shows on her HUD.
19. **Cleric numbers and details (guesses):** damage 1 to 20 and faith 3 to 25 per enemy hit, doubling each second of charge; meter 0 to 100, empty at the start of each fight; the ult needs at least 10 faith and heals up to 80 (a revive uses the same amount as HP); with nobody in front the ult fails and keeps the meter; the arrow flies 8 squares a second and hits every enemy ahead in her row; 4 s skill cooldown from release; she can't move or act while charging, and holding past 5 s just keeps the full charge; going down cancels a charge with no cooldown; STR scales the arrow's damage as usual; she is busy for 0.3 s after firing.
20. **Paladin rework (asked by the designer 2026-12-12; details are guesses from the combat demo):** holy lance 22 damage to every enemy 1 to 3 squares ahead, passing through heroes, 7 s cooldown; holy wave at 14 squares a second, no damage, heroes stay put, carried enemies drop their queued parry attack and wait 0.4 s, projectiles in the air keep flying, 25 s cooldown.
21. **Rock troll (guess):** 140 HP, a 20 damage rock every 4 s after a 0.8 s wind-up, rocks at 5 squares a second, parryable; holds the back column like the archer.
22. **Club troll (guess):** 200 HP, 30 damage, speed 0.35, reach 1, no knockback.
23. **Ice wizard (guess):** 45 HP, 5 damage poke, speed 0.8, holds at column 5; heroes in his row move and recharge at ×0.6 (not the reload); doesn't stack.
24. **Necromancer (guess):** 60 HP, no attack, never moves from column 9; other enemies in his row deal ×1.5 damage and act ×1.3 faster, including projectiles; doesn't stack.
25. **Where the new enemies appear (guess):** not in fight 1, fight 2 or the boss fight until the designer sets how often; the mixed test fight is a main menu option next to the quick fight.
26. **Dropped with 6.6.** **Turning (guess):** pressing toward a square you can't enter turns you; holding Turn (Shift, controller left shoulder) plus a direction turns in place; turning waits on the move delay (0.15 s); a hero who can't move can't turn.
27. **Dropped with 6.6.** **Holy wave and facing (guess):** the holy wave still always sweeps left to right whatever way the Paladin faces, and every enemy it carries lands facing left.
28. **Dropped with 6.6.** **Elf volley facing up or down (guess):** one arrow in every column (10 arrows) instead of every row (6).
29. **Dropped with 6.6.** **Enemies turning (guess):** an enemy turning to face a hero in reach, or turning along its row, uses up its step, so the hit comes a step later; with two heroes in reach it faces the nearest, preferring its own row, then the one above.
30. **Dropped with 6.6.** **Enemies changing row (guess):** they face up or down while stepping between rows, then turn toward the hero once in that row (one more step). With nobody standing, a vertical-facing enemy turns left and wanders as before.
31. **Dropped with 6.6.** **Ranged enemies shoot along column 9 (guess):** an archer or rock troll with no hero in its row but one in column 9 above or below turns and shoots up or down the column.
32. **Dropped with 6.6.** **Unchanged by facing (guess):** the ice wizard's slow and the necromancer's buff still cover a row, the necromancer never turns, and the Paladin parries attacks from every side.
33. **New enemy types (guess, M6.7):** armored skeleton 90 HP with 8 armor (holy ignores it); bone hound 25 HP, speed 2, one leap per life; powder keg 20 HP, 1.5 s fuse, 35 damage in a 3 by 3 to heroes and enemies, not parryable; wraith 35 HP, solid 2.5 s and faded 2 s, drains 15 faith; bog slime 80 HP splitting into 2 slimelings of 20 HP; grave worm 70 HP, 0.8 s warning, 15 burst then a 12 bite every 1.5 s, never moves once up.
34. **Where the new types appear (guess):** fight 1 gets 10% bone hounds and 8% armored skeletons; fight 2 adds kegs, wraiths, slimes and worms at 4 to 8% each, with at most 2 kegs and 2 worms alive; story events changed: the collapsed mine now sends a grave worm, the ghost ship 2 wraiths and a powder keg, the stuck cart trap a skeleton and a bog slime.
35. **Boss by villain (guess):** King Ossian the Hollow fights as the Mountain King (troll), Lady Marrow and Mother Ossuary as the bone lich, the Grave Admiral as himself; the Bone Abbot and the Rattling Bishop keep the crowned skeleton. A sixth villain made for the troll would need the villain-count test changed.
36. **Telegraphs (guess):** a marked square hits whoever stands on it when the attack lands; 1.2 to 1.5 s warnings; boss slams, boulders, frost lance, broadside and keg blasts can't be parried, but hammer swings and the anchor can.
37. **Mountain King (guess):** 900 HP, speed 0.3, 30 hammer; slam every 8 s (25 in the 3 by 3 in front); 2 boulders every 6 s (20 each) leaving rubble for 8 s; phase 2 at half HP calls a club troll and a rock troll, slams every 5 s and moves 1.5 times as fast.
38. **Bone lich (guess):** 700 HP, never walks; immune while any of 3 soul crystals (60 HP) lives; frost lance every 5 s on a hero's row (18 and ×0.6 for 3 s); 2 skeletons every 12 s; teleports every 6 s once the crystals are gone; 2 crystals regrow once at half HP.
39. **Grave Admiral (guess):** 800 HP, holds at column 8, 15 cutlass; anchor every 9 s at the hero furthest back (10 damage, pulls up to 3 squares, parryable, cancels a charge); broadside every 10 s on 2 columns from 0 to 5 (25), then faded for 2 s; phase 2 at half HP: a tide every 8 s pushes heroes 1 square left, and a keg or wraith every 7 s.
40. **Test menu (guess):** the second mixed test fight and a boss test that picks any of the three new boss fights are main menu options next to the quick fight.
41. **Time of day (asked by the designer 2026-12-12):** every story event has a fixed `timeOfDay`, day or night, and its scene is drawn that way; a fight takes the mood and time of day of the last story event before it. **Guesses:** a fight with no story event before it (and the quick test fights) is day with the `day` mood; which events are at night (15 of 49: the tavern, fog, cove, gravedigger, frozen lake, storm, ghost ship, singing graves, knight's grave, glowing orchard and the crypt-mood events); a `dusk` event by day keeps its evening light.
42. **Parry length (asked by the designer 2026-12-12):** the Paladin's parry needs 8 arrows. **Guess:** its timer is 4 s, half a second per arrow as before and the same as the Cleric's 8-arrow heal (`paladin.parryWindow`).
43. **Refused joins (guess, 2026-12-13):** a player turned away (the game is full, or the run has started) is told why and then disconnected by the host. ENet takes one more connection than the lobby has seats, so a fifth player hears "The game is full." instead of timing out.
44. **No coming back (guess):** a player who drops mid-run can't rejoin that run (it counts as joining once the run has started); they can join the next one from the lobby.
45. **Player names (guess):** players show their Steam name (cut to 20 letters, " (2)" added to a repeat); without one, joiners are "Player 2" to "Player 4", taking the lowest number nobody in the lobby has.
46. **Tag generation (guess, 2026-12-16):** a run still picks all its events when it starts (the map hides unvisited stops), so choices that need a run tag are added then and stay hidden until the tag is earned; they take one of the 4 choice slots even while hidden.
47. **Weights (guess):** every event and most locations weigh 1; road and forest 1.5, catacombs 0.75. `fitBoost` 3, `locationRepeatCut` 0.25. Villain tags: Bone Abbot undead and holy, Lady Marrow undead and magic, Grave Admiral undead and sea, King Ossian troll, Rattling Bishop undead and cursed, Mother Ossuary undead and graves.
48. **Kinds and locations (guess):** which events are obstacles or discoveries and which locations each fits were chosen to match the existing text (the bridge needs high ground, the ferry a river crossing, the frozen lake the marsh, the tournament the castle ruins). The Mountain hermit counts as an obstacle because its four choices leave no room for "Leave it be".
49. **Event text (guess):** only five texts changed, to use a slot: the cursed coin, the skeleton herald, the watchtower, the lost pilgrims and the knight's grave now name the location's path. Everything else reads as before.
50. **Run tags (guess):** feeding the hungry wolves gives `wolf_friends`, recruiting the honest deserter (not its spy twin) gives `skeleton_scout`. Nothing on screen says a tag was earned.
51. **Slip through the cover (guess):** succeeds with chance 0.2 + 0.08 × the best AGI among its voters (an elf with 8 AGI has 84%); success gives a head start, failure an ambush.
52. **Running out (guess):** if a party could meet fewer events than a run has stops, used events come back and a warning is logged, as before.
53. **Shop stops (guess, 2026-12-20):** the designer asked for a shop after every boss battle; the run has one boss, at its end, so the shop follows fight 1 and fight 2 (`campaign.shape`). Move it by editing the shape.
54. **Gold (guess):** 100 gold per hero for winning fight 1, 150 for fight 2, nothing for the boss (the run ends); losing pays nothing.
55. **Prices (guess):** war hammer and grape shot cannon 100 each; sharper parry and heavier shot 60, 90 and 120 for their three levels; longer barrel 60 and 90. Swapping back to a weapon already owned is free.
56. **War hammer (guess):** 45 damage on the square in front, lands 0.4 s after the press, 2.2 s cooldown, holds him in place while it comes down; going down mid-swing cancels it. Parries with it block without hitting back.
57. **Sharper parry (guess):** +10 parry damage per level, also for parried shots flying back.
58. **Grape shot (guess):** "4 block square" read as 2 squares deep by 2 rows tall, starting at his row and going down (up on the bottom row); 22 damage to every enemy in it, +8 per heavier shot level; still loaded and reloaded like the cannon.
59. **Cannon range (guess):** the long cannon's ball now drops after 6 squares instead of flying to the edge, so the range upgrade means something; +2 squares per longer barrel level, 2 levels (10 squares covers the grid).
60. **Shop in co-op (guess):** players shop at the same time, each for their own hero; Done can't be taken back, and the run moves on when everyone is done. There's no timer.
