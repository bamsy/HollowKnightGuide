"""Where things are, and small helpers that every script here uses."""

import json
import os
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = ROOT / "tools" / "work"
SOURCES = WORK / "src"  # the projects that setup.sh fetches
OUT = WORK / "out"
GUIDE = ROOT / "src" / "Data" / "guide.json"

GAME = Path(os.environ.get("HK_DIR") or Path.home() / ".local/share/Steam/steamapps/common/Hollow Knight")

RANDOMIZER = SOURCES / "RandomizerMod/RandomizerMod/Resources"
MAP_CHANGER = SOURCES / "MapChanger/MapChanger/Resources"
PATHFINDER = SOURCES / "RandoMapCore/RandoMapCore/Resources/Pathfinder"
ITEM_CHANGER = SOURCES / "HollowKnight.ItemChanger/ItemChanger/Resources"
BENCHWARP = SOURCES / "HollowKnight.BenchwarpMod/Benchwarp/Resources"


def load_json(path):
    """Reads JSON that may have comments and trailing commas, as some of the source projects do."""
    text = Path(path).read_text(encoding="utf-8-sig")
    string = r'("(?:\\.|[^"\\])*")'
    text = re.sub(string + r"|//[^\n]*|/\*.*?\*/", lambda m: m.group(1) or "", text, flags=re.S)
    text = re.sub(string + r"|,(\s*[}\]])", lambda m: m.group(1) or m.group(2), text)
    return json.loads(text)


def load_guide():
    return json.loads(GUIDE.read_text())


def save_guide(guide):
    GUIDE.write_text(json.dumps(guide, separators=(",", ":")))


def scene_of(node):
    """The room of a node such as "Town[left1]"."""
    return node.split("[")[0]


def player_data_fields():
    """The names of everything the game keeps in its save, from tools/dump."""
    lines = (OUT / "pd.txt").read_text().splitlines()
    return {line.split()[3] for line in lines if line.startswith("F")}


class SceneObjects:
    """Every named object in every room and where it is, as read_objects.py found them."""

    def __init__(self):
        self.rooms = json.loads((OUT / "objects.json").read_text())

    def __contains__(self, scene):
        return scene in self.rooms

    def named(self, scene, name):
        """The positions of the objects with this name."""
        return [[x, y] for path, x, y, _ in self.rooms.get(scene, []) if path.rsplit("/", 1)[-1] == name]

    def position(self, scene, name):
        found = self.named(scene, name)
        if not found:
            raise KeyError(f"There is no {name} in {scene}")
        return found[0]

    def ending_with(self, scene, path_end):
        """The positions of the objects whose whole path ends like this."""
        return [[x, y] for path, x, y, _ in self.rooms.get(scene, []) if path.endswith(path_end)]
