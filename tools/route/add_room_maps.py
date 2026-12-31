"""Adds a small walkable map of every room, for the arrow that shows the way through a room.

Each map has one byte per tile, row by row from the bottom, stored as runs of (value, length) in base64. A byte is the
sum of what is true for the tile, see below.

Next to the map is a list of what can be shut: where it opens from, a short line that tells whether it is still there,
and the passages it shuts. A passage is a number: the tile times 2, plus 1 for the way up.
"""

import base64
from collections import defaultdict
from multiprocessing import Pool

import numpy as np
from common import load_guide, save_guide, scene_of
from game_files import BOX, EDGE, POLYGON, TERRAIN, Room, scene_numbers
from openings import COMES_AND_GOES, Openings, find_probe
from PIL import Image, ImageDraw
from scipy.ndimage import label

TO_THE_RIGHT = 1  # you can pass to the tile on the right,
UP = 2  # to the one above,
SPIKES = 4
ACID = 8

PIXELS = 4  # per tile
SEARCH = 14  # pixels around a point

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
    """What is in a room: walls, things that can open as (kind, where from, lines), spikes, acid. The rest are lines."""
    room = Room(scene, colliders=(EDGE, POLYGON, BOX), scripts=("DamageHero", "PlayMakerFSM"))
    openings = Openings(room)
    damage = {script.owner: script.integer(36) for script in room.scripts["DamageHero"]}
    walls, can_open, spikes, acid = [], [], [], []
    for kind, collider in room.colliders:
        owner = collider["m_GameObject"]["m_PathID"]
        if owner not in room.objects or not collider.get("m_Enabled", 1) or not room.is_active(owner):
            continue
        lines = room.outlines(kind, collider)
        if damage.get(owner, 0) >= FROM_SPIKES:
            (acid if damage[owner] == FROM_ACID else spikes).extend(lines)
        elif room.objects[owner]["m_Layer"] != TERRAIN or collider.get("m_IsTrigger"):
            continue
        elif any(COMES_AND_GOES.search(name) for name in room.names(owner)):
            continue
        elif openings.can_open(owner):
            can_open.append((kind, openings.opens_from(owner, lines), lines))
        else:
            walls += [(kind, line) for line in lines]
    return walls, can_open, spikes, acid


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
    walls, can_open, spikes, acid = read_lines(scene)
    if not walls:
        return scene, None
    grid = Grid(width, height)
    free = grid.reachable(~grid.draw([line for _, line in walls]), points)
    passages = grid.passages(free)
    tiles = passages[:, :, 0] * TO_THE_RIGHT + passages[:, :, 1] * UP
    for lines, bit in ((spikes, SPIKES), (acid, ACID)):
        if lines:
            tiles = tiles | grid.tiles_with(lines) * bit
    openings = [x for x in (describe(grid, free, passages, walls, can_open, i) for i in range(len(can_open))) if x]
    return scene, [width, height, pack(tiles.astype("uint8")), openings]


def describe(grid, free, passages, walls, can_open, index):
    """The entry for something that can be shut, or None when it is not in the way of anything."""
    kind, opens_from, lines = can_open[index]
    shuts = np.flatnonzero(passages & ~grid.passages(free & ~grid.draw(lines)))
    if not len(shuts):
        return None
    others = [(x[0], line) for i, x in enumerate(can_open) if i != index for line in x[2]]
    probe = find_probe(kind, lines, walls + others) or find_probe(kind, lines, walls)
    return [opens_from, probe, [int(x) for x in shuts]]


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
