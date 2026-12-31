"""Conditions on the save. guide.json has them as lists, see docs/how-it-works.md."""

import json
import re


def field(name, value=1):
    """A field of the save is true, or at least this number."""
    return ["pd", name, value]


# Some rooms were cut in two while the game was made. A few objects are still saved under the name of the other half.
SAVED_UNDER = {
    ("Deepnest_26b", "Shiny Item"): "Deepnest_26",
    ("Ruins1_05c", "Ruins Lever 2"): "Ruins1_05",
    ("Ruins1_05c", "Shiny Item"): "Ruins1_05",
    ("Ruins1_31b", "Battle Scene v2"): "Ruins1_31",
    ("Ruins1_31b", "Ruins Lever"): "Ruins1_31",
}


def scene_flag(scene, name):
    """An object in a room is used up."""
    return ["sd", SAVED_UNDER.get((scene, name), scene), name]


def all_of(conditions):
    return ["all", conditions]


def any_of(conditions):
    different = [x for number, x in enumerate(conditions) if x not in conditions[:number]]
    return ["any", different] if len(different) > 1 else different[0]


def from_tracker(item):
    """A condition of MapChanger's list of items."""
    kind = item["$type"].split(",")[0].rsplit(".", 1)[-1]
    if kind == "PdBoolTrackingItem":
        return field(item["PdBoolName"])
    if kind == "PdIntTrackingItem":
        return field(item["PdIntName"], item["PdIntValue"])
    if kind == "PdListTrackingItem":
        return ["in", item["PdListName"], item["SceneName"]]
    if kind == "SdTrackingItem":
        return scene_flag(item["SceneName"], item["Id"])
    parts = [from_tracker(x) for x in item["TrackingItems"]]
    return any_of(parts) if kind.startswith("Union") else all_of(parts)


def parse(text, item_collected):
    """The conditions of milestones.py. `item_collected` gives the condition for an item."""
    if not text:
        return None
    if "|" in text:
        return any_of([parse(part, item_collected) for part in text.split("|")])
    if "&" in text:
        return all_of([parse(part, item_collected) for part in text.split("&")])
    if text == "manual":
        return ["manual"]
    if text.startswith("geo>="):
        return field("geo", int(text[len("geo>=") :]))
    kind, name = text.split(":", 1)
    if kind == "pd":
        number = re.fullmatch(r"(\w+)>=(\d+)", name)
        return field(number.group(1), int(number.group(2))) if number else field(name)
    if kind == "off":
        return ["off", name]
    if kind == "loc":
        return item_collected(name)
    if kind == "door":
        door, state = name.split(".")
        return ["door", int(door), state]
    if kind == "statues":
        return ["statues", int(name)]
    raise ValueError(text)


def split_price(condition):
    """(geo, the rest of the condition). A purchase can wait for geo, the other conditions cannot."""
    if not condition:
        return 0, None
    kind = condition[0]
    if condition[:2] == ["pd", "geo"]:
        return condition[2], None
    if kind == "any" and all(part[0] == "all" for part in condition[1]):
        parts = [split_price(part) for part in condition[1]]
        price = parts[0][0]
        if price and all(other == price for other, _ in parts):
            return price, any_of([rest for _, rest in parts])
    if kind != "all":
        assert "geo" not in json.dumps(condition), condition
        return 0, condition
    parts = [split_price(part) for part in condition[1]]
    rest = [part for _, part in parts if part]
    return max(price for price, _ in parts), all_of(rest) if len(rest) > 1 else rest[0] if rest else None


def objects_in(condition):
    """The (room, object) of everything in a room that a condition looks at."""
    if not condition:
        return
    if condition[0] in ("any", "all"):
        for part in condition[1]:
            yield from objects_in(part)
    elif condition[0] == "loc":
        yield from objects_in(condition[2])
    elif condition[0] == "sd":
        yield condition[1], condition[2]


def fields_in(condition):
    """The names of all fields of the save that a condition looks at."""
    if not condition:
        return
    if condition[0] in ("any", "all"):
        for part in condition[1]:
            yield from fields_in(part)
    elif condition[0] == "loc":
        yield from fields_in(condition[2])
    elif condition[0] in ("pd", "in", "off") and condition[1] != "@benches":
        yield condition[1]
