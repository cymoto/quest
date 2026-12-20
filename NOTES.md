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
`project.godot`, so remapping and "reset to defaults" live in one place. Menus use Godot's built-in `ui_*`
actions; `Settings.MenuKeys` adds WASD to move, J to confirm and K to go back. The lobby's seed box only takes
focus from a mouse click, so WASD can't type into it by accident. Debug keys:

| Key | Action |
|---|---|
| F1 | Show the debug log overlay |
| F2 | Switch which hero you play (combat) |
| F3 | Reload data/tuning.json |
| F4 | Heroes can't die (combat) |
| F6 | Add idle heroes to the grid (combat) |

## Code layout

- `scripts/Core`, `Data`, `Story`, `Campaign`, `Combat`, `Net`: pure C# rules with no Godot types. They are
  compiled into the game and also into the test project, so rules tests run with plain `dotnet test`.
- `scripts/Autoload`, `UI`, `Scenes`: Godot nodes (and `ENetTransport`, the one transport that needs Godot).
- `scripts/Platform`: the Steamworks.NET adapters (`SteamworksSockets`, `SteamworksLobbies`). They need the Steam
  client, so they stay out of the test project; the logic they serve (`scripts/Net/Steam`) is tested on a fake.
- `tests/Quest.Tests`: rules tests (xUnit). Run `dotnet test tests/Quest.Tests` from the project folder.
  The plan suggested a runner inside Godot such as GdUnit4; a plain .NET test project was chosen instead
  because the rules code has no Godot types, so tests run fast from Rider or the command line without the editor.

## Exporting

Add `*.json` to the export preset's "non-resource files" filter so data/ and the sprite JSON ship with the game.
Steam: the Steamworks.NET.AnyCPU package brings `steam_api` for each platform in the build's `runtimes/` folder,
and its loader finds it in Godot's exported `data_Quest_<platform>` folder (check an export on each platform before
relying on it). Outside the Steam client, `SteamService` writes `steam_appid.txt` (from data/steam.json) into the
game's user:// folder and starts Steam from there, so no file needs to sit next to the game. For a store release
with a real app id, Mac builds will also need `libsteam_api.dylib` signed with the app.

## Guesses taken while building

These are in addition to PLAN.md section 17. Each sits behind one tuning value or one small rule.

| Guess | Where |
|---|---|
| Skill and ult start each fight on full cooldown unless a story `ready` effect readies them | `general.startCooldownFraction` |
| A remote player's prompt gets 0.5 s extra before the host counts it as a fail | `general.promptLagAllowance` |
| Stats never go below zero | `StatBlock` |
| The story target `you` means every player's hero (the whole party), since there are no bots | `StarterTargets` |
| `{voters}` with nobody voting reads "The party" | `TextPlaceholders` |
| Armored skeleton: 90 HP, 12 damage, speed 0.6, armor 8; bone hound: 25 HP, 6 damage, speed 2 (both now have their own rules, PLAN.md 6.2) | `enemies.armored_skeleton`, `enemies.bone_hound` |
| Cleric: holding the skill past 5 s keeps the full charge; the scripted test player lets go at about 3 s | `ClericKit`, `AutoPlayer` |
| Only melee attacks leave the parry queue when their attacker dies; a stuck arrow stays queued | `ParryQueue.DropAttacksFrom` |
| A parried arrow flies back the opposite way it came | `ParryQueue.ReturnShot` |
| A downed Pirate stops reloading (and stays unloaded); his fire keeps burning out | `PirateKit.OnDown` |
| Fire fails (no cooldown) when the Pirate faces the grid edge | `PirateKit.UseUlt` |
| Ties for the nearest hero row go to the upper row | `CombatGrid.NearestRowWithStandingHero` |
| Solo has no vote timer; the timer option is greyed out in the solo lobby | `StoryScreen.VoteTimerSeconds`, `LobbyScreen` |
| Only the host can press Continue on a story result; everyone else waits | `StoryScreen.ShowResolution` |
| A random seed is "run-" plus six digits | `RunState.NewSeed` |
| Back to lobby after a run clears everyone's class picks | `RunEndScreen.BackToLobby` |
| Vote markers use one placeholder colour per class; the scene strip has placeholder skies per mood | `ClassInfo.Colour`, `SceneStrip` |
| LAN: port 7777, players named "Player N" in join order, joins refused once a run starts | `NetSession`, `GameSession.OnHello` |
| A client checks its own prompt presses locally and sends only the pass; the host times it out | `RemoteCombatSession`, `PromptAnswer` |
| Between snapshots a client's shots keep their last speed for up to 0.15 s | `ShotView` |
| A holy lance still on its way is cancelled if the Paladin goes down | `PaladinKit.OnDown` |
| The holy wave stops a carried enemy left of the first *standing* hero in its row (downed heroes don't block) | `HolyWave.Destination` |
| The club troll's screen shake waits for M9's shake setting | M9 |
| A fight listing exact enemies (`fights.<key>.enemies`) has one unscaled wave; story removals can't take it below its list | `FightPlan.FixedWave` |
| Melee enemies chase the nearest standing hero (rows plus columns; ties to the nearer row, then the lower id), change row first, sidestep when a hero blocks the row change, turn to face a hero behind them | `EnemyMoves.MeleeStep`, `CombatGrid.NearestStandingHero` |
| A unit stepping onto or past a flying shot is hit at once (a shot only checks squares as it crosses their centre) | `CombatSim.Meets` |
| Spearman reach 1 (was 2, from playtesting) | `enemies.spearman.reach` |
| A run keeps the first event of each twin group in the shuffled pool | `CampaignGenerator.OnePerTwinGroup` |
| The Story screen's walking strip is 44 px tall (was 62) to make room for the 2x scene picture; long events scroll so the choices stay in view | `StoryScreen.BuildLayout` |
| Spawn roll: one roll checks `enemyChances` in file order, then archer, then spearman, else skeleton; a type at its `maxAlive` cap (the archer cap included) becomes a skeleton | `FightPlan.PickType` |
| The Cleric's heal can't be cast again while its arrow prompt is still waiting (the first heal would be lost) | `ClericKit.UseUlt` |
| A player who leaves mid-fight lets go of their hero's held attacks, the same as going down | `HeroKit.OnLeave` |
| Archers and rock trolls shoot only the way they face. With a standing hero ahead in their row they keep shooting; with one only behind them in their row they turn around; otherwise they step toward the nearest row with any standing hero (the designer asked that enemies turn to track heroes) | `RangedType`, `EnemyMoves.SeekRowToShoot` |
| A hold column (ice wizard) only stops walking further left; he still turns and walks right to chase a hero behind him | `EnemyMoves.IsHolding` |
| A bone hound is in the air for 0.25 s during its leap and can't be hit then | `enemies.bone_hound.airTime` |
| A burrowed grave worm surfaces on the square right of (in front of) the frontmost standing hero in its row; if someone steps onto that square first it waits and tries again | `GraveWormType` |
| A boss telegraph whose boss died during the warning doesn't land | `BigBossType.Warn` |
| Bosses roar (phase change) for 0.8 s and don't step or attack meanwhile; their attack timers start full, so nothing fires the moment they arrive | `enemies.<boss>.roarTime`, `BigBossType.Every` |
| The troll king's boulders are aimed at the heroes' squares when he throws; a hero knocked off goes left, then up, down, right; with no free square they stay on the rubble | `TrollKingType.DropBoulder` |
| Rubble also stops enemies walking into it (they wait or go round); shots fly over it | `CombatGrid.IsWalkableForEnemy` |
| A timed slow (frost lance) and the ice wizard's aura don't stack: the hero gets the stronger one | `CombatSim.UpdateAuras` |
| The lich's crystals and the lich herself aren't carried by the holy wave; she teleports only to a row of her column with no hero; the crystal regrowth also stops her for roarTime | `BoneLichType` |
| The anchor flies down the row of the standing hero furthest back (lowest column, ties to the lower id) and hits the first standing hero in that row, who is dragged toward him; being hooked cancels a charge with no cooldown | `GraveAdmiralType.ThrowAnchor`, `ClericKit.Interrupt` |
| The admiral's phase 2 adds alternate at random between a wraith and a powder keg | `enemies.grave_admiral.phase2Adds` |
| The tide moves the leftmost heroes first, so a hero behind another still moves | `GraveAdmiralType.Tide` |
| A test boss from the main menu is labelled with its fight title ("The Mountain King"); in a run the boss keeps the villain's name | `DebugFightTools.QuickSetup` |
| A burrowed grave worm and a faded wraith or admiral are drawn at 35% opacity; a 0-damage hit floats no number, a blocked lich hit floats "immune" | `EnemyView.SeeThroughPoses`, `CombatPresenter.ShowEnemyHit` |
| Effect timings not in effects.json: the tide sweeps the grid in 0.6 s, a screen shake lasts 0.35 s (3 px at full strength, half for a boulder landing), warnings blink every 0.05 s in their last 0.3 s | `TideSweep`, `ScreenShake`, `GroundMarks` |
| A refused joiner is told why, then disconnected (ENet's "disconnect later", so the refusal still arrives); ENet allows one connection more than the lobby's seats so a fifth player hears "full" | `LobbySync.Refuse`, `NetSession.OpenHost` |
| A dropped player can't rejoin the same run; joiners without a name take the lowest free "Player N" | `LobbySync.RefusalFor`, `PlayerNames.Pick` |
| Lobby names are the Steam name (on LAN too when Steam is open), trimmed and cut to 20 letters; a repeated name gets " (2)" | `PlayerNames.Limit`, `PlayerNames.Pick` |
| On Steam a player's id is their Steam account number (host 1), so host and client agree without a handshake | `SteamPeerIds.PeerIdFor` |
| The Steam lobby stops taking friends while a run is under way and opens again after | `SteamLobbyFlow.KeepJoinable` |
| The lobby screen lists up to 7 online friends with Invite buttons, refreshed every 5 s, besides Steam's own invite window | `SteamInvitePanel` |
| A second connection from a Steam user who is already in is closed | `SteamTransport.HandleOnHost` |
| The vote timer is sent with the run start (0 in solo), so every machine counts the same one | `RunSync.RunStart` |
| The host sends each stop's ending (on to the next stop, a fight's result) once, however often its button is pressed | `RunSync.FinishStoryNode`, `RunSync.FinishFight` |
| A message whose payload isn't valid JSON is logged and dropped rather than crashing the host | `NetHub.Deliver` |

## Solo balance run (milestone 5)

Fight 1 and fight 2 at solo wave size (5/8), one hero, played 5 times each by the scripted `AutoPlayer` in
`tests/Quest.Tests` (passes 80% of parries, no skill with positioning beyond lining up). Re-run with:
`dotnet test tests/Quest.Tests --filter Balance --logger "console;verbosity=detailed"`.

| Fight | Hero | Won | Waves cleared (of 3 or 5) | Seconds |
|---|---|---|---|---|
| fight1 | Paladin | 5/5 | 3,3,3,3,3 | 56 to 87 |
| fight1 | Cleric | 0/5 | 0 to 1 | 9 to 32 |
| fight1 | Elf | 5/5 | 3,3,3,3,3 | 54 to 80 |
| fight1 | Pirate | 3/5 | 2 to 3 | 54 to 64 |
| fight2 | Paladin | 0/5 | 2 to 4 | 69 to 130 |
| fight2 | Cleric | 0/5 | 0 to 1 | 18 to 26 |
| fight2 | Elf | 0/5 | 1 to 3 | 42 to 91 |
| fight2 | Pirate | 1/5 | 1 to 5 | 49 to 130 |

After the Cleric rework (charged holy arrow and faith heal, no self-heal), the same run gives the Cleric
0/5 in both fights, falling in 9 to 19 s: alone she has nobody to heal, so she depends on allies by design.

Takeaways for tuning: the Cleric alone (90 HP, 9 damage) can't clear even fight 1, since her heal needs an
ally in front; fight 2 is out of reach solo for every class, matching the demo's note that one hero lost in
wave 1 or 2. `fights.partyScale.base` (the solo wave size) is the obvious knob; a real player will do better
than this script, so play-test before changing numbers.

## Tagged story events (2026-12-16, PLAN.md 9.4)

- Generation stays eager: `EventPicker` picks every story stop's event and location when the run starts, from
  `run.Rng.Fork("campaign")`, so co-op clients rebuild the same run from the seed exactly as before. Choices
  that need a run tag are composed in at the start and hidden by their `requires` until the tag is earned.
- Weighted pick: share = weight × (fitBoost if the event's tags or needs meet the villain's tags); one
  `NextDouble()` × total picks the event. Locations: weight × locationRepeatCut for the last stop's location;
  if that leaves nothing, the cut is ignored. Weight 0 turns an event or location off.
- Tag checks run after every story file is loaded (`EventLoader.Finish`), so pieces.json and events.json can load
  in any order. A library with no pieces.json skips those checks and puts events "anywhere".
- Guesses are PLAN.md section 17, items 46 to 52 (weights, kinds, location fits, run tags, the AGI roll).
- There is no save file yet; the seed lives on `RunData.Seed` and is what clients are sent.

## Weapon shop (2026-12-20, PLAN.md 8.1)

- Shop stops are ordinary campaign nodes (`shop` in `campaign.shape`); `CampaignNode.IsFight` now means "not story
  and not shop". `RunProgress` and the run map skip shops when looking for the next fight.
- Rules: `WeaponShop` (offers and purchases), `ShopItem` (one entry of `shop.items`), `ShopVisit` (who is done),
  `Loadout` on `PartyMember` (weapon in hand, owned weapons, upgrade levels), `Weapons` (the item ids the kits use).
  A fight copies the loadout into `HeroSetup`, so buying can't change a fight under way.
- Co-op: `shop_buy` and `shop_done` go to the host; `shop_bought` and `shop_finished` go to everyone. The host checks
  the offer before sharing a purchase, and every machine applies the same purchases in the same order, so gold and
  weapons match without sending them. When everyone is done the host sends the usual `advance`.
- Combat: `HammerSwing` (the hammer's delayed hit), `ParryQueue` now takes its counter damage (0 with the hammer),
  `Projectile.LastCol` (the cannon's range), `GrapeshotBlock` (the squares grape shot covers, shared with the screen).
  New events `HammerLanded` and `GrapeShot`; `HeroState.Weapon` picks the sprite sheet (`HeroSheets`).
- Art: `tools/art/shop_weapons/make_shop_weapons.py` draws `paladin_hammer_sheet`, `pirate_grapeshot_sheet`, and the
  `hammer_impact` and `grapeshot` effects. The run map's shop icon is `map_shop` in `tools/art/ui/make_ui_art.py`.
- Not checked in Godot here (no Godot binary in the cloud session): the shop screen layout, the new sprites in a
  fight, and the two effects need a look with F5.
- Guesses are PLAN.md section 17, items 53 to 60.

