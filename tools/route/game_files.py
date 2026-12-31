"""Reads rooms out of the game's own files."""

import functools
import math
import struct
from collections import defaultdict

import UnityPy
from common import GAME

DATA = GAME / "hollow_knight_Data"
TERRAIN = 8  # the layer of everything solid

BOX, POLYGON, EDGE, CIRCLE = "BoxCollider2D", "PolygonCollider2D", "EdgeCollider2D", "CircleCollider2D"


@functools.lru_cache(None)
def scene_numbers():
    """The number of the file each room is in, by the room's name."""
    for item in UnityPy.load(str(DATA / "globalgamemanagers")).objects:
        if item.type.name == "BuildSettings":
            scenes = item.read_typetree()["scenes"]
            return {path.rsplit("/", 1)[-1][: -len(".unity")]: i for i, path in enumerate(scenes)}
    raise RuntimeError(f"No list of rooms in {DATA}")


@functools.lru_cache(None)
def script_ids(class_name):
    """The numbers by which rooms refer to one of the game's scripts. A few are listed more than once."""
    numbers = [
        item.path_id
        for item in UnityPy.load(str(DATA / "globalgamemanagers.assets")).objects
        if item.type.name == "MonoScript" and item.read_typetree()["m_ClassName"] == class_name
    ]
    if not numbers:
        raise KeyError(class_name)
    return numbers


class Script:
    """A script on an object. Unity does not store the names of its fields, so they are read by their place."""

    def __init__(self, data):
        self.data = data
        self.owner = struct.unpack_from("<q", data, 4)[0]
        self.kind = struct.unpack_from("<q", data, 20)[0]

    def integer(self, offset):
        return struct.unpack_from("<i", self.data, offset)[0]

    def long(self, offset):
        return struct.unpack_from("<q", self.data, offset)[0]

    def machine_name(self):
        """The name of the state machine, for a PlayMakerFSM."""
        return self.data[52 : 52 + self.integer(48)].decode()


class Room:
    """The objects of a room. They are known by a number, called `owner` here."""

    def __init__(self, name, colliders=(), scripts=()):
        """`colliders` and `scripts` say which kinds are wanted; the rest is left out."""
        self.name = name
        self.objects = {}
        self.colliders = []
        self.scripts = defaultdict(list)
        self._transforms = {}
        wanted_scripts = {number: name for name in scripts for number in script_ids(name)}

        for item in UnityPy.load(str(DATA / f"level{scene_numbers()[name]}")).objects:
            kind = item.type.name
            if kind == "GameObject":
                self.objects[item.path_id] = item.read_typetree()
            elif kind in ("Transform", "RectTransform"):
                self._transforms[item.path_id] = item.read_typetree()
            elif kind in colliders:
                self.colliders.append((kind, item.read_typetree()))
            elif kind == "MonoBehaviour" and wanted_scripts:
                script = Script(item.get_raw_data())
                if script.kind in wanted_scripts:
                    self.scripts[wanted_scripts[script.kind]].append(script)
        self._transform_of = {t["m_GameObject"]["m_PathID"]: number for number, t in self._transforms.items()}

    def owners(self):
        """Every object that has a place in the room."""
        return self._transform_of.keys()

    def _upwards(self, owner):
        """The transforms of an object and of everything it is inside of."""
        number = self._transform_of.get(owner)
        while number in self._transforms:
            transform = self._transforms[number]
            yield transform
            number = transform["m_Father"]["m_PathID"]

    def family(self, owner):
        """The numbers of an object and of everything it is inside of."""
        return [t["m_GameObject"]["m_PathID"] for t in self._upwards(owner)]

    def names(self, owner):
        return [self.objects[x]["m_Name"] if x in self.objects else "?" for x in self.family(owner)]

    def is_active(self, owner):
        return all(self.objects[x]["m_IsActive"] for x in self.family(owner))

    def to_world(self, owner, x=0.0, y=0.0):
        """Turns a place inside an object into a place in the room."""
        for transform in self._upwards(owner):
            scale, turn, place = (transform[k] for k in ("m_LocalScale", "m_LocalRotation", "m_LocalPosition"))
            x, y = x * scale["x"], y * scale["y"]
            is_flat = abs(turn["x"]) < 0.01 and abs(turn["y"]) < 0.01
            angle = 2 * math.atan2(turn["z"], turn["w"]) if is_flat else 0
            if abs(angle) > 1e-4:
                x, y = x * math.cos(angle) - y * math.sin(angle), x * math.sin(angle) + y * math.cos(angle)
            x, y = x + place["x"], y + place["y"]
        return x, y

    def outlines(self, kind, collider):
        """The lines a collider is made of, each one a list of points in the room."""
        if kind == EDGE:
            lines = [[(p["x"], p["y"]) for p in collider["m_Points"]]]
        elif kind == POLYGON:
            lines = [[(p["x"], p["y"]) for p in path + path[:1]] for path in collider["m_Points"]["m_Paths"] if path]
        else:
            if kind == BOX:
                a, b = collider["m_Size"]["x"] / 2, collider["m_Size"]["y"] / 2
            else:
                a = b = collider["m_Radius"]
            lines = [[(-a, -b), (a, -b), (a, b), (-a, b), (-a, -b)]]
        owner, offset = collider["m_GameObject"]["m_PathID"], collider["m_Offset"]
        return [[self.to_world(owner, x + offset["x"], y + offset["y"]) for x, y in line] for line in lines]
