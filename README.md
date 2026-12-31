# Hollow Guide

An in-game 100% guide for Hollow Knight. It works out the next thing to do, points an arrow at the way there, and numbers your next stops on the map, so you never have to look at a wiki or a second screen.

It covers the main quest, side quests, charms, grubs, mask shards, vessel fragments, relics, all 49 benches, all 11 stag stations, dream bosses, the Grimm Troupe, the Colosseum, Godhome and all the endings: 418 steps in one route.

![The knight in Greenpath with an arrow pointing left. A small panel in the corner says to defeat Hornet Protector and to rest at the closest bench first.](docs/images/arrow.jpg)

**This guide is full of spoilers.** It is meant for replays, or for players who want a complete run with nothing missed.

## What you get

- **An arrow next to the knight.** Gold points at the exit to take. Green means the thing you want is in this room.
- **Stuck in a room?** Switch the arrow to path mode and dots lead you through the room, around walls and around gates that only open from the other side, with the arrow on the next turn.
- **A small panel** with your current objective. It also warns you about missable things, permanent choices and fights you have to win before you can leave.
- **Needed or not?** Steps that do nothing for 112% say so, so you can skip them with a clear conscience. The five dream versions of bosses count only for their Essence, and the panel shows how much you still need.
- **Numbers on the map.** Your next 10 stops in order, joined by trails.
- **Ready for the bosses.** Mask shards, charm notches and nail upgrades come before the fights they help with, where that does not mean a long detour. Before a boss, the panel suggests charms you own and lists upgrades you could still get first. It also leads you to the closest bench first when that is worth the detour.
- **Short of geo?** Only when you cannot pay for the next purchase, the guide sends you to Lemm if your relics cover it, or to a good place to earn it: spots players recommend first, such as the hoppers below the Colosseum, and never a room full of spikes. A charm that Divine keeps until you pay comes first, and what the other two cost is only earned at the very end. If earning would take too long, it goes on with the route and comes back once you can afford it. An affordable nail upgrade is worth a detour of up to ten minutes.
- **It keeps up with you.** Finished steps are ticked off automatically from your save, also when you do them out of order. If you wander off, it finds a new way from where you are.
- **Less backtracking.** Anything you can collect in the room you are in comes before leaving it, and things you could not afford wait until you pass nearby.

| Path mode: dots lead through the room | The next stops on the map |
|---|---|
| ![Dots leading up through a room in Greenpath, with the arrow on the next turn](docs/images/path.jpg) | ![The map of Greenpath with numbered stops joined by trails](docs/images/map.jpg) |

| The full panel before a boss | A step you can skip |
|---|---|
| ![The panel suggests a bench and a charm, and lists the next steps](docs/images/panel-boss.png) | ![The panel says: Optional, not needed for 112%](docs/images/panel-optional.png) |

Hollow Guide works on its own: all it needs is the modding API. If you also want a pin on the map for every item in the game, you can add [Vanilla Map Mod](#optional-item-pins-on-the-map).

## Before you start

| You need | Details |
|---|---|
| Hollow Knight on Steam | The Windows build. On Linux that means running it through Proton. |
| Game version **1.5.78.11833** | The newest version does not work, because the stable modding API is made for this one. Step 1 shows how to switch. |
| Linux, for the install script | It uses `bash`, `curl` and `python3`, which most desktop systems already have. |

The install script was made and tested on Bazzite with the Steam version under Proton. For Windows, see [Installing by hand](#installing-by-hand).

**Back up your saves first.** Under Proton they are in:

```
~/.local/share/Steam/steamapps/compatdata/367520/pfx/drive_c/users/steamuser/AppData/LocalLow/Team Cherry/Hollow Knight/
```

On Windows they are in `%USERPROFILE%\AppData\LocalLow\Team Cherry\Hollow Knight\`. Copy the whole folder somewhere safe.

## Install on Linux

1. **Switch the game version.** In Steam, right-click Hollow Knight > Properties > Betas, choose `1.5.78.11833`, and let it download.

   If Steam gave you the native Linux build, first go to Properties > Compatibility and force a Proton version.

2. **Close the game**, then run:

   ```bash
   git clone https://github.com/bamsy/HollowKnightGuide.git
   cd HollowKnightGuide
   ./install.sh
   ```

   The script finds your game, downloads the modding API from its official page, checks the download against a known checksum, backs up the game files it replaces, and installs the API and Hollow Guide.

3. **Start the game from Steam.** A list of mods should appear in the top left of the main menu, with Hollow Guide in it.

4. **Start a new save slot.** You should see the panel in the top right and an arrow by the knight.

   You can also carry on with a save you already have. The guide reads what you have done and goes on from there, but it does not know which benches you used before.

If the script cannot find your game, tell it where it is:

```bash
HK_DIR="/path/to/steamapps/common/Hollow Knight" ./install.sh
```

**To update**, close the game, run `git pull`, then `./install.sh` again.

## Installing by hand

This should also work on Windows, but it has not been tested there.

1. Switch the game to `1.5.78.11833`, as in step 1 above, and close it.
2. Open the game folder (Steam > Hollow Knight > Manage > Browse local files) and go to `hollow_knight_Data/Managed`. Make a copy of that folder as your backup.
3. Download [Modding API v77 for Windows](https://github.com/hk-modding/api/releases/download/1.5.78.11833-77/moddingapi.v77.windows.zip) and unpack it into `Managed`, replacing files when asked.
4. Copy the `dist/HollowGuide` folder from this repository into `Managed/Mods`. Create the `Mods` folder if it is not there.

You should end up with `Managed/Mods/HollowGuide/HollowGuide.dll`.

## Optional: item pins on the map

[Vanilla Map Mod](https://github.com/syyePhenomenol/HollowKnight.VanillaMapMod) by syyePhenomenol shows where every item is. Hollow Guide does not need it, but works well with it: you can switch the pins with the stick clicks, and pickups are ticked off a little sooner.

- **On Linux:** close the game and run `./install.sh --map-pins`. It downloads Vanilla Map Mod and the mods that come with it from their official pages.
- **By hand:** give each of these its own folder in `Managed/Mods`: Vanilla Map Mod, MapChanger, ConnectionMetadataInjector, MagicUI, ItemChanger, Satchel and Vasi. The links and versions are at the top of [`install.sh`](install.sh).

Then open the map and press `Ctrl+M` (controller: `L3`) to turn the pins on. Press `Ctrl+T` (controller: `R3`) until it says "Full Map" to show every item in the game.

To remove the pins again, close the game and delete those seven folders from `Managed/Mods`.

## Controls

The controller buttons are stick clicks, which Hollow Knight does not use. If you bind one of them to something in the game, the guide leaves it alone.

| What it does | Keyboard | Controller |
|---|---|---|
| Switch the panel between slim, full and hidden | `F6` | Tap `R3` |
| Arrow: straight at the goal, or along the way through the room | `F5` | Stand still and tap `L3` |
| Skip this step | `F7` | Hold `L3` for 1 second, then again to confirm |
| Undo the last skip or mark | `F8` | Hold `L3` + `R3` for 1 second |
| Mark this step as done | `F9` | Hold `R3` for 1 second, then again to confirm |
| With Vanilla Map Mod, map open: item pins on or off | `Ctrl+M` | `L3` |
| With Vanilla Map Mod, map open: change what the pins show | `Ctrl+T` | `R3` |

Holds only count while you stand still and press nothing else, so gripping a stick in a fight does nothing.

You should almost never need to mark a step as done. The one exception is the second ending (Sealed Siblings), which the guide cannot detect.

A skipped step stays off the list until you undo the skip, and an optional one is never forced on you. The exception is a step you need to get any further, such as the boss that guards the dash: the guide brings it back when the story is stuck without it, and says so. Skip it again and it waits until nothing else is left.

## Settings

After you have closed the game once, there is a file called `HollowGuideMod.GlobalSettings.json` in your save folder. Edit it while the game is closed.

| Setting | Meaning |
|---|---|
| `ToggleKey`, `WayKey`, `SkipKey`, `BackKey`, `MarkDoneKey` | The five keyboard keys |
| `ControllerButtons` | `false` turns the stick clicks off |
| `View` | `0` slim, `1` full, `2` hidden |
| `ShowWay` | `true` makes the arrow follow the way through the room instead of pointing straight at the goal |
| `PanelScale` | Panel size, from `0.5` to `2.5` |
| `RestBeforeBoss` | `false` stops the guide from leading you to a bench before a boss |
| `MapStops` | How many upcoming stops to number on the map |
| `ShowArrow`, `ShowPanel`, `ShowMapRoute` | Turn single parts on or off |

## Uninstall

Close the game and run this **before** you switch the game version back in Steam:

```bash
./install.sh uninstall
```

It puts the original game files back and moves your mods folder aside instead of deleting it. After that, choose "None" in Steam's Betas list to return to the newest version.

If you installed by hand, put back your copy of the `Managed` folder.

## Troubleshooting

| Problem | What to do |
|---|---|
| "This game is on the wrong version" | Pick `1.5.78.11833` under Betas and wait until the download is finished. |
| No mod list on the main menu | Steam probably updated or repaired the game files. Check the version under Betas, then run `./install.sh` again. |
| `L3` or `R3` does nothing | In Steam's controller settings for the game, use a Gamepad layout with the stick clicks set to L3 and R3. |
| A step stays after you finished it | Leave the room, since the game saves some things only then. If it is still there, mark it as done. |
| The guide wants something that is too hard for now | Skip it, and undo the skip later. |
| Anything else | Look at `ModLog.txt` in your save folder, and include it when you report a problem. |

Do not use Steam's "Verify integrity of game files" while the mod is installed. It overwrites the modding API.

## Known limits

- The order is a carefully built route, not a proven shortest one. It assumes no glitches or sequence breaks.
- The route was tested with simulated playthroughs, and the game has been played with it up to the Grimm Troupe so far. White Palace, the endings and Godhome are only simulated and may still have rough spots. Reports are welcome: say which room you were in and what you had just done.
- The guide does not know how much geo a stag station or a toll bench costs.
- The game keeps no list of the benches you have used, so the guide only knows about those you sit on while it is installed.

## For developers

Start with [how it works](docs/how-it-works.md): the parts, the rules behind the route, and the data format.

| Path | Contents |
|---|---|
| `src/Engine/` | Decides what comes next and how to get there. It has no game code in it, so it can be tested outside the game. |
| `src/Game/` | The part inside the game: reading progress, arrow, panel, map, buttons |
| `src/Data/guide.json` | The generated route and map |
| `tools/route/` | The Python scripts that make `guide.json`. The main steps and their order are in `milestones.py`. |
| `tools/sim/` | Tests: single situations and whole simulated playthroughs |
| `tools/dump/` | Lists the fields of the game's save data |
| `dist/` | The built mod |

All scripts need `podman` or `docker`, and the game with the modding API installed (`./install.sh` does that).

```bash
./build.sh              # build the mod into dist/, then run ./install.sh to try it
tools/simulate.sh       # run all tests, about half a minute
tools/setup.sh          # once: fetch reference data and read positions from your own game files (about 350 MB)
tools/make_route.sh     # rebuild guide.json, then simulate
```

The code is formatted with [CSharpier](https://csharpier.com) 0.30.6 and [Black](https://black.readthedocs.io), and checked with [Ruff](https://docs.astral.sh/ruff/). Their settings are in the repository.

## Credits

- [Hollow Knight Modding API](https://github.com/hk-modding/api) by the hk-modding team
- [MapChanger](https://github.com/syyePhenomenol/MapChanger) and [RandoMapCore](https://github.com/syyePhenomenol/RandoMapCore) by syyePhenomenol: item tracking and pathfinding data
- [RandomizerMod](https://github.com/homothetyhk/RandomizerMod), [ItemChanger](https://github.com/homothetyhk/HollowKnight.ItemChanger) and [Benchwarp](https://github.com/homothetyhk/HollowKnight.BenchwarpMod) by homothetyhk: room connections, what each item requires and what it gives

The route data in this repository is built from data in those projects and from positions read out of the game. Hollow Guide does not need any of them installed except the modding API, and this repository contains no game files. The installer downloads other people's mods from their own pages.

## Licence

[GPL-3.0](LICENSE). Parts of the route data come from projects under the GPL 3 and LGPL 2.1; their licence texts are in [`licenses/`](licenses).

This is a fan project. Hollow Knight belongs to Team Cherry, who are not involved in it.
