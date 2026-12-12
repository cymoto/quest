# Game plan: four-hero Steam co-op grid adventure (Godot 4, C#)

Version 1, 2026-12-12. Written for Claude Code working in JetBrains Rider.

This document describes the game to build, how to lay out the project, and the order to build it in. It deliberately contains no code. Where a rule says "assumption", the designer has not decided it yet; build it the way described, keep it easy to change (a tuning value or one isolated rule), and list it in the open questions at the end.

The designer is also prototyping the story screen and the combat grid as small browser demos. Expect a later version of this plan to refine those two sections, so keep story and combat rules data-driven and isolated.

---

## 1. The game in one paragraph

One to four players team up online through Steam. Each picks a different hero class: Paladin, Priest, Elf or Pirate. A run is a randomly generated campaign: the party reads a story screen, votes on what to do (choose-your-own-adventure style), and the choices lead into real-time fights on a grid that is 6 rows tall and 10 columns wide. Skeletons march across the grid from right to left at one cell per second. Each hero has a basic attack, a skill and an ultimate, each on its own cooldown timer. A run is 3 story stops, a fight, 3 story stops, a fight, 4 story stops, then a boss. Nothing carries over between runs.

## 2. Design pillars

1. **Co-op first.** Every class has a job the others can't do. Nobody may pick a class someone else already has.
2. **Readable real-time combat.** Everything lives on a 6 by 10 grid. Enemies step one cell per second, so players can read and plan, but still have to act fast.
3. **Choices matter, even the ones that lose.** Story choices are voted on, and losing choices still leave a mark (see section 7.3).
4. **Fresh every run.** Campaigns are generated from a seed; content lives in data files so the designer can add stories, enemies and fights without touching code.

## 3. Tech stack

- **Engine:** Godot 4, the .NET (C#) edition. Use the newest stable 4.x release that the chosen Steam library supports. Record the exact version in the project README when you set up.
- **Language:** C# for all game code. Use the .NET version that Godot's .NET edition targets.
- **IDE:** JetBrains Rider with the Godot support plugin, so scenes run and debug from Rider.
- **Steam:** use a Steamworks library that works with Godot 4 C#. Candidates, to check at setup time for maintenance and support of the chosen Godot version:
  - GodotSteam with its C# bindings (it also provides a ready-made Steam multiplayer peer for Godot's networking).
  - Steamworks.NET or Facepunch.Steamworks from NuGet, plus a small custom multiplayer peer that carries Godot's network traffic over Steam's networking sockets.
  Pick one, note why in the README, and keep it behind the session layer in section 5 so it can be swapped.
- **During development** use Steam's public test app id 480 (Spacewar) until the designer has a real app id. Put the app id in one config value.
- **Tests:** a C# test runner that works inside Godot (for example GdUnit4) for rules tests: cooldowns, targeting, damage, vote resolution and campaign generation.
- **No other third-party gameplay frameworks.** Keep dependencies small.

## 4. Project layout

Suggested folders under the Godot project root:

- **assets/** – everything from this zip's assets folder, kept in the same structure (sprites/heroes, sprites/enemies, sprites/effects). Later: audio, fonts, ui.
- **data/** – designer-editable content and numbers: class definitions, enemy definitions, the tuning table, story events, fight templates, campaign shape. Use Godot resource files (.tres) or JSON; pick one format and use it everywhere. Everything in section 13 (tuning) should be read from here, never hard-coded.
- **scenes/** – one scene per screen: Boot, MainMenu, Lobby, ClassSelect, Story, Combat, RunResult. Plus reusable scenes: GridBoard, HeroUnit, EnemyUnit, Projectile, HudPartyFrame, AbilityButton.
- **scripts/** – grouped by area: Core (game state, run state, random numbers), Net (session layer, messages), Campaign (generator), Story (events, voting, effects), Combat (grid, units, abilities, enemies, waves), UI.
- **tests/** – rules tests.

Autoloads (global singletons), suggested:

- **GameSession** – who is in the game, which class each player has, whether this machine is host.
- **NetSession** – the networking layer from section 5.
- **RunState** – the current campaign: seed, node list, position, party HP, active story effects.
- **Tuning** – loads the tuning data once and exposes the numbers.

Keep game rules (what happens) separate from presentation (how it looks). Rules run on the host; every machine runs presentation.

## 5. Networking

### 5.1 Model

- **Host-authoritative.** The host's machine runs all game rules: movement, abilities, enemies, damage, story votes and campaign generation. Other players send requests ("move up", "use skill", "vote for choice 2") and the host decides.
- Use Godot's high-level multiplayer (multiplayer peers and remote procedure calls) on top of a swappable transport:
  - **Offline transport** for solo play, so solo uses the same code path with the host as the only player.
  - **Local (ENet) transport** for development, so two or more game windows on one PC can join each other without Steam. Godot can launch several instances from the editor for this.
  - **Steam transport** for real play: Steam lobbies plus Steam's networking (relay, so no port forwarding).
- All other code talks only to NetSession, never directly to a transport or to Steam.

### 5.2 What gets sent

- **Lobby and setup:** player list, class picks (with lock state), ready flags, run seed.
- **Story:** the current story node id, votes as they come in, the vote timer, the resolved outcome.
- **Combat, client to host:** input requests only (move direction, basic, skill, ult).
- **Combat, host to clients:** a state snapshot 15 to 20 times a second (unit positions as grid cells, HP, shields, cooldown timers, status effects like slow) plus reliable one-off events (ability used, projectile spawned, hit, unit downed, unit died, wave started, fight won or lost). Clients animate between snapshots.
- Use the run seed so the host and clients can generate the same campaign map, but always treat the host's decisions as final.

### 5.3 Steam lobby flow

1. Host chooses "Host game": creates a Steam lobby (friends-only by default, 4 players max).
2. Friends join through the Steam overlay invite or "Join game" on their Steam friends list (rich presence).
3. Everyone lands in Class Select (section 6.2).
4. The host starts the run when everyone has locked a class.
5. No joining after the run starts.

### 5.4 Disconnects

- **A client drops mid-run:** their hero is removed from the party for the rest of the run, and the others carry on. Show a message. (Assumption.)
- **The host drops:** the run ends for everyone, with a message, and everyone returns to the main menu. (Assumption; host migration is out of scope.)

## 6. Game flow

### 6.1 Screens

Boot → Main Menu (Play Solo, Host Game, Join via Steam, Settings, Quit) → Lobby → Class Select → the campaign loop (Story or Combat, depending on the node) → Run Result (victory or defeat summary) → back to Lobby with the same group, ready for a new run.

### 6.2 Class Select

- Four class cards: Paladin, Priest, Elf, Pirate, each showing the idle sprite, a one-line role and its three abilities.
- A class taken by another player is greyed out with that player's name on it. Two players can never hold the same class; if two click at the same time, the host's order of arrival wins.
- Players can change their pick until they press Lock.
- In solo play the player picks any one class. (Assumption: solo is a single hero, with fights scaled down as in section 13.)

### 6.3 Campaign loop

The run is a fixed shape of 13 nodes:

Story, Story, Story, **Fight 1**, Story, Story, Story, **Fight 2**, Story, Story, Story, Story, **Boss**.

- Party HP carries from node to node within a run. (Assumption.)
- After a fight, heroes who were downed get back up with a share of their HP (see the tuning table). (Assumption.)
- If every hero is down at once, the run is lost.
- Beating the boss wins the run.
- Nothing carries over to the next run.

## 7. Story screen

### 7.1 Layout

- A large text panel with the event's title and story text, revealed with a quick typewriter effect that any player can skip for themselves.
- Two to four choice buttons under the text.
- A party strip showing each hero's portrait, HP and their current vote.
- A visible vote timer.
- A small map strip showing the 13 nodes and where the party is.

### 7.2 Voting

- Every player votes for one choice. Players can change their vote until the timer ends or everyone has voted.
- The choice with the most votes wins. **On a tie, the host's vote wins.** If the host voted for a choice that isn't in the tie, the tie goes to the tied choice that got its first vote earliest. (Assumption for that rare case.)
- A player who doesn't vote before the timer ends doesn't count.
- In solo play the player's pick wins at once, with no timer.
- After the vote, show the outcome text, what changed (for example "+20 HP to everyone", "Next fight: 2 extra skeletons"), and a Continue button the host presses (or an automatic continue after a few seconds).

### 7.3 Losing choices still count (suggested rule; the designer can change it)

The designer wants dissenting votes to affect the outcome. Suggested rule:

- Every choice in the story data has a **main effect** (what happens if it wins) and a smaller **echo effect**.
- The winning choice's main effect applies.
- Every losing choice that got at least one vote also applies its echo effect, once per player who voted for it.
- If everyone votes the same way, the party gets a small **United** bonus instead (suggestion: everyone heals 5% of max HP).

Example: "The bridge is rotten. 1) Cross carefully. 2) Look for another way." Choice 1 wins 3 to 1. Main effect of choice 1: the party crosses, each hero loses 10 HP. Choice 2's echo: "you spotted a side path while you argued", so the next fight starts with one fewer skeleton.

Keep this rule in one place (a vote resolver) so it can change after the browser demo.

### 7.4 Story data

Each story event is a data entry with:

| Field | Meaning |
|---|---|
| id | Unique name |
| stage | early, middle, late, or any (which part of the run it can appear in) |
| title | Short heading |
| text | The story text, a few sentences |
| choices | 2 to 4 choices, each with: label, outcome text, main effects, echo effects, and optional requirements |
| tags | Free labels for later filtering (for example: crypt, sea, merchant) |

**Effect types** (each a small, separate rule so more can be added later):

- Heal the party (flat or percent), or one random hero.
- Damage the party (flat or percent), never below 1 HP.
- Change the next fight: add or remove skeletons, start enemies further left or right, or give enemies more or less HP.
- Buff the party for the next fight: more damage, shorter cooldowns, or a starting shield.
- Requirement: a choice only shows if the party includes a given class (for example "Pirate: blast the door open"). This makes class picks matter in story.
- Flavour only: no mechanical effect.

**Starter content:** write at least 24 events (8 per stage) in a single theme, using skeletons as the threat. Suggested theme: a cursed island of the drowned king, which fits a pirate and a skeleton army. (Assumption: the designer can replace the theme.) Also write an intro text for the start of a run and a victory and a defeat ending.

## 8. Combat

### 8.1 The grid

- 6 rows by 10 columns. Column 0 is the left edge, column 9 the right edge.
- One unit per cell: a cell holds either one hero or one living enemy. (Assumption.)
- Heroes start in columns 0 to 1, in rows spread out by player order. Enemies enter at column 9.
- Draw the grid with faint tiles so cells are easy to read. Units sit on the bottom of their cell; draw units in lower rows in front of units in higher rows.

### 8.2 Hero movement

- Heroes move freely, one cell at a time, in all four directions, anywhere on the grid.
- Tap a direction to step one cell; hold to keep stepping (repeat rate in the tuning table).
- A hero can't step into a cell that holds another hero or a living enemy.
- Movement slides smoothly between cells over the step time, but the unit belongs to the new cell as soon as it starts moving.
- **Facing (assumption):** a hero faces the way they last moved left or right, starting facing right. Melee hits and projectiles go the way the hero faces. The sprites face right; flip them to face left. The designer may switch this to "always face right" after the demo, so keep facing behind one rule.

### 8.3 Enemy movement and behaviour

- Enemies move one cell per second, right to left, along their row.
- If the next cell holds a hero, the enemy stops and attacks that hero on its attack timer.
- If the next cell holds another enemy, it waits.
- When an enemy reaches the left edge it **turns around and walks back to the right**. (Assumption: at the right edge it turns around again, so it patrols until killed.)
- Enemy behaviour must be **extensible per enemy type**, because the designer will code custom behaviours for different enemies. Build it like this:
  - An **enemy definition** in data: id, sprite sheet, HP, move interval, attack damage, attack interval, size, which behaviour to use, plus any behaviour-specific numbers.
  - A **behaviour** is a separate C# class chosen by name in the definition. It receives hooks from the combat system: spawned, each step tick (decide to move, wait or turn), blocked by a hero, reached an edge, took damage, died, and an optional free-form update. The base behaviour does the default rules above; a custom behaviour overrides only what it needs.
  - The combat system never checks for a specific enemy type by name. Adding an enemy means adding a definition and, if needed, a behaviour class.
- Downed heroes do not block enemies; enemies walk past them. While an enemy stands on a downed hero's cell, that hero can't be revived (Blessing counts as having no target and doesn't start its cooldown). (Assumption.)

### 8.4 Combat start, waves and end

- A fight is built from a **fight template** in data: a list of waves, each with a delay, a number of enemies, which enemy type, and which rows (random or listed).
- A new wave starts when its delay has passed or the previous wave is cleared, whichever is first.
- The fight is won when every enemy of every wave is dead. The fight is lost when every hero is down at the same time.
- Show a short countdown (3, 2, 1) before the first wave, so players can move into position.
- Fight sizes scale with player count (see the tuning table).

### 8.5 Abilities: shared rules

- Every hero has three abilities: **Basic**, **Skill** and **Ult**. Each has its own cooldown timer that starts when the ability is used.
- An ability can't be used while it is cooling down. The HUD shows each cooldown as a ring or bar with the seconds left.
- **Inputs (assumption):** keyboard: move with WASD or arrows, Basic J, Skill K, Ult L. Controller: move with the d-pad or left stick, Basic A, Skill X, Ult Y. Holding Basic repeats it as soon as it's ready. All inputs are remappable in Settings.
- "The cell in front" means the cell next to the hero in the direction they face.
- "Travels along the row" means a projectile moves from the hero toward the grid edge in the facing direction, in the hero's row.
- No friendly fire.
- Damage is applied to shields first, then HP. A unit at 0 HP is down (hero) or dead (enemy).
- An ability that has no valid target (for example a heal with nobody in front) does nothing and **does not start its cooldown**, and the HUD shows a short "no target" cue. (Assumption.)

### 8.6 The four classes

All numbers are placeholders; see section 13.

**Paladin** (tank). Sheet: paladin.
- **Basic – Lance thrust:** hits the enemy in the cell in front. Plays the windup then thrust frames.
- **Skill – Holy Shield:** puts a shield on the Paladin that absorbs damage for a few seconds. Shows the shield pose and the glowing half-ellipse effect described in the paladin sheet notes.
- **Ult – Aegis:** puts a shield around every party member who isn't down, wherever they are on the grid.

**Priest** (support). Sheet: priest. (The art files call her the cleric.)
- **Basic – Censer swing:** hits the enemy in the cell in front. Plays the swing frame with a trail of smoke along the arc.
- **Skill – Drain:** slows every enemy in the row she faces, ahead of her, for a few seconds. Slowed enemies move and attack more slowly. While it lasts, small golden particles drift from each slowed enemy back into her censer. Use the censer smoke anchor in the priest sheet notes as the particles' destination.
- **Ult – Blessing:** heals the hero in the cell in front of her by a large amount. **If that hero is down, Blessing revives them** with the same amount of HP. This is the only way to revive a hero during a fight.

**Elf** (ranged damage). Sheet: elf.
- **Basic – Arrow:** an arrow travels along her row and hits the first enemy in its path. Release it from the arrow anchor in the elf sheet notes, partway into the draw animation.
- **Skill – Piercing Arrow:** an arrow travels along her row and hits every enemy in its path (it doesn't stop at the first).
- **Ult – Volley:** fires one arrow in every row at once, from her column, in the direction she faces. Each arrow hits the first enemy in its row. (Assumption: the volley arrows don't pierce.)

**Pirate** (area damage). Sheet: pirate. (The art files call him the bruiser.)
- **Basic – Cannonball:** a cannonball travels along his row and hits the first enemy in its path. Fire from the muzzle anchor with sparks and smoke.
- **Skill – Broadside:** fires three cannonballs. (Assumption: three in quick succession down his own row, each hitting the first enemy in its path. Alternative the designer may prefer: one each into his row and the rows directly above and below.)
- **Ult – Fire Breath of the Cannon:** fire covers every cell of the row in front of him, from the cell in front to the grid edge, for 2 seconds. Enemies in those cells take damage several times a second. **He is stuck in place for those 2 seconds** and can't move. (Assumption: he also can't use his other abilities while it lasts.) No fire sprite exists yet; use a placeholder made of orange and yellow pixel flames.

### 8.7 Downed heroes

- A hero at 0 HP is down: they lie in their cell (fade the sprite and lay it down, or show a simple downed marker until art exists), can't act, and can't be targeted or hit.
- The only way back up during a fight is the Priest's Blessing, cast on the downed hero's cell from the cell next to it. Otherwise they stay down until the fight ends. If the Priest herself is down, nobody can be revived in that fight.
- After the fight, downed heroes come back with the post-fight HP share from the tuning table.

### 8.8 The boss

- The boss fight uses the **Bone King**: the crowned purple skeleton sheet drawn at 2x size, as a placeholder until real boss art exists.
- **Suggested behaviour** (a custom enemy behaviour, which proves the extensibility in 8.3): moves more slowly than a skeleton, has much more HP and a harder hit, and calls in two skeletons at the right edge every so often. Placeholder numbers are in the tuning table.
- At 2x size it still occupies one cell for the rules. (Assumption; a larger footprint can come later.)

## 9. HUD and screens

- **Combat HUD:** one party frame per hero (portrait, name, class, HP bar, shield bar, down marker); three ability icons for the local player with cooldown rings and the key or button to press; a wave counter; enemy HP bars above enemies only when damaged; floating damage and heal numbers.
- **Story HUD:** see 7.1.
- **Lobby and Class Select:** player list with Steam names, class cards, lock and ready states, Start button for the host only.
- **Run Result:** victory or defeat, the path taken through the campaign, and per-hero totals (damage, healing, times downed).
- **Settings:** volume, fullscreen, input remapping, screen shake on or off.
- Use a pixel font that matches the art.

## 10. Art and presentation

### 10.1 What is in the zip

- **sprites/heroes:** paladin, priest, elf and pirate sheets. Each is one horizontal row of 40 by 30 pixel frames, at 1x and at 3x, with a JSON file describing frame order, suggested animations and timings, anchor points (lance tip, censer smoke, arrow release, cannon muzzle), effect notes and the palette. Heroes face right.
- **sprites/enemies:** skeleton and skeleton boss sheets, same format, facing left (they walk right to left). Frames: two walk frames, attack windup, attack strike, dead.
- **sprites/effects:** arrow, cannonball, and a 4-frame smoke puff, with a JSON file.
- **sprites/all_sprites_preview.png:** every frame at 4x with labels, for a quick look.

### 10.2 How to use them

- Use the **1x sheets** in game and scale the whole game up by a whole number, so pixels stay sharp. Set the default texture filter to Nearest.
- Suggested base resolution: 480 by 270, scaled up 4x to 1920 by 1080, with integer scaling and black bars on other screen shapes.
- Suggested cell size: 40 by 32 pixels at 1x, so the grid is 400 by 192 pixels, leaving room for the HUD.
- Build animations from the sheets by slicing frames left to right using the JSON. Put each sprite's origin at its feet anchor and place that point on the cell's floor.
- Anchors in the JSON are in 1x pixels from the frame's top-left; flip their x when a sprite is flipped.
- The 3x sheets are for portraits, class cards and menus.

### 10.3 Missing art (use simple placeholders, clearly named so they are easy to swap)

Grid tiles and backgrounds, the Pirate's fire ult, the Priest's golden drain particles (simple glowing pixels are fine), Holy Shield and Aegis glow (drawn in code from the paladin notes), downed poses, portraits (crop from the 3x sheets), UI frames and icons, and sound effects and music.

## 11. Campaign generation

- The host picks a random seed when the run starts and shares it.
- The run shape is the fixed 13-node list from 6.3, kept in data so it can change.
- For each story node, draw an event from the pool whose stage fits (nodes 1 to 3 early, 5 to 7 middle, 9 to 12 late), with no event repeated in a run.
- For each fight node, draw a fight template for that slot (fight 1, fight 2, boss), then apply any story effects that change it.
- Story effects that last "until the next fight" are stored in RunState and cleared when that fight ends.
- The same seed with the same choices must always give the same run. This makes bugs easy to reproduce: add a debug option to start a run with a typed-in seed.

## 12. Audio (placeholder level)

Short sounds for: lance thrust, censer swing, drain hum, bow release, cannon shot, fire roar, shield up, heal, hero down, skeleton step, bone hit, skeleton death, vote cast, vote resolved, wave start, victory, defeat. One looping track for story and one for combat. Placeholders or silence are fine for version 1; wire every sound through one audio service so they can be dropped in later.

## 13. Tuning table (all placeholders)

These are starting values only. Load every number from the data folder so the designer can change them without code.

**General**

| Setting | Value |
|---|---|
| Hero step time (one cell) | 0.18 s |
| Enemy step interval (skeleton) | 1.0 s per cell |
| Story vote timer | 20 s |
| Post-fight HP for heroes who were downed | 30% of max HP |
| United bonus (unanimous vote) | heal 5% of max HP |
| Combat countdown | 3 s |
| Network snapshot rate | 20 per second |

**Heroes**

| Hero | Max HP | Basic | Skill | Ult |
|---|---|---|---|---|
| Paladin | 160 | 18 damage, 1.0 s cooldown | Holy Shield: absorbs 60 for 4 s, 10 s cooldown | Aegis: shields every hero for 40 for 5 s, 45 s cooldown |
| Priest | 100 | 12 damage, 1.2 s cooldown | Drain: enemies ahead in her row move and attack 50% slower for 4 s, 9 s cooldown | Blessing: heals 60% of the target's max HP, or revives a downed target with 60%, 40 s cooldown |
| Elf | 90 | 12 damage, 0.9 s cooldown, arrow speed 8 cells/s | Piercing Arrow: 20 damage to each enemy in its path, 8 s cooldown | Volley: 25 damage, one arrow per row, 40 s cooldown |
| Pirate | 120 | 24 damage, 1.6 s cooldown, ball speed 6 cells/s | Broadside: 3 balls of 20 damage, 0.15 s apart, 10 s cooldown | Fire: 10 damage every 0.25 s for 2 s (80 per enemy), 45 s cooldown, rooted 2 s |

**Enemies**

| Enemy | HP | Step interval | Attack | Attack interval | Notes |
|---|---|---|---|---|---|
| Skeleton | 40 | 1.0 s | 10 | 1.0 s | Default behaviour |
| Bone King (boss) | 600 | 1.5 s | 25 | 1.5 s | Calls in 2 skeletons every 10 s |

**Fights**

| Fight | Waves | Skeletons per wave | Wave delay |
|---|---|---|---|
| Fight 1 | 3 | 2, 3, 3 | 8 s |
| Fight 2 | 4 | 3, 3, 4, 4 | 8 s |
| Boss | Boss, then adds | Bone King plus 2 skeletons at the start | Adds every 10 s |

**Player count scaling:** enemy HP is multiplied by 0.7 for 1 player, 1.0 for 2, 1.3 for 3 and 1.6 for 4. Each wave has one fewer skeleton with 1 player and one more with 4 players (never fewer than 1).

## 14. Milestones (build in this order)

Each milestone ends with a playable build and its acceptance checks passing. Don't start the next one until the current one's checks pass.

**M0 – Project setup**
- Godot .NET project with the folders and autoloads from section 4, opening and running from Rider.
- Pixel-art project settings from 10.2, an input map from 8.5, assets imported.
- Acceptance: the project builds with no warnings about missing files; a test scene shows all six sprite sheets animating at the right scale with crisp pixels; the test runner runs one passing test.

**M1 – Grid and one hero, offline**
- Combat scene with the 6 by 10 grid, one hero that moves freely with the step rules, facing, and blocked cells.
- Acceptance: the hero can reach every cell; can't leave the grid; the sprite flips when changing direction; the hero sits on the cell floor in every row.

**M2 – Skeletons and the enemy system**
- Enemy definitions, the behaviour hooks from 8.3, the default skeleton behaviour, waves from fight templates, win and lose.
- Acceptance: skeletons enter at column 9 and step one cell per second; stop and attack a hero in front; turn around at the left edge and walk back; a test behaviour that, for example, only moves every other step works by adding a definition and a behaviour class, with no change to the combat system; clearing all waves shows "Victory" and losing all heroes shows "Defeat".

**M3 – All four classes**
- All twelve abilities with cooldowns, shields, slow, healing, revive, projectiles, fire and the down state. A debug key to swap class.
- Acceptance: each ability matches section 8.6 (rules tests for targeting: melee hits only the cell in front; basic arrows and cannonballs stop at the first enemy; the piercing arrow hits all enemies in its path; the volley fires in all six rows; fire damages every enemy in the row ahead for 2 s and the Pirate can't move during it; Drain slows only enemies ahead in her row; Blessing heals a hero who is up and revives a downed hero in front of her, and with nobody in front it doesn't start its cooldown); cooldown rings show the right time left.

**M4 – Story and campaign, solo**
- Story screen, the story data format, effects, the vote resolver (with solo instant pick), the 13-node campaign generator, the starter content, the boss, Run Result.
- Acceptance: a full solo run is playable from Main Menu to Victory or Defeat; the same seed and choices give the same run; rules tests for the vote resolver cover a clear win, a tie broken by the host, losing-choice echo effects and the United bonus; class-requirement choices only show when that class is in the party.

**M5 – Multiplayer over local network**
- The session layer with offline and ENet transports, Lobby, Class Select with unique picks, synced story voting and synced combat.
- Acceptance: four game windows on one PC can host and join, pick four different classes (a taken class can't be picked), vote, and finish a run together; a client's inputs feel responsive; closing a client mid-fight removes their hero and the others carry on; closing the host returns everyone to the menu.

**M6 – Steam**
- The Steam transport, Steam lobbies, invites, rich presence join, Steam names in the UI.
- Acceptance: two PCs on different networks, signed in to different Steam accounts, can host, invite, join and finish a run with app id 480; solo still works with Steam closed or offline.

**M7 – HUD, polish and settings**
- Everything in section 9, placeholder effects and sounds from 10.3 and 12, screen shake, settings menu and input remapping.
- Acceptance: a new player can tell from the screen alone what each of their abilities does, when it is ready and what their teammates are voting for.

**M8 – Test pass**
- A written checklist run in solo and with 4 players: every ability, every story effect type, a disconnect in each screen, a full run won and one lost.
- Acceptance: the checklist passes and any failures are listed with steps to reproduce.

## 15. Out of scope for now

Progression or unlocks between runs, more enemy types than skeletons, more classes, host migration, joining a run in progress, local split-screen, mobile, and controller-only menus beyond what Godot gives for free.

## 16. Open questions for the designer

1. Facing: should heroes turn to face the way they last moved (current plan), or always face right?
3. Enemies at the right edge after turning around: turn again and patrol (current plan), or leave the grid?
4. Pirate's skill: three cannonballs down his own row (current plan), or one in each of his row and the rows above and below?
5. Elf's ult: should the volley arrows pierce?
6. Can a hero and an enemy share a cell? (Current plan: no.)
7. Does party HP carry between nodes in a run, and how much HP do downed heroes come back with after a fight? (Current plan: yes, 30%.)
8. Abilities with no target: should they still go on cooldown? (Current plan: no.)
9. Is the suggested "echo effect" rule for losing votes what you had in mind?
10. Story theme: is the cursed island of the drowned king a good default?
11. Solo: one hero with scaled-down fights (current plan), or should a solo player control more than one hero?
12. Revive: if a skeleton is standing on a downed hero's cell, should Blessing wait (current plan) or push the skeleton back a cell?
