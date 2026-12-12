# Story event format

Story events are plain JSON. A file holds a list of events. The starter events are in `events.json` next to this file (key `events`), along with the lists of places, villains, quests and enemy types.

## One event

```json
{
  "id": "stranger",
  "title": "A wounded stranger",
  "mood": "forest",
  "timeOfDay": "day",
  "image": "stranger",
  "text": "A man lies by the road to {place}, clutching his side.",
  "choices": [
    { "label": "Help him", "tags": ["mercy"],
      "chosen": [
        "{voters} patch him up. He swears he'll repay you.",
        { "stat": "STR", "add": 5, "to": "voters" },
        { "if": { "share": 0.75 }, "then": [ { "fight": "headstart" } ] }
      ],
      "outvoted": [ "{voters} wanted to stop. Nothing comes of it." ] },
    { "label": "Keep moving", "tags": ["cautious"],
      "chosen": [ "You leave him behind." ],
      "outvoted": [
        "{voters} scout ahead instead and find a better path.",
        { "stat": "AGI", "add": 3, "to": "voters" }
      ] }
  ]
}
```

- `chosen` runs when the choice wins the vote. Inside it, `voters` means the players who voted for it.
- `outvoted` runs for every losing choice that got at least one vote. Inside it, `voters` means the players who voted for that losing choice. This is how dissent can have its own outcome.
- A plain string in either list is narration. An object is an effect.
- Players never see conditions, so `if` with `share` or `votes` makes a hidden threshold.

## Event fields

| Field | Meaning |
|---|---|
| `id` | Optional unique name. |
| `title`, `text` | Required. |
| `mood` | Background: `day`, `dusk`, `night`, `forest`, `crypt`. |
| `timeOfDay` | `day` or `night` (missing means `day`). Fixed per event, so the beggar is always met by day and the knight's grave always at night. The event's scene is drawn at that time, and a fight takes the mood and time of day of the last story event before it for its backdrop. Twins share the same value. |
| `image` | Optional picture shown above the event's text: the file name, without `.png`, of a scene in `assets/story/scenes/`. A missing or unknown name just shows no picture. |
| `twin` | Optional look-alike group name. Events with the same `twin` are twins: a run uses at most one event from each group, picked at random, so players can't tell which version they got. See "Twins" below. |
| `requires` | Optional condition. The event only appears in runs where it is true, e.g. `"cleric"`. |
| `choices` | 1 to 4 choices. |

Choice fields: `label` (required), `tags` (optional labels, not used by the game), `requires` (choice hidden unless true), `chosen`, `outvoted`.

Text placeholders: `{place}`, `{villain}`, `{voters}` (e.g. "Elf and Pirate"), `{voter}` (first voter).

## Event pictures

Each starter event has a small pixel art scene in `assets/story/scenes/<image>.png`, 96 by 54 pixels, in the same palette and outline style as the sprites. The story screen shows it above the text, scaled up in whole steps with Nearest filtering so it stays crisp. To add one, draw a 96 by 54 PNG, save it there and set `image` to its file name. `assets/story/scenes_preview.png` shows all of them on one sheet.

## Twins

Twins are events that look identical but play out differently, so players learn to be a little wary. Give each twin its own `id`, copy the `title`, `text`, `mood`, `image` and choice labels exactly, change the outcomes, and give them all the same `twin` value (by convention the first twin's id). When the campaign picks its story events, it shuffles the pool and keeps only the first event of each twin group, so each version is equally likely and a run never shows the same scene twice.

```json
{ "id": "beggar",       "twin": "beggar", "title": "The beggar", "image": "beggar", ... giving coins raises FAI ... },
{ "id": "beggar_thief", "twin": "beggar", "title": "The beggar", "image": "beggar", ... he picks your purses and FAI drops ... }
```

The starter twin groups are `beggar`, `stranger`, `deserter`, `hedge_witch`, `merchant`, `shrine`, `pilgrims`, `gravedigger` and `troll_child`. An event in a group of one behaves like any other event.

## Effects

| Effect | What it does |
|---|---|
| `{"stat":"STR","add":5,"to":"voters"}` | Change STR, DEF, AGI or FAI. Negative `add` lowers it. |
| `{"heal":15,"to":"party"}` | Restore HP now. |
| `{"hurt":10,"to":"random"}` | Lose HP now (never below 1). |
| `{"spawn":"bone_hound","count":2}` | Add enemies to the next fight. |
| `{"remove":"skeleton","count":1}` | Remove enemies from the next fight. |
| `{"fight":"ambush"}` | Next fight starts with `ambush`, `headstart`, `shield` or `slow`. |
| `{"ready":"ult","to":"cleric"}` | That hero's `ult` or `skill` starts ready next fight. |
| `{"boss":-10}` | Boss HP up or down by that many percent. |
| `{"say":"text"}` | Narration (same as a plain string). |
| `{"if":cond,"then":[...],"else":[...]}` | Run one list or the other. Can nest. |

Known enemy types: `skeleton`, `skeleton_archer`, `spearman`, `rock_troll`, `club_troll`, `ice_wizard`, `necromancer`, plus `armored_skeleton` and `bone_hound` (planned, no art or combat rules yet). An unknown name still loads and shows by name, so writers can reference enemies before they exist.

Adding a new kind of effect is one new handler keyed by its name; the format doesn't change.

## Targets (`to`)

`party` (default), `voters`, `nonvoters`, `random`, `random_voter`, `weakest` (lowest HP share), `strongest` (highest STR), `host`, `you`, or a class: `paladin`, `cleric`, `elf`, `pirate`.

## Conditions

| Condition | True when |
|---|---|
| `"elf"` | That class is in the party. |
| `{"has":["elf","pirate"]}` | All of those classes are in the party. |
| `{"votes":2}` | At least 2 players voted for this choice. |
| `{"share":0.75}` | At least that share of the party voted for it (3 of 4). |
| `{"unanimous":true}` | Everyone voted for it. |
| `{"party":3}` | The party has at least 3 heroes. |
| `{"chance":0.5}` | Seeded coin flip, same result for the same seed. |
| `{"stat":"STR","atLeast":8,"who":"voters"}` | Someone in `who` has that stat in range (`atLeast`, `atMost`). |
| `{"all":[...]}`, `{"any":[...]}`, `{"not":...}` | Combine conditions. |

## Stats

These match the combat demo and are placeholders to tune.

| Stat | Effect |
|---|---|
| STR | +3% damage per point |
| DEF | Damage taken × 50 / (50 + DEF), so 50 DEF halves it |
| AGI | Basic attack, skill, ult and the pirate's reload recharge 2% faster per point |
| FAI | +5 max HP per point on top of base HP |

Base stats (STR/DEF/AGI/FAI): Paladin 5/10/3/8, Cleric 3/4/5/10, Elf 6/2/8/3, Pirate 8/5/2/5.
Base HP before FAI: Paladin 100, Cleric 40, Elf 65, Pirate 85 (totals 140, 90, 80, 110).

## Tags

The starter events carry `tags` such as `brave`, `holy` or `greed`. They were for bot voters, which the game doesn't have. The loader accepts and ignores them.

## Example: hidden 3 of 4 threshold

```json
{ "label": "Lift the beam together", "tags": ["brave", "mercy"],
  "chosen": [
    { "if": { "share": 0.75 },
      "then": [ "The beam lifts. A miner crawls out and gives you his lucky pick.", { "stat": "STR", "add": 2, "to": "voters" } ],
      "else": [ "The beam barely moves with only {voters} pushing.", { "hurt": 5, "to": "voters" } ] }
  ] }
```
