# Quest

A co-op grid adventure for one to four players, made in Godot 4 with C#.

Each player picks a different hero: **Paladin**, **Cleric**, **Elf** or **Pirate**. Together you travel through a
randomly generated campaign of 15 stops: story events where everyone votes on what to do, two fights each
followed by a weapon shop, and a boss. Nothing carries over between runs.

## The game

### Heroes

Every hero has four stats: **STR** (damage), **DEF** (damage taken), **AGI** (faster cooldowns) and **FAI**
(max HP). Each has a basic attack, a skill and an ult on cooldowns.

| Hero | Basic | Skill | Ult |
|---|---|---|---|
| Paladin | Lance: hits the square in front | Holy lance: hits every enemy 1 to 3 squares ahead | Holy wave: sweeps every enemy to the far right of the grid |
| Cleric | Censer: hits the square in front | Holy arrow: charge up to 5 s, fills her faith meter for each enemy hit | No cooldown: empties the faith meter to heal (or revive) the hero in front, after an 8-arrow prompt |
| Elf | Arrow down her row | Pierce: hits every enemy ahead | Volley: one arrow in every row |
| Pirate | Cannonball (only when loaded) | Reload (stands still) | Fire on the whole row ahead |

The Paladin **parries**: when an attack is about to hit him, eight arrows appear above his head. Enter them
before the timer runs out and he takes no damage and hits back.

### The weapon shop

After fight 1 and fight 2 the party stops at a weapon shop. Every hero earns gold for each fight won. The Paladin
can swap his lance and shield for a war hammer (a slow, huge overhead smash; parries still block but no longer
hit back) or upgrade the lance's parry damage. The Pirate can convert his cannon to a grape shot cannon (it blasts
every enemy in the 2 by 2 block in front of him) and upgrade its damage, or give his long cannon a longer range.
Weapons are bought once and swapped for free after that. The Cleric and the Elf have nothing to buy yet.

### Combat

Fights are real-time on a grid 6 rows tall and 10 columns wide. Waves of skeletons, shielded spearmen and
skeleton archers come in from the right edge, joined by rock trolls, club trolls, ice wizards (they slow heroes in
their row) and necromancers (they strengthen other enemies in their row) when story events or test fights send them.
Fights also roll in armored skeletons, bone hounds that leap, powder kegs that blow up their 3 by 3 square,
wraiths that fade out, bog slimes that split into slimelings and grave worms that burrow under the grid
(`enemyChances` and `maxAlive` per fight in tuning.json). Enemies step about one square a second. Clear every wave to win;
if every hero is down, the run is over.

The boss depends on the run's villain (`campaign.villainBoss`): the Mountain King (a troll king who slams the
3 by 3 in front of him and drops boulders that leave rubble), the bone lich (shielded by soul crystals, then a
frost lance down a row) or the Grave Admiral (an anchor that drags a hero to him, a broadside on marked columns,
then a tide). Their big attacks are warned by blinking red squares; step off them in time.

### Story mode

Between fights, story events give the party up to four choices. Everyone votes at the same time and the most
votes wins (ties go to the host). Losing choices that got votes can still have their own effects, such as stat
boosts for the players who voted that way. Some outcomes only happen when enough of the party agrees, and
those thresholds are hidden. Each run picks its events at random by tags and weights and places each one in a
location that fits it (a road, forest, river, graveyard...), which can add shared choices like "Leave it be" or
"Slip through the reeds". Events can change stats and HP, add or remove enemies in the next fight, start
the next fight with an ambush or a shield, and make the boss stronger or weaker.

### Co-op

One player hosts and the others join (through Steam, or over the local network while developing). The host's
machine runs the rules for everyone; the others send their inputs and votes. In solo, one hero fights alone
and the waves are smaller.

## Running it

You need:

- **Godot 4.8, .NET edition** (the "Godot Engine - .NET" download, not the standard one).
- **.NET 10 SDK** (`dotnet --version` should print 10.x). The project targets `net10.0`.
- Optional: JetBrains Rider or VS Code for editing C#.

Then:

1. Open Godot, choose **Import**, and pick `project.godot` in this folder.
2. Press **Build** (top right) once, or let Godot build when you run.
3. Press **F5** to run. The main menu opens.
4. **Play solo** starts a full run on your own: lobby (set a seed to replay a run), pick a hero, then the
   campaign of story events, two fights and the boss, ending on the Run End screen with every vote listed.
   **Host game** and **Join game** (with the host's address) play over the local network (see
   "Two players on one machine" below). Steam comes later (see Status).
5. **Mixed test fight** sends one wave with every kind of enemy, to try the new ones quickly.
   **New enemies test** sends the M6.7 enemies (armored skeletons, hounds, kegs, wraiths, a bog slime, a worm).
   **Boss: King / Lich / Admiral** jumps straight into that boss's fight with all four heroes.
6. Menus work with the mouse or the keyboard: **WASD** or the arrow keys move, **J**, Enter or Space picks,
   **K** or Esc goes back.
7. To try combat straight away, choose **Quick fight**. It skips the lobby and story and drops all four heroes
   onto the grid against a test wave (`fights.test` in `data/tuning.json`). You play the Paladin; press **F2**
   to take over the next hero. The others stand still, since there are no bots.

From the command line you can check the code builds and the rules tests pass:

```sh
dotnet build                      # builds the game's C# code
dotnet test tests/Quest.Tests     # runs the rules tests (no Godot needed)
```

### Debug keys

| Key | What it does |
|---|---|
| F1 | Show the debug log |
| F2 | Combat: play the next hero (or restart as the next class when alone) |
| F3 | Reload `data/tuning.json` while the game runs |
| F4 | Combat: heroes can't die |
| F6 | Combat: add the other classes as idle heroes, to test heals, revives and shields |
| F7 | Combat: win the fight now (skip ahead through a run) |

To check every screen connects, run a whole solo run by itself with no window:
`godot --headless --path . -- --smoke-run` (prints `SMOKE OK` at the Run End screen; see `SmokeRun.cs`).
`-- --fight mixedTest` (or any fight in tuning.json) jumps straight into a quick fight; add
`--scenery forest/night` (any mood: day, dusk, night, forest, crypt; time: day or night) to pick its background.
`-- --screenshot shot.png --screenshot-after 5` saves what's on screen after 5 seconds and quits (needs a window,
not `--headless`); combine it with `--fight` or a scene path to check the look.
`--press "debug_switch_hero@0.5,skill@4+3"` presses input actions at set times first (here: switch to the
Cleric, then hold her skill from 4 s for 3 s), to catch a charge, a shot or a hit in the picture.
The same driver can test local-network play: `-- --smoke-host 2` in one terminal and `-- --smoke-join` in another.

### Two players on one machine

1. In the Godot editor open **Debug > Customize Run Instances...**, tick **Enable Multiple Instances** and set
   the count to 2 (up to 4).
2. Press **F5**: two game windows open.
3. In one window press **Host game**; in the other press **Join game** with `127.0.0.1` in the address box. The
   second window opens the lobby as Player 2.
4. Each window picks a different class and locks in; the host starts the run. Vote in both windows, and in a
   fight each window plays (and answers the arrow prompts for) its own hero.
5. To check leaving: close the second window mid-fight (its hero leaves the run), or close the host (the other
   window goes back to the menu with "The host left the game.").

Instead of clicking, you can give the instances launch arguments in that dialog: `-- --host` for the first and
`-- --join` for the others. From a terminal: `godot --path . -- --host` and `godot --path . -- --join 127.0.0.1`.

### Playing over Steam

Steam games run as Valve's free test app 480 ("Spacewar") until Quest has its own app id; it's set in
`data/steam.json`. You need two computers, each with Steam open and signed in to a different account, and the
two accounts must be Steam friends. On each computer, pull main and press **F5** (or run an exported build).

1. On the first computer press **Host on Steam**. The lobby opens with your Steam name and an **Invite Steam
   friends** box on the right.
2. Press **Invite** beside your friend's name (or use **Steam invite window**, which only works where the Steam
   overlay shows).
3. On the second computer, accept the invite in Steam. If Quest is open it joins by itself; if it isn't, Steam
   starts it and it joins. Both names show in the lobby.
4. Play as on LAN: pick different classes, lock in, vote, fight. Then try closing the second game mid-fight
   (its hero leaves the run) and closing the host (the other player goes back to the menu with "The host left
   the game."). A friend who accepts an invite after the run started is told "The run has already started."
5. For the full check (PLAN.md M8), put the second computer on another network, such as a phone hotspot.

Steam closed? **Host on Steam** is greyed out and says so; solo and LAN work as before. The log (F1) shows each
Steam step: started, lobby made, in lobby, connecting, connected. Your friends see you playing "Spacewar"; that's
normal with app 480.

### Controls

Move with WASD or the arrow keys. Basic attack: J, Space or the left mouse button (hold to repeat).
Skill: K or the right mouse button (the Cleric holds it to charge and lets go to fire). Ult: L or Q.
Arrow prompts are answered with WASD or the arrow keys. In story events, vote with the mouse or keys 1-4.

## Where things are

```
project.godot        Godot project settings (480x270 base resolution, scaled up in whole steps)
Quest.csproj         the game's C# project
data/                game data, loaded at runtime (edit these to tune the game)
assets/sprites/      sprite sheets with a JSON file each (frames, animations, anchor points); side views plus
                     _down_sheet (front) and _up_sheet (back) views for facing up and down
assets/story/scenes/ one small pixel art picture per story event, shown above the event's text, drawn at the event's time of day
assets/story/road/   the road the party walks along on the story screen, a back and a front layer per mood and time of day
assets/fight/backgrounds/ the ground under each fight, one picture per mood and time of day (e.g. forest_night.png)
assets/menu/         the main menu's castle at dusk, in three layers: sky, drifting clouds, hills and castle
assets/fonts/        the pixel font (Micro 5, SIL Open Font License; OFL.txt must ship with it)
assets/ui/           tiny interface pictures from tools/art/ui/make_ui_art.py: framed boxes, bar frame and fill, ready pips,
                     prompt arrows and timer ring, shield and frost rings, glows, the run map's icons, the fight grid
assets/shaders/      small shaders: the white hit flash, and the story scenes' flickering lamps, twinkling stars, fog and lightning
scenes/              one .tscn per screen; each just attaches a script that builds the screen in code
scripts/             all C# code (see below)
tests/Quest.Tests/   rules tests (xUnit), compiled against the pure rules code in scripts/
PLAN.md              the full design: every rule, the milestones, and the open guesses
NOTES.md             working notes: decisions made while building, and the guesses taken
CLAUDE.md            instructions for Claude Code
tools/art/           Python (Pillow) scripts that draw the up and down sprite sheets, the M6.7 enemies, bosses and effects,
                     the story scenes (story_scenes/), the fight backgrounds (fight_backgrounds/)
                     the main menu's castle (menu_background/) and the interface pictures (ui/)
```

### Scripts

The code is split in two halves. **Rules** are plain C# with no Godot types, so they are easy to test and the
host can run them for everyone. **Godot code** draws the rules and reads input.

Rules (pure C#):

| Folder | What's in it |
|---|---|
| `scripts/Core` | `LobbyState` (players and class picks), `TuningData` (reads tuning.json by path, e.g. `Num("paladin.basicDmg")`), `SeededRandom`, `StatRules` (the four stat formulas), `PartyMember` (a hero across a run, with gold and a `Loadout`: weapon in hand, owned weapons, upgrade levels), `Weapons` (shop item ids), `RunData`, `NextFightChanges` |
| `scripts/Data` | `EventLoader`, `EventParser` and `PieceParser`: read story JSON (events and pieces.json), `LibraryChecks` checks tags and locations once every file is in; bad ones are skipped with a clear message |
| `scripts/Campaign` | `CampaignGenerator` (builds a run's stops from a seed), `EventPicker` and `WeightedPicker` (pick each story stop's event and location by tags and weights), `CampaignRun` (where the party is, story votes, fight results and gold, purchases, the vote log), `WeaponShop`, `ShopItem` and `ShopVisit` (the shop's prices and rules, and who is still shopping) |
| `scripts/Story` | `VoteSession` and `VoteCounter` (collecting and counting votes, tie-breaks), `EventResolver` (applies the winning and outvoted outcomes), the story event model, `EventComposer` (puts an event in a location: fills `{spot}`, `{path}` and `{cover}`, adds shared choices) and three registries of small handlers: `Effects/` (stat, heal, spawn, if...), `Conditions/` (votes, share, chance...), `Targets/` (voters, weakest, a class...) |
| `scripts/Combat/Net` | `HostedCombatSession` and `RemoteCombatSession` (the host's and a client's side of a shared fight), `CombatWire` (JSON for snapshots, events, commands) |
| `scripts/Net` | Online co-op rules (plain C#, unit tested): `INetTransport` (the swappable pipe) with `LoopbackNetwork` for tests, `PlayerNames` (lobby names), `NetHub` (requests go `ToHost`, results go `ToEveryone`; offline both are delivered locally, so solo and co-op share one path), `NetPacket`, `NetMessages`, `LobbySync` (joining, refusals, picks, leaving), `RunSync` (the shared run: seed, votes, outcomes, fight results, shop purchases, leavers), `CombatLink` (puts a fight on the network), `CoopWiring` (the co-op rules between lobby and run) |
| `scripts/Combat` | `CombatSim`, the whole fight as data, advanced by `Step(dt)`. `Units/` (heroes, enemies), `Heroes/` (one kit per class with its abilities, plus `HammerSwing`, `ParryQueue` and `GrapeshotBlock`), `Enemies/` (the enemy registry and shared moves), `Waves/` (fight plans and the wave director), `Prompts/` (arrow prompts) |

Godot code:

| Folder | What's in it |
|---|---|
| `scripts/Net/Steam` | Steam play as plain C#, tested on a fake Steam: `SteamTransport` (an `INetTransport` over Steam's peer-to-peer connections), `SteamLobbyFlow` (making and joining the friends-only Steam lobby that tells guests the host's Steam id), `SteamPeerIds`, and the `ISteamSockets` / `ISteamLobbies` interfaces |
| `scripts/Platform` | The thin Steamworks.NET adapters behind those interfaces: `SteamworksSockets`, `SteamworksLobbies` (need Steam running, so they're checked by playing) |
| `scripts/Autoload` | Nodes that live for the whole game: `SteamService` (starts Steam as the app in data/steam.json, runs its callbacks each frame, friends and invites; fails soft without Steam), `Settings` (input actions), `Look` (puts the shared theme on the root window), `Tuning` (loads tuning.json), `GameSession` (opens connections for `LobbySync` and changes screens), `RunState` (loads the story, owns `RunSync`, switches screens for each stop), `NetSession` (owns the `NetHub` and the `SteamLobbyFlow`, opens ENet connections and polls both each frame), `ENetTransport` (LAN / direct-IP packets), `SmokeRun` (the self-playing check), `Screenshot` (`--screenshot`) |
| `scripts/Scenes` | One script per screen: `MainMenu` (Play solo, Quick fight), `LobbyScreen`, `ClassSelectScreen`, `StoryScreen`, `CombatScreen`, `ShopScreen`, `RunEndScreen`, `Gallery` |
| `scripts/UI` | Sprite loading (`SpriteLibrary`, `SheetLoader`), UI helpers (`Ui` with the colour palette and `Ui.Wrapped` labels, `NodeExtensions` (`Attach`, `AttachAt`, `ClearChildren`), `HeroSheets` (which sheet draws a hero with a shop weapon), `QuestTheme`, `UiArt` for the pictures in assets/ui, `Meter` and `LabelledMeter` bars, `PortraitBox`, `ClassInfo`, `ClassCard`, `HeroPortrait`), `Menu/` (the main menu's castle backdrop and drifting clouds), `Story/` (run map, scene strip, scene motion shader settings, choices, outcomes, party panel) and `Combat/` views: fight backdrop, grid, heroes, enemies, shots, prompts, `GroundMarks` (warning squares, rubble, the lich's crystal links), `Effects/` (explosions and the frost beam as `Flipbook`s, the `TideSweep`, `ScreenShake`), and the HUD (`CombatHud` plus its pieces in `Combat/Hud/`: a `PartyFrame` per hero, player panel, an `AbilitySlot` per ability, fight info, wave banner) |

New to Godot? The Godot scripts are commented for programmers new to game development: start with
`scripts/Scenes/MainMenu.cs` (nodes, scenes, signals, `_Ready`), `scripts/Autoload/Tuning.cs` (autoloads),
`scripts/Scenes/CombatScreen.cs` (`_Process` and delta time) and `scripts/UI/Combat/FloatingText.cs` (tweens).

How a run flows: `RunState` builds a `CampaignRun` from the lobby's picks and a seed, then opens the Story
screen for story stops, the Combat screen for fights and the Shop screen for shops. Votes go to `CampaignRun.ResolveStory`; a finished
fight comes back through `FightLauncher` to `CampaignRun.ApplyFightResult`. After the last stop (or a lost
fight) it opens Run End.

How a fight runs: `CombatScreen` creates a `CombatSim` inside a `LocalCombatSession`. Every frame it sends the
player's keys as `CombatCommand`s, steps the simulation, and hands the resulting `CombatSnapshot` and
`CombatEvent`s to `CombatPresenter`, which moves the sprites and shows damage numbers. The views never read
the simulation directly, so an online client can draw the same screen from snapshots sent by the host.

## Changing the look

The game is black and teal. Every UI colour is in the palette at the top of `scripts/UI/Ui.cs`, and
`scripts/UI/QuestTheme.cs` builds one Godot Theme from it (buttons, labels, text boxes, panels, scroll bars,
drop-down lists) that the `Look` autoload puts on the root window, so every screen picks it up. The combat HUD,
unit bars, prompts, run map icons and fight grid are small pictures in `assets/ui/`, drawn by
`tools/art/ui/make_ui_art.py` from the same palette (white parts are tinted in the game). Change a colour in
`Ui.cs` and in the script, run it, and both follow.

Text uses the pixel font Micro 5 (`scripts/UI/PixelFont.cs`). It is only sharp at whole multiples of size 11,
so `Ui.Small` and `Ui.Normal` are 11, `Ui.Large` is 22 and `Ui.Title` is 33. To swap fonts, change the file
and `PixelFont.Size`.

The combat HUD shows each hero's HP, shield, faith or cannon, status and whether skill and ult are ready (top);
your hero, your three abilities with their keys, names, READY or seconds left (bottom); the fight, wave, next
wave, enemies left and the boss's HP (bottom right); and a controls hint that follows key remapping.

## Editing data

- **`data/tuning.json`** holds every gameplay number: hero stats and abilities, enemy stats, wave sizes, spawn
  chances, story fight-start effects and the campaign shape. Change a number, then press **F3** in the game to
  reload it. Keys starting with `_` are notes. Entries marked `_guess` are placeholders nobody has tested yet.
- **`data/story/events.json`** holds the 49 story events (each names its picture in `assets/story/scenes/` with `image` and is fixed at `timeOfDay` day or night, and look-alike twins share a `twin` group), plus the lists of places, villains, quests and enemy
  names. **`data/story/pieces.json`** holds the allowed tags, the locations, the shared choices and the villains' tags that runs use to pick and place events.
  **`data/story/EVENT_FORMAT.md`** explains how to write an event: choices, effects, targets, conditions
  and text placeholders like `{place}` and `{voters}`. A broken event is skipped and reported by its id in
  Godot's Output panel, so a typo never crashes the game.

## Adding code

- **A new story effect, condition or target:** write one small class (see `scripts/Story/Effects/HeroEffects.cs`
  for examples) and register it in `StarterEffects`, `StarterConditions` or `StarterTargets`. The JSON format
  doesn't change.
- **A new enemy:** subclass `EnemyType` (or use `MeleeType`), build its `Act` step from the helpers in
  `EnemyMoves`, add its numbers under `enemies` in tuning.json, and register it in `StarterEnemies`.
- **A change to a hero:** each class's abilities live in one kit in `scripts/Combat/Heroes`.
- **A balance check:** `dotnet test tests/Quest.Tests --filter Balance --logger "console;verbosity=detailed"`
  plays fights 1 and 2 solo with a scripted player (tests only) and prints how far each hero gets.
- **A rules change:** add a test in `tests/Quest.Tests` next to the similar ones and run `dotnet test tests/Quest.Tests`.
- **Code style:** small functions with names that say what they do, small classes with one job each, and no
  gameplay numbers in code (they go in tuning.json).

## Status

Built so far: project setup and sprite import (M1), the rules core with tests (M2), grid combat with skeletons
and waves (M3), every hero ability (M4), every enemy including the boss and placeholders (M5), story mode and
the full solo campaign (M6), the Paladin rework with the four new enemies and the mixed test fight (M6.5), and six more enemies plus three
bosses chosen by the villain (M6.7).
The Cleric was reworked to her charged holy arrow and faith heal. After the first playtest: shots always hit the
first enemy they reach, the spearman's reach is 1, melee enemies chase the nearest hero, story runs pick one
event from each twin pair (49 events), and the UI has the black and teal theme with a fuller combat HUD.
Story events now use tags with random picks (PLAN.md 9.4): locations, shared choices, villain-weighted picks and run tags.
The weapon shop (PLAN.md 8.1) follows fight 1 and fight 2: the Paladin's war hammer and sharper parry, the Pirate's
grape shot cannon, heavier shot and longer barrel. It is unit tested; the screen and the new art still need a look in Godot.

**Online co-op:** the networking code for M7 (local network) is in with unit tests, on a swappable transport,
and the smoke runs play whole runs over ENet with two and three windows; it still needs a four-window playtest by
a person. M8 (Steam) is built (STEAM_PLAN.md): a Steam transport and Steam lobbies with invites and Steam names, unit
tested on a fake Steam; it needs the two-computer playtest in "Playing over Steam" above. Facing up and down (M6.6) was dropped; its unused sprites stay in the assets. Next offline: M9 (HUD polish, settings, audio, the debug log) and M10 (the test checklist).
See PLAN.md section 16.
