"""The map as numbers: what can be reached with which abilities, and how long it takes."""

import re

from milestones import STEPS
from scipy.sparse import csr_matrix

WALKING_SPEED = 8.3  # units per second
UNKNOWN_WALK = 4.0  # seconds, when a place has no position
STAG_RIDE = 10.0
RING_BELL = 3.0
CROSS_GATE = 2.5
STAG = "Can_Stag"


def walk(start, end):
    if not start or not end:
        return UNKNOWN_WALK
    return 0.4 + (abs(start[0] - end[0]) + abs(start[1] - end[1])) / WALKING_SPEED


class Network:
    """Numbers for all nodes, steps and items, and the edges between them."""

    def __init__(self, world):
        self.world = world
        self.steps = ["M:" + step["id"] for step in STEPS]
        self.items = ["I:" + name for name in world.automatic]
        names = world.graph["nodes"] + self.steps + self.items
        self.number = {name: i for i, name in enumerate(names)}
        # Fights and switches that count only once their step is done, however easy they would be to reach
        self.given_by_steps = {flag for step in STEPS for flag in step["gives"] if flag.startswith("WP:")}
        self.edges = []
        self._add_edges()

    def _add_edges(self):
        gates = self.world.gates
        for source, target, flags in self.world.graph["edges"]:
            if source == STAG:
                seconds = STAG_RIDE
            elif target == STAG:
                seconds = RING_BELL
            else:
                seconds = walk(gates.get(source), gates.get(target))
            self._add(source, target, seconds, flags)
        for source, target in self.world.graph["cross"]:
            self._add(source, target, CROSS_GATE, [])
        for step in STEPS:
            position = self.world.step_position(step)
            self._add_there_and_back("M:" + step["id"], position, self.world.step_ways(step))
        for name in self.world.automatic:
            self._add_there_and_back("I:" + name, self.world.item_position(name), self.world.ways[name])

    def _add(self, source, target, seconds, flags):
        self.edges.append((self.number[source], self.number[target], seconds, flags))

    def _add_there_and_back(self, name, position, ways):
        for nodes, flags in ways:
            for node in nodes:
                seconds = walk(self.world.gates.get(node), position)
                self._add(node, name, seconds, flags)
                self._add(name, node, seconds, [])

    def has(self, flag, owned, waypoints):
        """Whether something the logic asks for is there. `owned` counts abilities, `waypoints` are things done."""
        if flag.startswith("WP:"):
            if owned.get(flag, 0) > 0:
                return True
            return flag not in self.given_by_steps and flag[3:] in waypoints
        if flag.startswith("REACH:"):
            return True
        more_than = re.match(r"(.+)>(\d+)$", flag)
        if more_than:
            return owned.get(more_than.group(1), 0) > int(more_than.group(2))
        return owned.get(flag, 0) > 0

    def explore(self, owned, start, waypoints=()):
        """What can be reached from a place with these abilities.

        Reaching places opens others, so this repeats until nothing new opens. Returns the open edges as a matrix of
        seconds, the reachable numbers, and everything that got done on the way.
        """
        waypoints = set(waypoints)
        while True:
            open_edges = {}
            for source, target, seconds, flags in self.edges:
                if all(self.has(flag, owned, waypoints) for flag in flags):
                    targets = open_edges.setdefault(source, {})
                    targets[target] = min(seconds, targets.get(target, float("inf")))
            reached = {start}
            todo = [start]
            while todo:
                for target in open_edges.get(todo.pop(), ()):
                    if target not in reached:
                        reached.add(target)
                        todo.append(target)
            more = self._waypoints_within(reached, owned, waypoints)
            if more == waypoints:
                return self._matrix(open_edges), reached, waypoints
            waypoints = more

    def _waypoints_within(self, reached, owned, waypoints):
        done = set(waypoints)
        for name, ways in self.world.waypoints.items():
            if any(
                all(self.number[node] in reached for node in nodes)
                and all(self.has(flag, owned, waypoints) for flag in flags)
                for nodes, flags in ways
            ):
                done.add(name)
        if self.number["Crossroads_49b[right1]"] in reached:
            done.add("RMC-Activated_Left_Elevator")
        for name, same in self.world.graph["alias"].items():
            if same in done or owned.get("WP:" + same, 0):
                done.add(name)
        for name in [*self.world.graph["pd"], *self.world.graph["sd"]]:
            if name.startswith("RMC-Defeated_") and owned.get("WP:" + name[len("RMC-") :], 0):
                done.add(name)
        return done

    def _matrix(self, open_edges):
        rows, columns, seconds = [], [], []
        for source, targets in open_edges.items():
            for target, time in targets.items():
                rows.append(source)
                columns.append(target)
                seconds.append(time)
        size = len(self.number)
        return csr_matrix((seconds, (rows, columns)), shape=(size, size))
