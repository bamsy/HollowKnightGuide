"""Checks that the steps can be done in their order, and measures the way between everything at every stage.

Stage k is the moment before step k. The result goes to out/stages.pkl for place_items.py.
"""

import pickle
import sys
from collections import Counter
from functools import partial
from multiprocessing import Pool

import numpy as np
from common import OUT
from milestones import STEPS
from network import Network
from scipy.sparse.csgraph import dijkstra
from world import World

# A step may give these several times, or their use is up to the player, so they do not count before it is done.
NOT_YET_DURING_STEP = ("FLAME", "SIMPLE_KEY", "DREAMNAIL")


def owned_before_each_step(world):
    """What the player has before each step, and at the end."""
    owned, stages = Counter(), []
    for step in STEPS:
        stages.append(dict(owned))
        owned.update(world.step_gives(step))
        if step["gives"].count("FLAME"):
            owned["FLAMES"] += 1
    return stages + [dict(owned)]


def explore_stages(network, owned):
    """Walks through the steps. Returns the open edges and the reachable places of each stage."""
    stages, waypoints = [], set()
    place = network.number["Tutorial_01"]
    for k, step in enumerate(STEPS):
        during = Counter(owned[k])
        during.update(x for x in step["gives"] if not x.startswith("CHARM") and x not in NOT_YET_DURING_STEP)
        matrix, reached, waypoints = network.explore(during, place, waypoints)
        stages.append((matrix, reached))
        place = network.number["M:" + step["id"]]
    matrix, reached, _ = network.explore(owned[-1], place, waypoints)
    return stages + [(matrix, reached)]


def seconds_between(places, matrix):
    return dijkstra(matrix, indices=places)[:, places].astype("float32")


def fight_is_possible(network, step, flag, owned, reached):
    """Whether the player has what a fight takes before the step, not just because of it."""

    def has(need):
        if need in step["gives"] or need == flag:
            return True
        if need.startswith("WP:"):
            is_errand = need in ("WP:Can_Replenish_Geo", "WP:Can_Visit_Lemm")
            return is_errand or owned.get(need, 0) > 0 or need not in network.given_by_steps
        return network.has(need, owned, set())

    ways = network.world.waypoints[flag[len("WP:") :]]
    if not ways:
        return True  # a switch that only the save knows about: the logic cannot say what it takes
    return any(
        all(network.number[node] in reached for node in nodes) and all(has(need) for need in needs)
        for nodes, needs in ways
    )


def problems(network, owned, stages):
    for k, step in enumerate(STEPS):
        reached = stages[k][1]
        if network.number["M:" + step["id"]] not in reached:
            yield f"step {k} {step['id']} cannot be reached: {network.world.step_ways(step)[:3]}"
        for flag in step["gives"]:
            if flag.startswith("WP:") and not fight_is_possible(network, step, flag, owned[k], reached):
                yield f"step {k} {step['id']} is not possible yet: {flag}"
    for name in network.world.automatic:
        if network.number["I:" + name] not in stages[-1][1]:
            yield f"{name} can never be reached"


def places_without_return(network, stages):
    """Reachable places from where there is no way to Dirtmouth, even at the end."""
    back = dijkstra(stages[-1][0].T.tocsr(), indices=[network.number["Town"]])[0]
    names = list(network.number)
    return sorted(names[i] for i in set.union(*(reached for _, reached in stages)) if not np.isfinite(back[i]))


def main():
    network = Network(World())
    owned = owned_before_each_step(network.world)
    stages = explore_stages(network, owned)
    found = list(problems(network, owned, stages))
    print(*found, sep="\n", end="\n" if found else "")
    print(f"{len(STEPS)} steps in order, {len(network.items)} items to fit in, {len(found)} problems")
    print(f"  no way back to Dirtmouth from: {', '.join(places_without_return(network, stages)) or 'nowhere'}")

    places = [network.number[name] for name in network.steps + network.items]
    with Pool() as pool:
        seconds = pool.map(partial(seconds_between, places), [matrix for matrix, _ in stages], chunksize=4)
    with open(OUT / "stages.pkl", "wb") as file:
        pickle.dump(seconds, file)
    sys.exit(bool(found))


if __name__ == "__main__":
    main()
