"""Fits every item in between the steps where it costs the least extra walking. Writes out/legs.json.

Leg k is the way to step k, with the items picked up on it in their order. The last leg comes after all steps.
Usage: place_items.py [--list]
"""

import json
import pickle
import sys

import numpy as np
from common import OUT
from milestones import STEPS
from world import World, item_of

NUMBER_OF = {step["id"]: k for k, step in enumerate(STEPS)}
IMPOSSIBLE = 1e17

# Picking something up one step later counts like this many seconds of walking, so things come early.
SECONDS_PER_STEP = 0.5
PASSES = 8

# Items that another step needs, and the last step they may come before
NEEDED_FOR = {
    "Mask_Shard-Deepnest": "Howling_Wraiths",
    "Pale_Ore-Basin": "nail2",
    "Pale_Ore-Crystal_Peak": "nail4",
}
NOT_BEFORE = {
    "Resting_Grounds_Map": "seer1",
    "Mask_Shard-Deepnest": "mantis_lords",  # the drop to it has no way back until they are beaten
}
AFTER_GODHOME = (
    "Arcane_Egg-Birthplace",
    "Bench-Godhome_Atrium",
    "Bench-Godhome_Roof",
    "Bench-Hall_of_Gods",
)


def latest_leg(item):
    if item.startswith(("Grub-", "Mimic")):
        return NUMBER_OF["grubs_all"]
    if item.startswith(("Whispering_Root", "Boss_Essence")):
        return NUMBER_OF["seer_final"]
    if item in NEEDED_FOR:
        return NUMBER_OF[NEEDED_FOR[item]]
    if item.endswith("_Stag"):
        return NUMBER_OF["Stag_Nest_Stag"]
    return len(STEPS) if item in AFTER_GODHOME else NUMBER_OF["colo3"]


def earliest_leg(item):
    return NUMBER_OF[NOT_BEFORE[item]] + 1 if item in NOT_BEFORE else 1


class Plan:
    """Steps and items are numbers here: the steps first, then the items."""

    def __init__(self, items, seconds):
        self.items = items
        self.seconds = seconds  # for each stage, the time from everything to everything
        self.legs = [[] for _ in seconds]

    def number(self, item):
        return len(STEPS) + self.items.index(item)

    def name(self, number):
        return self.items[number - len(STEPS)]

    def named_legs(self):
        return [[self.name(i) for i in leg] for leg in self.legs]

    def stops(self, k):
        """The previous step, the items and the step of a leg."""
        return [k - 1 if k else None, *self.legs[k], k if k < len(STEPS) else None]

    def detour(self, k, before, number, after):
        """The extra seconds for going past something between two stops of a leg."""
        time = self.seconds[k]
        if before is None:
            there = 0 if after is not None else IMPOSSIBLE
        else:
            there = float(time[before, number])
        onwards = float(time[number, after]) if after is not None else 0
        direct = float(time[before, after]) if before is not None and after is not None else 0
        return there + onwards - direct

    def best_spot(self, k, number):
        """(extra seconds, place in the leg) where something fits in best."""
        stops = self.stops(k)
        best = (float("inf"), None)
        for i, (before, after) in enumerate(zip(stops, stops[1:])):
            extra = self.detour(k, before, number, after)
            if extra < best[0]:
                best = (extra, i)
        return best

    def best_leg(self, item, number):
        """(leg, place in the leg) for an item."""
        best, spot = float("inf"), None
        for k in range(earliest_leg(item), min(latest_leg(item), len(self.legs) - 1) + 1):
            extra, i = self.best_spot(k, number)
            if not np.isfinite(extra) or extra >= IMPOSSIBLE:
                continue
            cost = max(extra, 0) + SECONDS_PER_STEP * k
            if cost < best:
                best, spot = cost, (k, i)
        assert spot, f"{item} does not fit in anywhere"
        return spot

    def place_all(self):
        for item in self.items:
            number = self.number(item)
            k, i = self.best_leg(item, number)
            self.legs[k].insert(i, number)

    def improve(self):
        """Takes out every item once and puts it where it fits best now. Returns how many moved."""
        moved = 0
        for item in self.items:
            number = self.number(item)
            old = next((k, leg.index(number)) for k, leg in enumerate(self.legs) if number in leg)
            self.legs[old[0]].remove(number)
            k, i = self.best_leg(item, number)
            self.legs[k].insert(i, number)
            moved += (k, i) != old
        for k, leg in enumerate(self.legs):
            for _ in range(3 if k else 0):
                for number in list(leg):
                    leg.remove(number)
                    leg.insert(self.best_spot(k, number)[1], number)
        return moved

    def total(self):
        seconds = 0
        for k in range(len(self.legs)):
            stops = [x for x in self.stops(k) if x is not None]
            seconds += sum(float(self.seconds[k][a, b]) for a, b in zip(stops, stops[1:]))
        return seconds


def print_essence(world, legs):
    """The Essence there is by the time the Seer asks for it. Ghosts and enemies give a little more."""
    essence = 0
    for k, leg in enumerate(legs):
        essence += sum(world.essence.get(item, 0) for item in leg)
        if k < len(STEPS):
            essence += world.essence.get(item_of(STEPS[k]), 0)
            if STEPS[k]["id"] in ("awoken", "seer_final"):
                print(f"  Essence before {STEPS[k]['id']}: {essence}")


def main():
    world = World()
    with open(OUT / "stages.pkl", "rb") as file:
        plan = Plan(world.automatic, pickle.load(file))
    plan.place_all()
    total = plan.total()
    print(f"first draft: {total / 60:.1f} minutes of walking")
    for i in range(PASSES):
        moved, before = plan.improve(), total
        total = plan.total()
        print(f"pass {i + 1}: moved {moved}, {total / 60:.1f} minutes")
        if not moved or (i and before - total < 1):
            break

    legs = plan.named_legs()
    print_essence(world, legs)
    (OUT / "legs.json").write_text(json.dumps(legs))
    if "--list" in sys.argv:
        for k, leg in enumerate(legs):
            print("".join(f"    {item}\n" for item in leg), end="")
            if k < len(STEPS):
                print(f"{k} {STEPS[k]['id']}")


if __name__ == "__main__":
    main()
