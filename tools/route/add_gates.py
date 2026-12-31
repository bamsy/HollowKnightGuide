"""Adds what stands between two places in a room while it is still shut: gates with their switch, and walls that break.

Draws each room from the game's files with everything shut, looks which places are cut off from each other, and which
gates and walls have to open to connect them.
"""

import itertools
import re
from collections import defaultdict
from multiprocessing import Pool

import numpy as np
from common import SceneObjects, load_guide, save_guide, scene_of
from conditions import any_of, field, scene_flag
from game_files import BOX, EDGE, POLYGON, TERRAIN, Room, scene_numbers
from openings import ABOVE, BELOW, CAN_OPEN, COMES_AND_GOES, middle, side_of
from PIL import Image, ImageDraw
from scipy.ndimage import label

PIXELS = 4  # per unit of the room

# room -> switch -> the gates it opens. These are the names of the game's own objects.
SWITCHES = {
    "Crossroads_03": {"Toll Gate Switch": ["Toll Gate 1", "Toll Gate"]},
    "Deepnest_26": {"Ruins Lever": ["Ruins Gate Iron"]},
    "Crossroads_06": {"Gate Switch": ["Raising Pillar"]},
    "Deepnest_26b": {"Ruins Lever Remade": ["Toll Gate"]},
    "Fungus1_22": {"Gate Switch": ["Metal Gate"]},
    "Fungus2_01": {"Ruins Lever": ["Ruins Gate Iron"]},
    "Fungus2_04": {"Mantis Lever": ["Mantis Gate"], "Mantis Lever (1)": ["Mantis Gate (1)"]},
    "Fungus2_14": {"Mantis Lever": ["Mantis Gate"], "Mantis Lever (1)": ["Mantis Gate F"]},
    "Fungus2_15": {
        "Mantis Lever": ["Mantis Gate"],
        "Mantis Lever (1)": ["Mantis Gate (1)"],
        "Mantis Lever (2)": ["Mantis Gate (2)"],
        "Mantis Lever (3)": ["Mantis Gate (3)"],
        "Mantis Lever (4)": ["Mantis Gate (4)"],
    },
    "Fungus2_18": {"Mantis Lever": ["Mantis Gate"]},
    "Fungus3_04": {"Ruins Lever": ["Garden Slide Floor"]},
    "Fungus3_05": {"Gate Switch": ["Metal Gate v2"]},
    "Fungus3_40": {"Gate Switch": ["royal_garden_slide_door (1)"]},
    "Fungus3_44": {"Ruins Lever": ["Metal Gate v2"]},
    "Mines_03": {"Mines Lever": ["Ruins Gate Iron"]},
    "Mines_04": {"Mines Lever": ["Ruins Gate Iron"]},
    "Mines_19": {"Mines Lever New": ["Metal Gate v2"]},
    "Mines_20": {
        "Mines Lever": ["Ruins Gate Iron"],
        "Mines Lever (1)": ["Metal Gate v2"],
        "Mines Lever (2)": ["Metal Gate v2 (1)"],
    },
    "Mines_37": {"Mines Lever (3)": ["Ruins Gate Iron (1)"], "Mines Lever New": ["Ruins Gate Iron (2)"]},
    "RestingGrounds_06": {"Gate Switch": ["Resting Grounds Slide Floor"]},
    "Room_Town_Stag_Station": {"Gate Switch": ["Station Door"]},
    "Ruins1_05": {"Ruins Lever": ["Ruins Gate 4"]},
    "Ruins1_05b": {"Ruins Lever 1": ["Ruins Gate 1"]},
    "Ruins1_05c": {
        "Ruins Lever 2": ["Ruins Gate 2"],
        "Ruins Lever 3": ["Ruins Gate 3a", "Ruins Gate 3b", "Ruins Gate 3c"],
    },
    "Ruins1_17": {"Ruins Lever": ["Ruins Gate"]},
    "Ruins1_18": {"Ruins Lever": ["Ruins Gate"]},
    "Ruins1_23": {"Ruins Lever (1)": ["Ruins Gate"], "Ruins Lever": ["Ruins Gate Iron"]},
    "Ruins1_25": {"Ruins Lever": ["Ruins Gate"]},
    "Ruins1_27": {"Ruins Lever": ["Ruins Gate"]},
    "Ruins1_30": {"Ruins Lever": ["Ruins Gate"]},
    "Ruins1_31b": {"Ruins Lever": ["Ruins Gate"]},
    "Ruins1_32": {"Ruins Lever (1)": ["Ruins Gate 2"], "Ruins Lever": ["Ruins Gate"]},
    "Ruins2_01": {"Ruins Lever (1)": ["Ruins Gate 2"], "Ruins Lever": ["Ruins Gate 1"]},
    "Ruins2_11_b": {"Ruins Lever": ["Ruins Gate", "Ruins Gate (1)"]},
    "Waterways_09": {"Ruins Lever": ["Waterways Gate"]},
    "White_Palace_03_hub": {"WP Lever": ["WP Switch Gate"]},
    "White_Palace_12": {"WP Lever": ["WP Switch Gate", "WP Switch Gate (1)"]},
    "White_Palace_15": {"WP Lever": ["WP Switch Gate", "WP Switch Gate (1)"]},
    "White_Palace_17": {"WP Lever": ["WP Switch Gate"]},
}

# Switches that need no words from the guide: what they open is a step of its own, a way it asks the save for, or out
# of reach.
OTHER_SWITCHES = {
    "Abyss_Lighthouse_room": ["Ruins Lever"],
    "Mines_19": ["Mines Lever"],
    "Mines_37": ["Mines Lever (4)"],
    "RestingGrounds_09": ["Ruins Lever"],
    "Ruins_House_03": ["Ruins Lever"],
    "Town": ["Mines Lever"],
    "White_Palace_02": ["White Palace Orb Lever"],
    "White_Palace_14": ["White Palace Orb Lever"],
    "White_Palace_15": ["White Palace Orb Lever"],
}
SWITCH_NAME = re.compile(r"(Mantis|Mines|Ruins|WP|White Palace Orb) Lever\b|Gate Switch")

# The game remembers most switches and walls by room and object. These it remembers by a field of the save instead...
SWITCH_FIELDS = {
    ("Room_Town_Stag_Station", "Gate Switch"): "openedTownBuilding",
    ("Fungus3_40", "Gate Switch"): "openedGardensStagStation",
    ("Deepnest_26b", "Ruins Lever Remade"): "deepnest26b_switch",
    ("Ruins1_05c", "Ruins Lever 3"): "ruins1_5_tripleDoor",
    ("Waterways_09", "Ruins Lever"): "waterwaysGate",
}
# ... and these by both, or a field of the save opens them as well.
ALSO_OPEN_BY = {
    "Crossroads_06": "crossroadsInfected",
    "Crossroads_09": "crossroadsMawlekWall",
    "Deepnest_East_02": "outskirtsWall",
    "Fungus3_47": "oneWayArchive",
    "RestingGrounds_10": "restingGroundsCryptWall",
    "Waterways_05": "dungDefenderWallBroken",
}

SWITCH_TEXT = "A gate shuts the way. Hit the switch to open it."
WALL_TEXT = "This wall looks solid, but it breaks. Hit it with your nail."
FLOOR_TEXT = "This floor breaks. Hit it with your nail."
CEILING_TEXT = "The ceiling breaks here. Hit it from below with your nail."
SPECIAL_TEXTS = {
    ("Fungus3_05", "Gate Switch"): "The gate at this exit is shut. Its switch is in the tunnel underneath: just before"
    " the gate go left, follow the tunnel down and back to the right, and hit the switch.",
    ("Deepnest_31", "Breakable Wall"): "The wall on the left side of this shaft breaks: hit it with your nail. The long"
    " tunnel behind it is the way round.",
    ("Deepnest_31", "Breakable Wall (1)"): "This wall breaks too: hit it with your nail and go on.",
    (
        "Fungus1_28",
        "Chest",
    ): "Open this chest: the ground under it gives way, and you drop down to where you want to go.",
    # This one only gives way to an enemy: it looks for the tag the big bees carry while they charge.
    ("Hive_04", "Hive Break Wall"): "Your nail cannot break this wall. Stand by it, let the big bee charge at you and"
    " jump away: the bee smashes the wall.",
}

# Everything else that can open counts as open here.
BREAKABLE = re.compile(
    r"^(Break Floor|Breakable Wall|One Way Wall|Break Wall|Hive Break Wall|Chest)"
    r"( Waterways| grimm| Ruin Lift| \d)?( \(\d\))?$"
)

# Two gates with a machine on either side. Paying at one of them opens both. Room -> machine -> the entrances it is for.
TOLLS = {
    "Fungus1_31": {"Toll Gate Machine": ["right1", "top1"], "Toll Gate Machine (1)": ["bot1"]},
    "Mines_33": {"Toll Gate Machine": ["left1"], "Toll Gate Machine (1)": ["right1"]},
}
TOLL_TEXT = "A toll gate shuts the way. Pay at this machine to open it."

TRAP_ROOM, TRAP_ENTRANCE = "Deepnest_Spider_Town", "Deepnest_Spider_Town[left1]"
TRAP = dict(
    text="Sit down on this bench. It is a trap, but being caught is the only way in. (The floor of the cell you wake up"
    " in gives way.)",
    pos=[47.0, 58.5],
    done=["pd", "spiderCapture", 1],
)

# Entrances behind something that has to be open already for the player to come from there
COMES_FROM_BEHIND = {"Crossroads_06[left1]", "RestingGrounds_06[top1]", "Ruins1_31b[right1]"}

# What has to be opened is a pair of its kind and its name.
SWITCH, WALL = "s", "w"


def mean(values):
    values = list(values)
    return sum(values) / len(values)


class ShutRoom:
    """A room with its gates and breakable walls, each of which can be drawn shut or open."""

    def __init__(self, name, places, size):
        """`places` are the entrances and the spots of the steps, by name."""
        room = Room(name, colliders=(EDGE, POLYGON, BOX))
        self.name = name
        self.places = places
        self.solid = []
        self.lines = defaultdict(list)  # of each thing that can be shut
        self.hit_zones = {}
        self._sides = {}
        self._read(room)
        switches = {(SWITCH, switch): self._position(room, switch) for switch in SWITCHES.get(name, {})}
        self.centres = {
            key: (mean(x for line in lines for x, _ in line), mean(y for line in lines for _, y in line))
            for key, lines in self.lines.items()
        }
        self.centres.update(switches)
        self.points = {**places, **switches, **{k: v for k, v in self.hit_zones.items() if k in self.lines}}
        self.size = size or [int(max(p[i] for line in self.solid for p in line)) + 1 for i in (0, 1)]

    def _position(self, room, name):
        return next(room.to_world(x) for x, item in room.objects.items() if item["m_Name"] == name)

    def _read(self, room):
        switch_of = {gate: switch for switch, gates in SWITCHES.get(self.name, {}).items() for gate in gates}
        for kind, collider in room.colliders:
            owner = collider["m_GameObject"]["m_PathID"]
            if owner not in room.objects or not room.is_active(owner):
                continue
            item = room.objects[owner]
            if collider.get("m_IsTrigger"):
                # One-way walls and floors only take hits in a zone on one side of them.
                if kind in (BOX, POLYGON) and BREAKABLE.match(item["m_Name"]):
                    self.hit_zones[WALL, item["m_Name"]] = middle(room.outlines(kind, collider))
                continue
            if item["m_Layer"] != TERRAIN or not collider.get("m_Enabled", 1):
                continue
            names, outlines = room.names(owner), room.outlines(kind, collider)
            if any(COMES_AND_GOES.search(x) for x in names):
                continue
            gates = [(SWITCH, switch_of[x]) for x in names if x in switch_of]
            walls = [(WALL, x) for x in names if BREAKABLE.match(x)]
            if gates or walls:
                self.lines[(gates or walls)[0]] += outlines
            elif not any(CAN_OPEN.search(x) for x in names):
                self.solid += outlines

    # ---------- what is connected ----------
    def sides(self, shut):
        """A number for each point: the same one for points that are connected while these things are shut."""
        shut = frozenset(shut)
        if shut not in self._sides:
            self._sides[shut] = self._draw(shut)
        return self._sides[shut]

    def _draw(self, shut):
        width, height = (x * PIXELS for x in self.size)
        image = Image.new("L", (width, height), 0)
        draw = ImageDraw.Draw(image)
        for line in self.solid + [line for key in shut for line in self.lines[key]]:
            draw.line([(x * PIXELS, height - y * PIXELS) for x, y in line], fill=1, width=2)
        free = np.array(image) == 0
        numbers, _ = label(free)
        result = {}
        for key, (x, y) in self.points.items():
            spot = self._free_spot(free, x, y)
            result[key] = -1 if spot is None else int(numbers[spot])
        return result

    @staticmethod
    def _free_spot(free, x, y):
        """The free pixel closest to a point, since gates and items often touch a wall."""
        height, width = free.shape
        column = min(max(int(x * PIXELS), 2), width - 3)
        row = min(max(int(height - y * PIXELS), 2), height - 3)
        for distance in range(14):
            for dx in range(-distance, distance + 1):
                for dy in range(-distance, distance + 1):
                    if max(abs(dx), abs(dy)) != distance:
                        continue
                    if 0 <= column + dx < width and 0 <= row + dy < height and free[row + dy, column + dx]:
                        return row + dy, column + dx
        return None

    def order_from(self, start, needed):
        """An order in which these can be opened coming from a place, or None."""
        left, opened = list(needed), []
        while left:
            sides = self.sides(set(self.lines) - set(opened))
            following = next((x for x in left if x not in sides or sides[x] == sides[start]), None)
            if following is None:
                return None
            left.remove(following)
            opened.append(following)
        return opened

    def ways_between(self, start, end):
        """The smallest sets of things to open on the way between two places, each in an order that works."""
        ways = []
        for count in (1, 2, 3):
            for needed in itertools.combinations(sorted(self.lines), count):
                if any(set(smaller) <= set(needed) for smaller in ways):
                    continue
                sides = self.sides(set(self.lines) - set(needed))
                order = self.order_from(start, needed) if sides[start] == sides[end] else None
                if order:
                    ways.append(order)
        return ways

    def all_ways(self):
        """
        {(start, end): ways} for all places that are cut off from each other now but not for good. Without any ways, it
        only opens from the other side.
        """
        shut, opened = self.sides(self.lines), self.sides(())
        return {
            (start, end): self.ways_between(start, end)
            for start in self.places
            if start[0] != "#" or start.startswith("#Bench-")
            for end in self.places
            if start != end and shut[start] != shut[end] and opened[start] == opened[end]
        }

    # ---------- for the guide ----------
    def describe(self, key):
        """The entry in guide.json for something that has to be opened."""
        kind, name = key
        x, y = self.centres[key]
        if kind == SWITCH:
            text = SPECIAL_TEXTS.get((self.name, name), SWITCH_TEXT)
        else:
            text = SPECIAL_TEXTS.get((self.name, name)) or self._wall_text(key)
        done = scene_flag(self.name, name)
        if (self.name, name) in SWITCH_FIELDS:
            done = field(SWITCH_FIELDS[self.name, name])
        elif self.name in ALSO_OPEN_BY and name in ("One Way Wall", "Break Floor 1", "Gate Switch"):
            done = any_of([done, field(ALSO_OPEN_BY[self.name])])
        return dict(text=text, pos=[round(x, 1), round(y, 1)], done=done)

    def _wall_text(self, key):
        """The side it can be hit from tells a wall from a floor and a ceiling."""
        if key not in self.hit_zones:
            return FLOOR_TEXT if "Floor" in key[1] else WALL_TEXT
        return {ABOVE: FLOOR_TEXT, BELOW: CEILING_TEXT}.get(side_of(self.hit_zones[key], self.centres[key]), WALL_TEXT)


def read(job):
    room = ShutRoom(*job)
    if not room.lines:
        return None
    ways = room.all_ways()
    return room.name, ways, {key: room.describe(key) for key in room.lines}


class Locks:
    """What the guide's own ways ask for between two places in a room."""

    def __init__(self, guide):
        self.gates = guide["pos"]
        self.edges = defaultdict(list)
        for source, target, flags in guide["edges"]:
            self.edges[source].append((target, self._barriers(flags)))
        for step in guide["steps"]:
            for nodes, flags in step["at"]:
                for node in nodes:
                    self.edges[node].append(("#" + step["id"], self._barriers(flags)))

    @staticmethod
    def _barriers(flags):
        return frozenset(flag[len("WP:") :] for flag in flags if flag.startswith("WP:"))

    def within(self, scene, start):
        """The fewest barriers on the way from a place to every other one in the room."""
        fewest, todo = {start: frozenset()}, [start]
        while todo:
            place = todo.pop(0)
            for target, barriers in self.edges[place]:
                if self._leaves(scene, target):
                    continue
                needed = fewest[place] | barriers
                if target not in fewest or len(needed) < len(fewest[target]):
                    fewest[target] = needed
                    todo.append(target)
        return fewest

    def _leaves(self, scene, target):
        if target[0] == "#" or scene_of(target) == scene:
            return False
        return target in self.gates or target == "Can_Stag" or "Elevator" in target


def places_by_room(guide):
    """The entrances of each room and the spots of its steps. Steps start with #."""
    places = defaultdict(dict)
    for node, position in guide["pos"].items():
        places[scene_of(node)][node] = position
    for step in guide["steps"]:
        if step.get("pos") and step.get("scene"):
            places[step["scene"]]["#" + step["id"]] = step["pos"]
    return places


def first_nodes(guide):
    """A node to start from for every step."""
    nodes = {}
    for step in guide["steps"]:
        node = next((sources[0] for sources, _ in step["at"] if sources), None)
        if node:
            nodes["#" + step["id"]] = node
    return nodes


def obstacles_of(scene, ways, described, locks, node_of):
    """The entry for a room in guide.json, or None."""
    items, numbers, result = [], {}, {}
    for (start, end), possible in ways.items():
        node = node_of.get(start) if start[0] == "#" else start
        barriers = locks.within(scene, node).get(end) if node else None
        if barriers is None:
            continue
        if any(re.search("Plank|Wall", x) for x in barriers):  # breaks from the other side: the guide waits for it
            possible = [way for way in possible if not any(kind == WALL for kind, _ in way)]
        if not possible:
            if not barriers and start not in COMES_FROM_BEHIND:
                print(f"  {start} -> {end}: this only opens from the other side, and the guide does not know")
            continue
        for key in itertools.chain(*possible):
            if key not in numbers:
                numbers[key] = len(items)
                items.append(described[key])
        source = "bench" if start[0] == "#" else start
        result.setdefault(source, {})[end] = [[numbers[key] for key in way] for way in possible]
    return dict(items=items, ways=result) if result else None


def everything_from(entrance, places):
    """The ways of a room where one thing is in the way from this entrance to all places."""
    return {entrance: {place: [[0]] for place in places if place != entrance}}


def tolls_of(scene, places, objects):
    """The entry for a room of TOLLS. The two gates are between the entrances of one machine and all others."""
    machines = TOLLS[scene]
    paid = any_of([scene_flag(scene, machine) for machine in machines])
    items, ways = [], {}
    for number, (machine, entrances) in enumerate(machines.items()):
        items.append(dict(text=TOLL_TEXT, pos=objects.position(scene, machine), done=paid))
        same_side = {f"{scene}[{x}]" for x in entrances}
        for entrance in same_side:
            ways[entrance] = {place: [[number]] for place in places if place not in same_side}
    return dict(items=items, ways=ways)


def check_switches(objects):
    """A switch that nobody told the guide about would leave the player in front of a shut gate."""
    for scene, things in objects.rooms.items():
        switches = {path.rsplit("/", 1)[-1] for path, *_ in things if SWITCH_NAME.search(path.rsplit("/", 1)[-1])}
        known = [*SWITCHES.get(scene, ()), *TOLLS.get(scene, ()), *OTHER_SWITCHES.get(scene, ())]
        assert switches <= {*known}, f"{scene} has a switch the guide does not know: {switches - {*known}}"


def main():
    guide, objects = load_guide(), SceneObjects()
    check_switches(objects)
    locks, node_of = Locks(guide), first_nodes(guide)
    rooms_with_places = places_by_room(guide)
    jobs = [
        (scene, places, guide["tile"].get(scene))
        for scene, places in sorted(rooms_with_places.items())
        if scene in scene_numbers()
    ]
    with Pool() as pool:
        rooms = [x for x in pool.map(read, jobs, chunksize=2) if x]
    found = {scene: obstacles_of(scene, ways, described, locks, node_of) for scene, ways, described in rooms}
    guide["blocks"] = {scene: x for scene, x in found.items() if x}
    by_hand = {scene: tolls_of(scene, rooms_with_places[scene], objects) for scene in TOLLS}
    by_hand[TRAP_ROOM] = dict(items=[TRAP], ways=everything_from(TRAP_ENTRANCE, rooms_with_places[TRAP_ROOM]))
    for scene, entry in by_hand.items():
        assert scene not in guide["blocks"], scene
        guide["blocks"][scene] = entry
    save_guide(guide)
    items = [item for x in guide["blocks"].values() for item in x["items"]]
    plain = sum(item["text"] in (WALL_TEXT, FLOOR_TEXT, CEILING_TEXT) for item in items)
    print(f"gates: {len(items)} in {len(guide['blocks'])} rooms, {plain} of them walls and floors that break")


if __name__ == "__main__":
    main()
