"""Everything known about the items and steps: where they are, how to get there and what they give."""

import json
import re

from common import BENCHWARP, ITEM_CHANGER, MAP_CHANGER, OUT, SceneObjects, load_json, scene_of
from milestones import STEPS

# Collected by hand-written steps, or nothing to collect.
NOT_AUTOMATIC = re.compile(
    r"^(Geo_Rock|Soul_Totem|Lore_|Lifeblood_Cocoon|Sly|Iselda|Salubra$|Leg_Eater$|Seer|Grubfather|Unbreakable"
    r"|Dream_Wielder|Boss_Geo-(Gruz|Crystal_G|Enraged|Vengefly_King)|Grimmkin)"
)


def _both_sides(ability):
    return ["LEFT" + ability, "RIGHT" + ability]


# Points of the logic that are not named after their room
ROOM_OF_POINT = {"Uumuu_Arena": "Fungus3_archive_02"}

# What the items give, in the words of the logic
GIVES = {
    "Vengeful_Spirit": ["FIREBALL", "SPELLS"],
    "Shade_Soul": ["FIREBALL", "SPELLS"],
    "Desolate_Dive": ["QUAKE", "SPELLS"],
    "Descending_Dark": ["QUAKE", "SPELLS"],
    "Howling_Wraiths": ["SCREAM", "SPELLS"],
    "Abyss_Shriek": ["SCREAM", "SPELLS"],
    "Mothwing_Cloak": _both_sides("DASH"),
    "Shade_Cloak": _both_sides("DASH"),
    "Mantis_Claw": _both_sides("CLAW"),
    "Crystal_Heart": _both_sides("SUPERDASH"),
    "Monarch_Wings": ["WINGS"],
    "Isma's_Tear": ["ACID"],
    "Dream_Nail": ["DREAMNAIL"],
    "Lurien": ["DREAMER"],
    "Monomon": ["DREAMER"],
    "Herrah": ["DREAMER"],
    "King's_Brand": ["King's_Brand"],
    "Love_Key": ["Love_Key"],
    "Tram_Pass": ["TRAM"],
    "Cyclone_Slash": ["Cyclone_Slash"],
    "Dash_Slash": ["Dash_Slash"],
    "Great_Slash": ["Great_Slash"],
    "Shopkeeper's_Key": ["SHOPKEY"],
    "Grimmchild": ["CHARM:Grimmchild", "Grimmchild"],
    "Void_Heart": ["CHARM:Void_Heart"],
    "City_Crest": ["CREST"],
    "King_Fragment": ["CHARM:Kingsoul", "CHARM:King_Fragment"],
    "Spore_Shroom": ["CHARM:Spore_Shroom"],
    "Defender's_Crest": ["CHARM:Defender's_Crest"],
    "Glowing_Womb": ["CHARM:Glowing_Womb"],
}


def _station_gives(name):
    if name == "Dirtmouth_Stag":  # the game does not count this one
        return [name, "WP:RMC-Switch_Dirtmouth_Stag"]
    return [name] if name == "Stag_Nest_Stag" else [name, "STAGS"]


def with_apostrophes(name):
    """The item list leaves out some apostrophes that the locations have."""
    for plain, right in (("Kingdoms_E", "Kingdom's_E"), ("Queens_G", "Queen's_G"), ("Spirits_G", "Spirits'_G")):
        name = name.replace(plain, right)
    return name


class World:
    def __init__(self):
        self.graph = json.loads((OUT / "graph.json").read_text())
        self.objects = SceneObjects()
        self.ways = self.graph["locations"]  # how to get to each item
        self.waypoints = self.graph["waypoints"]
        self.gates = self.graph["pos"]
        self.tracking = load_json(MAP_CHANGER / "trackingItems.json")  # how the save shows an item is collected
        self._places = {
            name: self._place(x["SceneName"], x.get("WorldPosition"))
            for name, x in load_json(MAP_CHANGER / "locations.json").items()
        }
        self.benches = self._add_benches()
        self._sell_resting_grounds_map()
        # The list has the tablet at the wrong end of the hallway.
        tablet = self.objects.position("Room_Final_Boss_Atrium", "Tut_tablet_top")
        self._places["World_Sense"] = (self._places["World_Sense"][0], tablet)

        self.gives = {**GIVES, **{x: _station_gives(x) for x in self._places if x.endswith("_Stag")}}
        self.essence = {
            with_apostrophes(name): item.get("amount") or 0
            for name, item in load_json(ITEM_CHANGER / "items.json").items()
            if name.startswith(("Whispering_Root-", "Boss_Essence-"))
        }
        taken = {item_of(step) for step in STEPS}
        self.automatic = [
            name
            for name in self._places
            if (name in self.tracking or name in self.benches)
            and name not in taken
            and not NOT_AUTOMATIC.match(name)
            and self.ways.get(name)
        ]

    @staticmethod
    def _place(scene, position):
        return scene, [position["X"], position["Y"]] if position else None

    def _add_benches(self):
        """The game keeps no list of benches, so the mod remembers where you sat."""
        benches = {}
        for bench in load_json(BENCHWARP / "benches.json"):
            scene, plain_name = bench["sceneName"], bench["name"].replace(" ", "_")
            name = f"Bench-{bench['areaName']}_{plain_name}"
            title = f"{bench['areaName']} {bench['name']}"
            if name not in self.graph["nodes"]:
                name, title = "Bench-" + plain_name, bench["name"]
            ways = [
                [[source], flags]
                for source, target, flags in self.graph["edges"]
                if target == name and not source.startswith("Bench-")
            ]
            self.ways[name] = ways or [[[x], []] for x in self.graph["nodes"] if x.startswith(scene + "[")]
            assert self.ways[name], name
            self._places[name] = (scene, self.objects.position(scene, bench["respawnMarker"]))
            benches[name] = dict(title=title, scene=scene, costs_geo="Toll" in bench["name"])
        assert len(benches) == len({x["scene"] for x in benches.values()}) == 49
        return benches

    def _sell_resting_grounds_map(self):
        """Cornifer never sells this one, he only leaves his card. Iselda has it once you have been there."""
        self.ways["Resting_Grounds_Map"] = [[["Room_mapper[left1]"], []]]
        self._places["Resting_Grounds_Map"] = ("Room_mapper", self.iselda)

    @property
    def iselda(self):
        return self.objects.position("Room_mapper", "Figurehead Relic Dealer")

    # ---------- items ----------
    def item_scene(self, name):
        return self._places[name][0]

    def item_position(self, name):
        return self._places[name][1]

    def geo_rocks(self):
        return [x for x in self._places if x.startswith("Geo_Rock") and x in self.tracking]

    # ---------- hand-written steps ----------
    def step_ways(self, step):
        """How to get to a step: [nodes to come from, what it takes] for each way."""
        kind, name = step["where"].split(":", 1)
        if kind == "g":
            return [[[node], []] for node in name.split("|")]
        return self.waypoints[name] if kind == "wp" else self.ways[name]

    def step_position(self, step):
        """The object to point at, the item, or else the first gate the step can be reached by."""
        if step["target"]:
            return self.objects.position(*step["target"])
        item = item_of(step)
        if item in self._places:
            return self.item_position(item)
        ways = self.step_ways(step)
        return self.gates.get(ways[0][0][0]) if ways and ways[0][0] else None

    def step_scene(self, step):
        if step["target"]:
            return step["target"][0]
        item = item_of(step)
        if item in self._places:
            return self.item_scene(item)
        rooms = (ROOM_OF_POINT.get(x, scene_of(x)) for sources, _ in self.step_ways(step) for x in sources)
        return next(room for room in rooms if room in self.objects)

    def step_gives(self, step):
        gives = list(step["gives"])
        return gives + [flag for flag in self.gives.get(item_of(step), []) if flag not in gives]


def item_of(step):
    """The item a step is about, or None."""
    kind, name = step["where"].split(":", 1)
    return name if kind == "loc" else None
