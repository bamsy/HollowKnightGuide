"""Adds a small walkable map of every room, for the arrow that shows the way through a room.

Each map has one byte per tile, row by row from the bottom, stored as runs of (value, length) in base64. A byte is the
sum of what is true for the tile:
"""

import base64
import re
from collections import defaultdict
from multiprocessing import Pool

import numpy as np
from common import load_guide, save_guide, scene_of
from game_files import BOX, EDGE, POLYGON, TERRAIN, Room, scene_numbers
from PIL import Image, ImageDraw
from scipy.ndimage import label

TO_THE_RIGHT = 1  # you can pass to the tile on the right,
UP = 2  # to the one above,
RIGHT_ONCE_OPEN = 4  # the same, but only once a gate, wall or floor there is open,
UP_ONCE_OPEN = 8
SPIKES = 16
ACID = 32

PIXELS = 4  # per tile
SEARCH = 14  # pixels around a point

CAN_OPEN = re.compile(
    r"gate|door|one way|break|blocker|collaps|switch|lever|quake|secret|barrier|shut|plank|slide|infected|pillar|grub"
    r"|full_wall|sliding_wall|defender_wall|blizzard_wall|_closed|manhole|egg collider|main_tank|unbroken|backroom mask",
    re.I,
)
COMES_AND_GOES = re.compile(r"elev|lift|stomper", re.I)  # never in the way for good

# What DamageHero calls the kinds of damage
FROM_SPIKES, FROM_ACID = 2, 3


def points_by_room(guide):
    """[(x, y, is an entrance)] of everything the guide may point at."""
    points = defaultdict(list)

    def add(scene, position, is_entrance=False):
        if scene and position:
            points[scene].append((position[0], position[1], is_entrance))

    for node, position in guide["pos"].items():
        add(scene_of(node), position, True)
    for step in guide["steps"]:
        for variant in (step, step.get("alt") or {}):
            add(variant.get("scene"), variant.get("pos"))
    for spots in guide["special"].values():
        for scene, position in spots.items():
            add(scene, position)
    for scene, obstacles in guide["blocks"].items():
        for item in obstacles["items"]:
            add(scene, item["pos"])
    for floor in guide["floors"].values():
        add(floor["scene"], floor["pos"])
    return points


def read_lines(scene):
    """The lines of a room: walls, what can open, spikes, acid."""
    room = Room(scene, colliders=(EDGE, POLYGON, BOX), scripts=("DamageHero",))
    damage = {script.owner: script.integer(36) for script in room.scripts["DamageHero"]}
    walls, openings, spikes, acid = [], [], [], []
    for kind, collider in room.colliders:
        owner = collider["m_GameObject"]["m_PathID"]
        if owner not in room.objects or not collider.get("m_Enabled", 1) or not room.is_active(owner):
            continue
        if damage.get(owner, 0) >= FROM_SPIKES:
            lines = acid if damage[owner] == FROM_ACID else spikes
        elif room.objects[owner]["m_Layer"] != TERRAIN or collider.get("m_IsTrigger"):
            continue
        else:
            names = room.names(owner)
            if any(COMES_AND_GOES.search(name) for name in names):
                continue
            lines = openings if any(CAN_OPEN.search(name) for name in names) else walls
        lines += room.outlines(kind, collider)
    return walls, openings, spikes, acid


class Grid:
    """Draws lines and works on the result. Pictures are arrays of rows from the bottom up."""

    def __init__(self, width, height):
        self.width, self.height = width, height

    def draw(self, lines, fill=False):
        image = Image.new("L", (self.width * PIXELS, self.height * PIXELS), 0)
        draw = ImageDraw.Draw(image)
        for line in lines:
            corners = [(x * PIXELS, y * PIXELS) for x, y in line]
            if fill and len(corners) > 2:
                draw.polygon(corners, fill=1)
            else:
                draw.line(corners, fill=1, width=2)
        return np.array(image, dtype=bool)

    def by_tile(self, picture):
        """The same picture as [row, pixel row, column, pixel column]."""
        return picture.reshape(self.height, PIXELS, self.width, PIXELS)

    def tiles_with(self, lines):
        return self.by_tile(self.draw(lines, fill=True)).any((1, 3))

    def reachable(self, free, points):
        """The free pixels that are connected to any of the points."""
        parts, _ = label(free)
        height, width = free.shape
        kept = set()
        for x, y, is_entrance in sorted(points, key=lambda point: -point[2]):  # entrances first
            column = min(max(int(x * PIXELS), 2), width - 3)
            row = min(max(int(y * PIXELS), 2), height - 3)
            top, left = max(row - SEARCH, 0), max(column - SEARCH, 0)
            rows, columns = np.nonzero(free[top : row + SEARCH + 1, left : column + SEARCH + 1])
            if not len(rows):
                continue
            found = parts[rows + top, columns + left]
            distance = np.maximum(abs(rows + top - row), abs(columns + left - column))
            # A spot at the edge of a wall belongs to the side you can get to, not to a hollow inside the wall.
            if not is_entrance and (np.isin(found, list(kept)) & (distance <= 3 * PIXELS)).any():
                continue
            kept.add(int(found[np.argmin(distance)]))
        return np.isin(parts, list(kept))

    def without_leaks(self, free):
        """Of a tile that a wall cuts in two, keeps the bigger part, so that no way leads through the wall."""
        free = free.copy()
        count = self.by_tile(free).sum((1, 3))
        for row, column in zip(*np.nonzero((count > 0) & (count < PIXELS * PIXELS))):
            tile = free[row * PIXELS : (row + 1) * PIXELS, column * PIXELS : (column + 1) * PIXELS]
            keep_biggest_part(tile)
        return free

    def passages(self, free):
        """Whether you can pass from each tile to the right [..., 0] and up [..., 1]."""
        tiles = self.by_tile(self.without_leaks(free))
        result = np.zeros((self.height, self.width, 2), bool)
        result[:, :-1, 0] = (tiles[:, :, :-1, PIXELS - 1] & tiles[:, :, 1:, 0]).any(1)
        result[:-1, :, 1] = (tiles[:-1, PIXELS - 1, :, :] & tiles[1:, 0, :, :]).any(-1)
        return result


def keep_biggest_part(tile):
    left = {(int(row), int(column)) for row, column in zip(*np.nonzero(tile))}
    biggest = set()
    while left:
        todo = [left.pop()]
        part = set(todo)
        while todo:
            row, column = todo.pop()
            for pixel in ((row + 1, column), (row - 1, column), (row, column + 1), (row, column - 1)):
                if pixel in left:
                    left.remove(pixel)
                    part.add(pixel)
                    todo.append(pixel)
        if len(part) > len(biggest):
            biggest = part
    tile[:] = False
    for pixel in biggest:
        tile[pixel] = True


def make_map(job):
    scene, (width, height), points = job
    walls, openings, spikes, acid = read_lines(scene)
    if not walls:
        return scene, None
    grid = Grid(width, height)
    opened = grid.reachable(~grid.draw(walls), points)
    shut = opened & ~grid.draw(openings)
    when_open, when_shut = grid.passages(opened), grid.passages(shut)
    ever, once_open = when_open | when_shut, when_open & ~when_shut
    tiles = ever[:, :, 0] * TO_THE_RIGHT + ever[:, :, 1] * UP
    tiles += once_open[:, :, 0] * RIGHT_ONCE_OPEN + once_open[:, :, 1] * UP_ONCE_OPEN
    for lines, bit in ((spikes, SPIKES), (acid, ACID)):
        if lines:
            tiles = tiles | grid.tiles_with(lines) * bit
    return scene, [width, height, pack(tiles.astype("uint8"))]


def pack(tiles):
    values = tiles.ravel()
    starts = np.r_[0, np.flatnonzero(np.diff(values)) + 1]
    lengths = np.diff(np.r_[starts, len(values)])
    runs = bytearray()
    for value, length in zip(values[starts], lengths):
        while length > 0:
            part = min(int(length), 255)
            runs += bytes((int(value), part))
            length -= part
    return base64.b64encode(bytes(runs)).decode()


def main():
    guide = load_guide()
    points = points_by_room(guide)
    jobs = [
        (scene, tuple(size), points[scene])
        for scene, size in guide["tile"].items()
        if points.get(scene) and scene in scene_numbers()
    ]
    jobs.sort(key=lambda job: -job[1][0] * job[1][1])  # the big ones first, so that no core is left with one at the end
    with Pool() as pool:
        maps = pool.map(make_map, jobs, chunksize=1)
    guide["ways"] = {scene: room_map for scene, room_map in sorted(maps, key=lambda x: x[0]) if room_map}
    save_guide(guide)
    kilobytes = sum(len(x[2]) for x in guide["ways"].values()) // 1024
    print(f"room maps: {len(guide['ways'])} of {len(guide['tile'])} rooms, {kilobytes} KB")


if __name__ == "__main__":
    main()
