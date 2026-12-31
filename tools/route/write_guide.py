"""Puts everything together into src/Data/guide.json: the steps in their order, the map, and what to say about both."""

import json
import re

import conditions
from common import GUIDE, MAP_CHANGER, OUT, PATHFINDER, RANDOMIZER, load_json, player_data_fields, save_guide, scene_of
from conditions import all_of, any_of, field, scene_flag
from item_texts import hint_of, title_of
from milestones import STEPS
from special_cases import (
    BOSS_STEPS,
    CLOSED_BY_INFECTION,
    CORNIFER_MAPS,
    DIVE_FLOOR_TEXT,
    DIVE_FLOOR_TEXTS,
    DIVE_FLOORS,
    DONE_FIELDS,
    ESSENCE_FOR_COMPLETION,
    ESSENCE_ONLY,
    EXIT_TEXTS,
    FLOWER_GOALS,
    FOE_ON_THE_WAY_OUT,
    FOES,
    ONLY_WHEN_DONE,
    OPTIONAL_KINDS,
    OPTIONAL_STEPS,
    OTHER_MAPS,
    SHUT_BY_PROGRESS,
)
from world import World, item_of

# Items that make fights easier, so they are worth a longer detour
GEAR = re.compile(r"^(Mask_Shard|Vessel_Fragment|Charm_Notch|Pale_Ore)")


# The room each object is really in, for those that are saved under another
SAVED_HERE = {(saved, name): scene for (scene, name), saved in conditions.SAVED_UNDER.items()}


def progress_gate(target):
    """What the gate of a way in SHUT_BY_PROGRESS is called."""
    return f"RMC-Progress_Gate_{target}"


class GuideWriter:
    def __init__(self, world, legs):
        self.world = world
        self.legs = legs
        self.steps = []

    # ---------- conditions ----------
    def item_collected(self, name):
        if name in self.world.benches:
            return ["in", "@benches", self.world.benches[name]["scene"]]
        return ["loc", name, conditions.from_tracker(self.world.tracking[name])]

    def condition(self, text):
        return conditions.parse(text, self.item_collected)

    # ---------- steps ----------
    def add_steps(self):
        for k, leg in enumerate(self.legs):
            chapter = STEPS[min(k, len(STEPS) - 1)]["chapter"]
            self.steps += [self.item_step(name, chapter) for name in leg]
            if k < len(STEPS):
                self.steps.append(self.main_step(STEPS[k]))

    def item_step(self, name, chapter):
        step = dict(gear=1) if GEAR.match(name) else {}
        step.update(
            id=name,
            ch=chapter,
            text=title_of(name, self.world.benches),
            hint=hint_of(name, self.world.benches),
            done=self.item_collected(name),
            at=self.world.ways[name],
            scene=self.world.item_scene(name),
            pos=self.world.item_position(name),
        )
        return step

    def main_step(self, milestone):
        item = item_of(milestone)
        points_at_something = milestone["target"] or item
        step = dict(
            id=milestone["id"],
            ch=milestone["chapter"],
            text=milestone["text"],
            hint=milestone["hint"],
            done=self.condition(milestone["done"]),
            at=self.ways_before(milestone),
            scene=self.world.step_scene(milestone),
            pos=self.world.step_position(milestone) if points_at_something else None,
            ms=1,
        )
        if milestone["when"]:
            step["when"] = self.condition(milestone["when"])
        if milestone["side"]:
            step["side"] = 1
        if milestone["gear"]:
            step["gear"] = 1
        if milestone["held"]:
            step["held"] = self.condition(milestone["held"])
        if milestone["when"] and milestone["gives"]:
            step["key"] = 1  # what comes later waits for something that is not a place
        return step

    def ways_before(self, milestone):
        """The ways to a step, without what only the step itself gives."""
        given = {flag for flag in milestone["gives"] if flag.startswith("WP:")}
        given |= {"WATERWAYSUNLOCK", "GODTUNERUNLOCK"}
        return [[nodes, [x for x in flags if x not in given]] for nodes, flags in self.world.step_ways(milestone)]

    def step(self, name):
        return next(step for step in self.steps if step["id"] == name)

    # ---------- what changes during the game ----------
    def add_iselda_maps(self):
        fields = player_data_fields()
        for name, (area, price) in CORNIFER_MAPS.items():
            has_left = f"corn_{area}Left"
            assert has_left in fields, has_left
            step = self.step(name)
            step["alt"] = dict(
                if_=field(has_left),
                text=step["text"].replace("from Cornifer", "from Iselda in Dirtmouth").replace(" map ", " Map "),
                hint=f"Cornifer has moved on, so Iselda sells it now. {price} geo.",
                when=field("geo", price),
                at=[[["Room_mapper[left1]"], []]],
                scene="Room_mapper",
                pos=self.world.iselda,
            )
        resting_grounds = self.step("Resting_Grounds_Map")
        resting_grounds["when"] = all_of([field("visitedRestingGrounds"), field("geo", 75)])
        resting_grounds["hint"] = "75 geo. She has it once you have been to the Resting Grounds."
        maps = {step["id"] for step in self.steps if re.search("_Map($|-)", step["id"])}
        assert maps == set(CORNIFER_MAPS) | OTHER_MAPS, maps

    def add_flower_goals(self):
        for name, (text, hint, scene, target) in FLOWER_GOALS.items():
            step = self.step(name)
            is_grave = isinstance(target, list)
            step["alt"] = dict(
                if_=["flower"],
                text=text,
                hint="No damage and no stag while you carry it. " + hint,
                when=step.get("when"),
                at=self.world.waypoints["Can_Deliver_Flower"] if is_grave else [[[scene], []]],
                scene=scene,
                pos=target if is_grave else self.world.objects.position(scene, target),
            )

    def open_lemms_gate(self):
        """Lemm's shop is above the street. From there a gate shuts it off until its lever, on the shop side, is hit."""
        self.step("lemm1")["at"].append([["Ruins1_05b"], ["WP:RMC-Lever_City_Lemm"]])

    # ---------- marks ----------
    def mark_unlocks(self):
        """Steps that hand over something the rest of the route is built on. The guide brings them back when skipped."""
        milestones = {step["id"]: step for step in STEPS}
        for step in self.steps:
            milestone = milestones.get(step["id"])
            item = (item_of(milestone) if milestone else None) or step["id"]
            abilities = [x for x in milestone["gives"] if not x.startswith(("CHARM:", "ESSENCE"))] if milestone else []
            if not item.endswith("_Stag") and (item in self.world.gives or abilities):
                step["unlock"] = 1

    def mark_bosses(self):
        assert BOSS_STEPS <= {step["id"] for step in self.steps}
        for step in self.steps:
            if step["id"] in BOSS_STEPS or step["id"].startswith("Boss_"):
                step["boss"] = 1

    def mark_optional(self):
        """Steps that the game does not ask for 112%. The rest is tested by "play needed" in tools/sim."""
        enough_essence = any_of([field("dreamOrbs", ESSENCE_FOR_COMPLETION), field("mothDeparted")])
        for step in self.steps:
            if step["id"] in OPTIONAL_STEPS or OPTIONAL_KINDS.match(step["id"]):
                step["optional"] = all_of([])  # always
            elif ESSENCE_ONLY.match(step["id"]):
                step["optional"] = enough_essence
        assert OPTIONAL_STEPS <= {step["id"] for step in self.steps}

    def separate_prices(self):
        for step in self.steps:
            for variant in (step, step.get("alt")):
                if not variant:
                    continue
                price, rest = conditions.split_price(variant.pop("when", None))
                if rest:
                    variant["when"] = rest
                if price:
                    variant["price"] = price

    # ---------- how the save shows what is done or open ----------
    def done_waypoints(self):
        known = {}
        for milestone in STEPS:
            for flag in milestone["gives"]:
                if flag.startswith("WP:") and not flag.startswith("WP:RMC"):
                    known.setdefault(flag[len("WP:") :], self.condition(milestone["done"]))
        for name, field_name in DONE_FIELDS.items():
            assert name in self.world.waypoints, name
            known[name] = field(field_name)
        known["Palace_Atrium_Gates_Opened"] = all_of([field("whitePalaceOrb_2"), field("whitePalaceOrb_3")])
        return known

    def open_barriers(self):
        graph = self.world.graph
        barriers = {name: field(x) for name, x in graph["pd"].items()}
        barriers.update({name: scene_flag(*x) for name, x in graph["sd"].items()})
        barriers.update({progress_gate(target): ["off", x] for (_, target), x in SHUT_BY_PROGRESS.items()})
        barriers["RMC-Opened_Godhome_Roof"] = ["door", 5, "unlocked"]
        barriers["RMC-Opened_Blue_Room_Door"] = field("blueRoomDoorUnlocked")
        barriers["RMC-Switch_Outside_Ancestral_Mound"] = any_of([field("shamanPillar"), field("crossroadsInfected")])
        return barriers

    def foes(self):
        result = {}
        for name, (title, scene, shown_by) in FOES.items():
            assert "Defeated_" + name in self.world.waypoints, name
            if isinstance(shown_by, str):
                done = field(shown_by)
            else:
                assert all(self.world.objects.named(scene, x) for x in shown_by), name
                flags = [scene_flag(scene, x) for x in shown_by]
                done = flags[0] if len(flags) == 1 else all_of(flags)
            result["Defeated_" + name] = dict(name=title, scene=scene, done=done)
            if name in FOE_ON_THE_WAY_OUT:
                result["Defeated_" + name]["exitAfter"] = FOE_ON_THE_WAY_OUT[name]
        return result

    def dive_floors(self):
        used = {flag for edge in self.world.graph["edges"] for flag in edge[2]}
        used |= {flag for step in self.steps for _, flags in step["at"] for flag in flags}
        floors, known = {}, set()
        for waypoint, ways in self.world.waypoints.items():
            if not (waypoint.startswith("Broke_") and "Quake_Floor" in waypoint):
                continue
            name = waypoint[len("Broke_") :].replace("_Quake_Floor", "").replace("Quake_Floor_", "")
            if name not in DIVE_FLOORS:
                assert "WP:" + waypoint not in used, waypoint
                continue
            known.add(name)
            scene = scene_of(ways[0][0][0])
            x, y = self.world.objects.position(scene, DIVE_FLOORS[name])
            floors["WP:" + waypoint] = dict(
                scene=scene,
                text=DIVE_FLOOR_TEXTS.get(name, DIVE_FLOOR_TEXT),
                # The four below Soul Master are right under each other: no arrow for them.
                pos=None if "Soul_Master" in name else [round(x, 1), round(y, 1)],
                done=scene_flag(scene, DIVE_FLOORS[name]),
            )
        assert known == set(DIVE_FLOORS), set(DIVE_FLOORS) - known
        return floors

    # ---------- the map ----------
    def crossings(self):
        """The gates that lead to each other; those that the infection closes ask for a clean Crossroads."""
        pairs = [[*pair, ["CLEAN"]] if set(pair) in CLOSED_BY_INFECTION else pair for pair in self.world.graph["cross"]]
        assert sum(len(pair) == 3 for pair in pairs) == 2 * len(CLOSED_BY_INFECTION)
        return pairs

    def edges(self):
        """The ways inside the rooms; those that shut behind the player ask for a gate that is still open."""
        edges = [
            [*way, [*needs, "WP:" + progress_gate(way[1])] if tuple(way) in SHUT_BY_PROGRESS else needs]
            for *way, needs in self.world.graph["edges"]
        ]
        assert SHUT_BY_PROGRESS.keys() <= {tuple(way) for *way, _ in edges}
        return edges

    def travel_spots(self):
        """Where the stag bells, lifts and trams are in each room."""
        spots = {}
        for name, rooms in load_json(PATHFINDER / "routeCompassOverrides.json").items():
            for scene, path_end in rooms.items():
                found = self.world.objects.ending_with(scene, path_end)
                if found:
                    spots.setdefault(name, {})[scene] = found[0]
        # Some warps have a second name, for the room they are in.
        for source, target, flags in self.world.graph["edges"]:
            if source.startswith("Warp-") and target in spots and not flags:
                spots.setdefault(source, spots[target])
        return spots

    def geo_rocks(self):
        rocks = {}
        for name in self.world.geo_rocks():
            done = conditions.from_tracker(self.world.tracking[name])
            rocks.setdefault(self.world.item_scene(name), []).append([name, done])
        return rocks

    # ---------- all of it ----------
    def build(self):
        self.add_steps()
        self.add_iselda_maps()
        self.open_lemms_gate()
        self.add_flower_goals()
        self.mark_optional()
        self.mark_unlocks()
        self.mark_bosses()
        self.separate_prices()
        graph = self.world.graph
        assert set(EXIT_TEXTS) <= set(graph["pos"])
        rooms = load_json(RANDOMIZER / "Data/rooms.json")
        drawn_as = load_json(MAP_CHANGER / "mappedScenes.json")
        sizes = load_json(MAP_CHANGER / "tileMaps.json")
        return dict(
            foes=self.foes(),
            floors=self.dive_floors(),
            how=EXIT_TEXTS,
            steps=self.steps,
            nodes=graph["nodes"],
            edges=self.edges(),
            cross=self.crossings(),
            pos=graph["pos"],
            wps=self.world.waypoints,
            alias=graph["alias"],
            known=self.done_waypoints(),
            strict=ONLY_WHEN_DONE,
            rmc=self.open_barriers(),
            special=self.travel_spots(),
            rocks=self.geo_rocks(),
            area={name: room.get("TitledArea") or "" for name, room in rooms.items()},
            mapped={name: x["MappedScene"] for name, x in drawn_as.items() if x.get("MappedScene")},
            tile={name: [x["Width"], x["Height"]] for name, x in sizes.items()},
        )


def is_in_game(objects, saved_under, name):
    """Whether a room has this object. Some ids are its whole path, and some bosses are in a scene of their own."""
    if name.startswith(("Shiny Item", "Super Dash Get")):
        return True  # eggs and a few items only appear while the game runs
    scene = SAVED_HERE.get((saved_under, name), saved_under)
    return any(objects.named(room, name.rsplit("/", 1)[-1]) for room in (scene, scene + "_boss"))


def check(guide, objects):
    """Everything the guide asks the save for has to exist, and every step needs a room."""
    asked = [step.get(key) for step in guide["steps"] for key in ("done", "when")]
    asked += [*guide["known"].values(), *guide["rmc"].values(), *(foe["done"] for foe in guide["foes"].values())]
    unknown = {name for condition in asked for name in conditions.fields_in(condition)} - player_data_fields()
    assert not unknown, f"The save has no {unknown}"
    missing = {
        (scene, name)
        for condition in asked
        for scene, name in conditions.objects_in(condition)
        if not is_in_game(objects, scene, name)
    }
    assert not missing, f"There is no {missing}"
    lost = [step["id"] for step in guide["steps"] if step["scene"] not in objects]
    assert not lost, f"These steps are in no room: {lost}"


def main():
    world = World()
    guide = GuideWriter(world, json.loads((OUT / "legs.json").read_text())).build()
    check(guide, world.objects)
    save_guide(guide)
    print(f"guide.json: {len(guide['steps'])} steps, {GUIDE.stat().st_size // 1024} KB")


if __name__ == "__main__":
    main()
