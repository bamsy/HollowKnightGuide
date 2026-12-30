"""Checks that everything milestones.py refers to exists in the game."""

import json
import re
import sys
from collections import Counter

from common import OUT, SceneObjects, player_data_fields
from milestones import STEPS


def problems():
    graph = json.loads((OUT / "graph.json").read_text())
    objects, fields = SceneObjects(), player_data_fields()
    places = dict(g=set(graph["nodes"]), wp=graph["waypoints"], loc=graph["locations"])

    for name, count in Counter(step["id"] for step in STEPS).items():
        if count > 1:
            yield f"{name} is there {count} times"
    for step in STEPS:
        kind, names = step["where"].split(":", 1)
        for name in names.split("|") if kind == "g" else [names]:
            if name not in places[kind]:
                yield f"{step['id']}: there is no {kind}:{name}"
        if step["target"] and not objects.named(*step["target"]):
            yield f"{step['id']}: there is no {step['target'][1]} in {step['target'][0]}"
        for field in re.findall(r"(?:pd|off):(\w+)", step["done"] + " " + step["when"]):
            if field not in fields:
                yield f"{step['id']}: the save has no {field}"


def main():
    found = list(problems())
    print(*found, sep="\n", end="\n" if found else "")
    print(f"{len(STEPS)} milestones, {len(found)} problems")
    sys.exit(bool(found))


if __name__ == "__main__":
    main()
