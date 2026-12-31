"""How the walls, floors and gates of a room open, from which side, and how to see whether one is still shut."""

import re

from game_files import BOX, EDGE, POLYGON

CAN_OPEN = re.compile(
    r"gate|door|one way|break|blocker|collaps|switch|lever|quake|secret|barrier|shut|plank|slide|infected|pillar|grub"
    r"|full_wall|sliding_wall|defender_wall|blizzard_wall|_closed|manhole|egg collider|main_tank|unbroken|backroom mask",
    re.I,
)
# Never in the way for good. (A "Breakable Wall Ruin Lift" is a wall, though.)
COMES_AND_GOES = re.compile(r"elev|(?<!Wall Ruin )lift|stomper", re.I)

# Where the player has to be to open something. RoomMap.cs knows the same names.
ANY_SIDE = "any"
LEFT, RIGHT, ABOVE, BELOW = "left", "right", "above", "below"
DIVE = "dive"  # from above, with Desolate Dive
ELSEWHERE = "elsewhere"  # a lever, a fight, the story: nothing to be done at the spot itself

# The game runs these objects by state machines. Their names tell how something opens.
ONE_SIDED = "break_floor"  # walls too, whatever it is called
OPENS_FROM = {
    "breakable_wall_v2": ANY_SIDE,
    "Spell Destroy": ANY_SIDE,  # planks
    "Bottle Control": ANY_SIDE,  # grubs
    "Pillar": ANY_SIDE,  # wax in the Hive
    "Chest Control": ANY_SIDE,  # one of them plugs a shaft
    "quake_floor": DIVE,
    "Detect Quake": DIVE,
    "collapse small": ABOVE,  # gives way under the player
    "collapse tute": ABOVE,
}
# These have no state machine at all.
OPENS_FROM_BY_NAME = {"Tute Door": ANY_SIDE, "Plank Solid": ANY_SIDE}


def side_of(zone, centre):
    """On which side of something a spot is."""
    across, up = zone[0] - centre[0], zone[1] - centre[1]
    if abs(across) > abs(up):
        return RIGHT if across > 0 else LEFT
    return ABOVE if up > 0 else BELOW


def middle(lines):
    points = [point for line in lines for point in line]
    return [(min(p[i] for p in points) + max(p[i] for p in points)) / 2 for i in (0, 1)]


class Openings:
    """Tells for each collider of a room how the thing it belongs to opens."""

    def __init__(self, room):
        """The room has to be read with its boxes, polygons and PlayMakerFSM scripts."""
        self.room = room
        self.machines = {}
        for script in room.scripts["PlayMakerFSM"]:
            self.machines.setdefault(script.owner, set()).add(script.machine_name())
        self.hit_zones = {
            collider["m_GameObject"]["m_PathID"]: middle(room.outlines(kind, collider))
            for kind, collider in room.colliders
            if kind in (BOX, POLYGON)
            and collider.get("m_IsTrigger")
            and ONE_SIDED in self.machines.get(collider["m_GameObject"]["m_PathID"], ())
        }

    def can_open(self, owner):
        machines = set().union(*(self.machines.get(x, ()) for x in self.room.family(owner)))
        return not machines.isdisjoint(OPENS_FROM) or any(CAN_OPEN.search(x) for x in self.room.names(owner))

    def opens_from(self, owner, lines):
        """One of the names above. `lines` are the outlines of the collider."""
        for member, name in zip(self.room.family(owner), self.room.names(owner)):
            machines = self.machines.get(member, ())
            if ONE_SIDED in machines and member in self.hit_zones:
                return side_of(self.hit_zones[member], middle(lines))
            for known, side in OPENS_FROM.items():
                if known in machines:
                    return side
            for start, side in OPENS_FROM_BY_NAME.items():
                if name.startswith(start):
                    return side
        return ELSEWHERE


# ---------- is it still shut? ----------
OUTSIDE, INSIDE = 0.3, 0.1  # how far a probe starts and ends from the edge it crosses


def is_inside(point, outline):
    x, y = point
    inside = False
    for (x1, y1), (x2, y2) in zip(outline, outline[1:]):
        if (y1 > y) != (y2 > y) and x < (x2 - x1) * (y - y1) / (y2 - y1) + x1:
            inside = not inside
    return inside


def crosses(start, end, line):
    across, up = end[0] - start[0], end[1] - start[1]
    for (x1, y1), (x2, y2) in zip(line, line[1:]):
        area = across * (y2 - y1) - up * (x2 - x1)
        if abs(area) < 1e-9:
            continue
        along_probe = ((x1 - start[0]) * (y2 - y1) - (y1 - start[1]) * (x2 - x1)) / area
        along_line = ((x1 - start[0]) * up - (y1 - start[1]) * across) / area
        if 0 <= along_probe <= 1 and 0 <= along_line <= 1:
            return True
    return False


def is_seen(probe, kind, line):
    """Whether the game finds this collider on a probe. It does not see what a probe starts inside of."""
    start, end = probe
    return crosses(start, end, line) and (kind == EDGE or not is_inside(start, line))


def find_probe(kind, lines, others):
    """A short line that meets this collider and nothing else: once it meets nothing, the way is open.

    `others` are the (kind, line) of everything else that is solid in the room.
    """
    for part in (0.5, 0.3, 0.7, 0.15, 0.85, 0.05, 0.95):
        for line in lines:
            for (x1, y1), (x2, y2) in zip(line, line[1:]):
                length = ((x2 - x1) ** 2 + (y2 - y1) ** 2) ** 0.5
                if length < 0.2:
                    continue
                x, y = x1 + (x2 - x1) * part, y1 + (y2 - y1) * part
                for sign in (1, -1):
                    right, up = sign * (y2 - y1) / length, -sign * (x2 - x1) / length
                    start = x + right * OUTSIDE, y + up * OUTSIDE
                    probe = start, (x - right * INSIDE, y - up * INSIDE)
                    if is_seen(probe, kind, line) and not any(is_seen(probe, *other) for other in others):
                        return [round(value, 2) for point in probe for value in point]
    return None
