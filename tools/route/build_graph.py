"""Writes out/graph.json: every place in the game, how to get from one to the next, and what that takes.

Most of it comes from the randomizer, whose logic says what each place needs. Where the randomizer is more generous than
the game itself, this script corrects it.
"""

import json
import re
from collections import defaultdict

from common import BENCHWARP, OUT, PATHFINDER, RANDOMIZER, SceneObjects, load_json, scene_of
from logic import ANYWHERE, FLAG, NODE, Logic, parse, replace

# Four ways that the randomizer has no logic for.
MISSING_EDGES = [
    ("Abyss_06_Core", "Abyss_06_Core[top1]", ["WINGS", "LEFTCLAW", "RIGHTCLAW"]),
    ("Uumuu_Arena", "Fungus3_archive_02[top1]", ["WINGS"]),
    ("Uumuu_Arena", "Fungus3_archive_02[top1]", ["LEFTCLAW"]),
    ("White_Palace_09[right1]", "Abyss_05[door_dreamReturn_reality]", ["CHARM:King_Fragment"]),
]

# Walls and gates right behind an entrance that only open from inside the room.
OPENS_FROM_INSIDE = {
    "Crossroads_09[right1]": "RMC-Plank_Brooding_Mawlek",
    "Deepnest_East_02[right1]": "RMC-Plank_Edge_Tram_Exit",
    "Fungus3_47[left1]": "RMC-Plank_Archives_Outer",
    "RestingGrounds_10[left1]": "RMC-Plank_Catacombs_Elevator",
    "Waterways_05[right1]": "RMC-Plank_Dung_Defender",
    "Fungus3_40[right1]": "RMC-Switch_Queen's_Gardens_Stag",
    "Waterways_09[left1]": "RMC-Lever_Waterways_Hwurmp_Arena",
}
SHUT_BEHIND_ENTRANCE = {
    **OPENS_FROM_INSIDE,
    # This floor breaks from above only. The randomizer opens it for whoever comes from below; the game does not.
    "Waterways_02[bot1]": "RMC-Dive_Floor_Flukemarm",
    "Room_Town_Stag_Station[left1]": "RMC-Switch_Dirtmouth_Stag",
}

MISSPELLED_ROOMS = {"Ruins2_15": "Fungus2_15"}  # in the pathfinder's list of levers

STAG = "Can_Stag"
STAG_NEST = "Cliffs_03[door_stagExit]"


def way(nodes, flags=()):
    return [list(nodes), list(flags)]


# Ways that the randomizer leaves out: once the lever above the right orb is hit, it is just inside the room.
MORE_WAYS_TO_WAYPOINTS = {
    "Palace_Right_Lantern_Lit": way(["White_Palace_15[left1]"], ["WP:RMC-Lever_Palace_Right"]),
}

# Locations whose ways are different from what the randomizer says.
CORRECTED_LOCATIONS = {
    # The Last Stag only knows the way to the Stag Nest once the other nine stations are open (Dirtmouth does not
    # count), and nobody gets in on foot.
    "Stag_Nest_Stag": [way([STAG_NEST]), way(["Cliffs_03[right1]"])],
    "Vessel_Fragment-Stag_Nest": [way([STAG_NEST]), way(["Cliffs_03[right1]"])],
    # Its door opens from inside: come by stag.
    "Dirtmouth_Stag": [way(["Room_Town_Stag_Station[door_stagExit]"])],
}


def read_logic():
    """Returns the logic, the save flags of the pathfinder's waypoints, and which of them mean the same as another."""
    places = {x["Name"]: x["logic"] for x in load_json(RANDOMIZER / "Logic/transitions.json")}
    waypoints = set()
    for x in load_json(RANDOMIZER / "Logic/waypoints.json"):
        places[x["name"]] = x["logic"]
        if x.get("Stateless"):
            waypoints.add(x["name"])
    locations = {x["name"]: x["logic"] for x in load_json(RANDOMIZER / "Logic/locations.json")}
    macros = load_json(RANDOMIZER / "Logic/macros.json")
    for name in ("WATERWAYSUNLOCK", "PLEASUREHOUSEUNLOCK", "GODTUNERUNLOCK", "JIJIUNLOCK"):
        macros.pop(name)  # the guide keeps track of simple keys itself

    # The tablet stands in the hallway behind the egg door. The randomizer only asks for the way to that door.
    assert locations["World_Sense"] == "Room_temple[left1] + Opened_Black_Egg_Temple"
    locations["World_Sense"] = "Room_Final_Boss_Atrium[left1]"

    changes = load_json(PATHFINDER / "logicChanges.json")
    player_data, scene_data = {}, {}
    for change in changes:
        for waypoint in change.get("StatelessWaypoints") or []:
            name, kind = waypoint["Name"], waypoint.get("$type", "")
            waypoints.add(name)
            places.setdefault(name, "FALSE")
            if "PlayerData" in kind:
                player_data[name] = waypoint["PlayerDataBool"]
            elif "SceneData" in kind:
                scene_data[name] = [MISSPELLED_ROOMS.get(waypoint["Scene"], waypoint["Scene"]), waypoint["Id"]]
        for group in ("StateWaypoints", "Transitions"):
            for name, text in (change.get(group) or {}).items():
                places.setdefault(name, text)

    logic = Logic(places, locations, macros, waypoints)
    same_as = apply_changes(logic, changes)
    return logic, player_data, scene_data, same_as


def apply_changes(logic, changes):
    """Applies the pathfinder's changes to the randomizer's logic."""
    same_as = {"RMC-Dive_Floor_Lower_Edge": "Broke_Lower_Edge_Quake_Floor"}
    for change in changes:
        for name, text in (change.get("Edits") or {}).items():
            table = logic.table_with(name)
            table[name] = replace(parse(text), "ORIG", table[name])
        for name, substitutions in (change.get("Substitutions") or {}).items():
            table = logic.table_with(name)
            for old, text in substitutions.items():
                table[name] = replace(table[name], old, parse(text))
                if old in logic.waypoints and re.fullmatch(r"RMC-[\w'\-]+", text):
                    same_as[text] = old
    return same_as


# ---------- edges ----------
def edges_from_logic(logic):
    """[from, to, what it takes] for every way into every node."""
    edges = []
    for node in sorted(logic.nodes):
        for parts in logic.ways(logic.places[node]):
            sources = [name for kind, name in parts if kind == NODE]
            flags = sorted(name if kind == FLAG else "REACH:" + name for kind, name in parts if kind != NODE)
            if node in sources:
                continue
            for source in sources:
                edges.append([source, node, flags + ["REACH:" + x for x in sources if x != source]])
    for source, target, flags in MISSING_EDGES:
        assert source in logic.nodes and target in logic.nodes, (source, target)
        edges.append([source, target, flags])
    return edges


def crossings(nodes):
    """[from, to] for every pair of gates that lead to each other."""
    pairs = []
    for gate, info in load_json(RANDOMIZER / "Data/transitions.json").items():
        target = info.get("VanillaTarget")
        if target:
            assert gate in nodes and target in nodes, (gate, target)
            pairs.append([gate, target])
    known = {gate for gate, _ in pairs}
    for door in load_json(BENCHWARP / "doors.json"):
        gate, target = door["Self"], door.get("Target")
        if gate in nodes and target in nodes and gate not in known:
            pairs.append([gate, target])
            known.add(gate)
    return pairs


def correct_edges(edges):
    # The lift to Crystal Peak has to be called from above. The randomizer also knows a trick: Crystal Heart across the
    # whole town and over the lift.
    kept = [e for e in edges if not (e[1] == "Town[right1]" and "RIGHTSUPERDASH" in e[2])]
    assert len(edges) - len(kept) == 2, len(edges) - len(kept)
    for edge in kept:
        if edge[0] in SHUT_BEHIND_ENTRANCE:
            edge[2] = sorted({*edge[2], "WP:" + SHUT_BEHIND_ENTRANCE[edge[0]]})
    return kept


def add_ways_back(edges, pairs, nodes):
    """Some points inside a room can only be entered in the logic. Whoever got in can get out the same way."""
    left_from = {e[0] for e in edges} | {pair[0] for pair in pairs}
    for node in sorted(nodes - left_from):
        if "[" in node or node.startswith(("Can_", "Start", "Bench-", "Left_El", "Right_El")):
            continue
        for source, target, flags in list(edges):
            if target != node:
                continue
            for lock in locks_around(source, node, edges):
                edges.append([node, source, sorted({*flags, *lock})])


def locks_around(gate, node, edges):
    """A gate that the rest of the room only reaches past a wall or lever stays locked from this node too."""
    locks = [
        [flag for flag in flags if flag.startswith("WP:")]
        for source, target, flags in edges
        if target == gate and source != node and scene_of(source) == scene_of(gate)
    ]
    if not locks or [] in locks:
        return [()]
    return sorted({tuple(lock) for lock in locks})


# ---------- waypoints and locations ----------
def split(ways):
    """[nodes to come from, what it takes] for each way."""
    return [
        way(
            sorted(name for kind, name in parts if kind in (NODE, ANYWHERE)),
            sorted(name for kind, name in parts if kind == FLAG),
        )
        for parts in ways
    ]


def shut_from_outside(ways, same_as, waypoint=None):
    """Adds what has to be opened from inside first. A way to the opening itself is dropped if it needs that."""
    result = []
    for nodes, flags in ways:
        locks = {OPENS_FROM_INSIDE[x] for x in nodes if x in OPENS_FROM_INSIDE}
        if waypoint is None or waypoint not in {same_as.get(x) for x in locks}:
            result.append(way(nodes, sorted({*flags, *("WP:" + x for x in locks)})))
    return result


def name_the_station(locations, edges):
    """ "At the stag, with this station open" means getting off there. With the platform in its place, the guide can say
    which station to pick, or that you are there already."""
    platform_of = {
        flags[0]: target
        for source, target, flags in edges
        if source == STAG and target.endswith("[door_stagExit]") and len(flags) == 1 and flags[0].endswith("_Stag")
    }
    for name, ways in locations.items():
        for one in ways:
            if one[0] == [STAG]:
                (one[0],) = ([platform_of[flag]] for flag in one[1] if flag in platform_of)
            assert STAG not in one[0], name


# ---------- positions ----------
def gate_positions(nodes, objects):
    by_name = defaultdict(dict)
    spelling = {scene.lower(): scene for scene in objects.rooms}  # a few names differ in upper and lower case
    for scene, found in objects.rooms.items():
        for path, x, y, _ in found:
            by_name[scene].setdefault(path.rsplit("/", 1)[-1], [x, y])
    positions, missing = {}, []
    for node in sorted(nodes):
        match = re.fullmatch(r"(.+)\[(.+)\]", node)
        if not match:
            continue
        place = by_name.get(spelling.get(match.group(1).lower()), {}).get(match.group(2))
        if place:
            positions[node] = place
        else:
            missing.append(node)
    return positions, missing


def main():
    logic, player_data, scene_data, same_as = read_logic()
    nodes = logic.nodes
    pairs = crossings(nodes)
    edges = correct_edges(edges_from_logic(logic))
    add_ways_back(edges, pairs, nodes)

    waypoints = {
        name: shut_from_outside(split(logic.ways(logic.places[name])), same_as, name) for name in logic.waypoints
    }
    for name, more in MORE_WAYS_TO_WAYPOINTS.items():
        waypoints[name].append(more)
    locations = {
        name: shut_from_outside(split(logic.ways(tree)), same_as)
        for name, tree in logic.locations.items()
        if name not in ("Start", "Egg_Shop")
    }
    for name, ways in CORRECTED_LOCATIONS.items():
        assert name in locations, name
        locations[name] = ways
    assert [STAG, STAG_NEST, ["Stag_Nest_Stag"]] in edges
    edges.append([STAG, STAG_NEST, ["STAGS>8"]])
    name_the_station(locations, edges)

    positions, missing = gate_positions(nodes, SceneObjects())
    graph = dict(
        nodes=sorted(nodes),
        edges=edges,
        cross=pairs,
        waypoints=waypoints,
        locations=locations,
        pos=positions,
        pd=player_data,
        sd=scene_data,
        alias=same_as,
    )
    (OUT / "graph.json").write_text(json.dumps(graph))
    print(f"graph: {len(nodes)} nodes, {len(edges)} edges, {len(pairs)} crossings, {len(locations)} locations")
    print(f"  gates without a position: {', '.join(missing) or 'none'}")
    print(f"  unknown words in the logic: {', '.join(sorted(logic.unknown)) or 'none'}")
    print(f"  locations without a way: {', '.join(n for n, ways in locations.items() if not ways) or 'none'}")


if __name__ == "__main__":
    main()
