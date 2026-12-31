# How Hollow Guide works

This page is for people who want to change the mod. The [README](../README.md) explains how to use it.

## The parts

```
tools/setup.sh        reference data and positions from your own game files  ->  tools/work/
tools/make_route.sh   tools/route/*.py                                       ->  src/Data/guide.json
build.sh              src/                                                   ->  dist/HollowGuide/HollowGuide.dll
tools/simulate.sh     src/Engine + src/Data, played by tools/sim             ->  a report
```

The mod itself has two halves:

- **`src/Engine`** decides what to do next and how to get there. It knows nothing about Unity. What it needs to know about the player comes in through `ISave`.
- **`src/Game`** is the part inside the game. `LiveSave` implements `ISave`, `Navigator` asks the engine a few times per second, and `Panel`, `Arrow` and `MapRoute` show the answer.

The tests play the route with the same engine and their own `ISave`. So a wrong decision can nearly always be reproduced without starting the game.

## The map

The kingdom is a graph.

- A **node** is an entrance (`Town[left1]`), a room (`Town`) or a named spot such as a bench. `Can_Stag` stands for "at any stag bell".
- An **edge** joins two nodes, takes some seconds, and has a list of **needs**. All of them have to be met.
- A **waypoint** is something that is true once and for all, such as `Defeated_Gruz_Mother`.
- A **barrier** is one lever, gate or wall. Barriers start with `RMC-`.

A need is one of these:

| Need | Met when |
|---|---|
| `RIGHTDASH`, `LEFTCLAW`, `DREAMNAIL`, ... | the player has the ability, see `Abilities.cs`. `NAME>2` means more than two of it. |
| `WP:name` | the waypoint or barrier is done, or the player can do it from here |
| `REACH:node` | always. It notes that the way starts from another place too. |

These needs come from the randomizer's logic, without any glitches or skips.

A search starts at the entrance the player came in by. Whoever loads the game or dies comes in by none, so then it starts at the bench of the room. Only if there is no bench either, all exits of the room count as within reach.

Some gates shut for good behind the player, such as those in the White Palace once an orb is lit. `SHUT_BY_PROGRESS` in `special_cases.py` lists them.

## The rules

`Guide.Next` picks one step. In this order:

1. A Delicate Flower in the player's hands is delivered.
2. Divine is paid when she holds a charm.
3. The step shown until now goes on, so that the guide does not change its mind along the way.
4. Otherwise the list decides (`ChooseFromList`): the first step that is open, unless something left behind is nearby.

Then two things can still come first: anything collectable in this very room, and lifeblood for the blue door in the Abyss.

**Story beats** are main steps without conditions. They are never jumped over. If one cannot be reached, the guide looks for a skipped step that is the reason and brings it back.

**Leftovers** are steps the story has gone past, for example a purchase that was too expensive. Each may cost only so much extra walking: 12 seconds for most things, more the longer it has waited, 3 minutes for masks and notches, 10 minutes for the nail. What is left is swept up before the endings.

**Geo** is only a topic when the player cannot pay. Relics are sold first, and earning has a time limit that depends on what is being bought.

**Benches** before a boss are suggested when they are closer to the fight than the one the player would come back at, and cost at most 45 seconds.

**Optional steps** do nothing for the 112% on the save. A skipped step that is optional is never brought back.

All limits are constants at the top of the files that use them (`Guide.Choose.cs`, `Guide.Geo.cs`, `Guide.Stops.cs`).

## Conditions

`guide.json` holds conditions as lists that start with their kind. `Guide.IsMet` evaluates them, `tools/route/conditions.py` writes them.

| Condition | Met when |
|---|---|
| `["pd", field, n]` | the field of the game's PlayerData is at least `n` (a boolean counts as 0 or 1) |
| `["off", field]` | the field is 0 or false |
| `["in", list, room]` | the list in PlayerData names the room. `@benches` and `@respawn` are our own lists. |
| `["sd", room, object]` | the game remembers the object as used up: a chest, lever, wall or enemy |
| `["loc", item, condition]` | Vanilla Map Mod says the item is collected, or the condition is met |
| `["all", [...]]`, `["any", [...]]` | all of them, or one of them. An empty `all` is always met. |
| `["door", n, field]` | the field of pantheon door `n` is true |
| `["statues", tier]` | every statue in the Hall of Gods is beaten at this tier |
| `["flower"]` | an unbroken Delicate Flower is in hand |
| `["manual"]` | never. Only the "mark as done" button finishes the step. |

## guide.json

`tools/route/write_guide.py` writes most of it. `add_gates.py`, `add_farms.py` and `add_room_maps.py` add their parts afterwards.

| Key | Contents |
|---|---|
| `steps` | the route in its order, see below |
| `nodes`, `edges`, `cross` | the map. `cross` has the ways from one room into the next. |
| `pos`, `tile`, `area`, `mapped` | positions of nodes, sizes of rooms, the area of each room, and which room stands in for one that is not drawn on the map |
| `special` | where in a room the stag bell, lift or tram is |
| `wps` | for each waypoint the ways to get it: nodes to reach, and needs |
| `known`, `rmc` | how the save shows that a waypoint or barrier is done |
| `alias` | barriers that mean the same as a waypoint |
| `strict` | waypoints that count only when the save says so, because they are opened from another room |
| `foes` | fights that shut a way |
| `floors`, `blocks` | floors to dive through, and the gates and walls inside each room |
| `how` | exits that need an explanation |
| `rocks` | geo rocks in each room |
| `farms` | rooms where geo is quick to earn |
| `ways` | a small walkable map of each room: width, height, tiles, openings. See below. |

A step has these keys. Only the first seven are always there.

| Key | Contents |
|---|---|
| `id`, `ch`, `text`, `hint` | name, chapter, and what the panel says |
| `scene`, `pos` | the room, and where in it |
| `at` | the ways to get there: nodes, and needs |
| `done` | condition: finished |
| `when` | condition: can be done now |
| `price` | geo it costs |
| `ms` | a main step, written by hand in `milestones.py` |
| `side` | a main step the story does not wait for |
| `optional` | condition: this step does nothing for 112% |
| `gear`, `boss` | an upgrade that is worth a detour; a fight to prepare for |
| `unlock` | later steps depend on it, so it is brought back when skipped |
| `key` | opens up a part of the map |
| `held` | condition: somebody keeps something of the player's until it is paid |
| `alt` | another way to do the step, and the condition for it (`if_`), such as buying a map from Iselda once Cornifer has left |

## The way through a room

`RoomMap` finds the way from the knight to the goal on a grid of tiles. Walls that never move are part of the tiles. Everything that can be shut is an **opening**: a gate, or a wall or floor that breaks. Each one has

- the **passages** between tiles that it shuts,
- the **side** it opens from: `any`, `left`, `right`, `above`, `below`, `dive` (from above with Desolate Dive), or `elsewhere` (a lever, a fight, the story),
- a **probe**: a short line that meets this opening and nothing else.

`tools/route/openings.py` works out all three from the game's files. The side comes from the state machine that runs the object, and from where its hit zone is.

In the game, `RoomPath` looks along every probe once per second. While it meets something, the opening is shut, and the way goes through it only from the side it opens from. **A probe has to start outside of the wall**: the game's physics does not report what a line starts inside of. If there is no way without a shut opening, the panel says so.

What the player has to open first, such as a lever or a toll machine, is in `blocks`. `add_gates.py` lists the switches and tolls by hand.

## How the route is made

`tools/make_route.sh` runs these scripts in `tools/route`:

| Script | What it does |
|---|---|
| `build_graph.py` | builds the map from the randomizer's logic, and corrects it where the game is stricter |
| `check_milestones.py` | checks that everything named in `milestones.py` exists |
| `check_route.py` | checks that the main steps can be done in their order |
| `place_items.py` | fits every other item in where it costs the least walking |
| `write_guide.py` | puts it all together |
| `add_gates.py`, `add_farms.py`, `add_room_maps.py` | read gates, enemies and walls from the game's rooms. `openings.py` helps with what can be opened. |

**To change the order**, move steps in `milestones.py` and run `tools/make_route.sh`. Items fit themselves in around them. Facts that no list has, such as Cornifer's prices or what is optional, are in `special_cases.py`.

## The tests

`tools/simulate.sh` runs everything at once and takes about half a minute:

- `checks`: single situations that once went wrong in the game, such as a gate that is still shut.
- `rooms`: the way through every room, from every entrance, and whether each wall on it opens from that side.
- `play`: whole playthroughs. Variants are short of geo, wander off, skip steps at random, come late to shops, or do not know which levers were used.
- `play needed`: leaves out everything that is called optional. The save has to end at 112%, counted the way the game does.

If you report or fix a wrong decision, please add the situation to `tools/sim/Checks`.
