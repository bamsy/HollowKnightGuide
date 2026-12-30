"""Adds the rooms where geo is quick to earn.

Reads from the game's files what the enemies in every room are worth, and how close they are to spikes and acid. The
spots that players recommend come first.
"""

import math
import re
from multiprocessing import Pool

from common import load_guide, save_guide
from game_files import BOX, CIRCLE, EDGE, POLYGON, Room, scene_numbers

# Where players go for geo, checked against the enemies and the spikes in the game's files. The hoppers and the King's
# Station guards are the ones named most often in the Steam discussions (2017 to 2019).
RECOMMENDED = {
    "Deepnest_East_08": "Beat the hoppers right below the Colosseum, leave by the other exit and come straight back in:"
    " they are all back. Only the pit at the bottom left has spikes",
    "Ruins2_04": "Beat the big guards and the husks left of King's Station. They are back after you rest at the bench in"
    " the station",
    "Fungus1_21": "Beat the three Moss Knights here. They are back after you rest at a bench",
    "Fungus2_29": "Beat the two big Shrumal Ogres and the others here. They are back after you rest at a bench",
}
# The mantises make peace, the Beast's Den shuts behind you, and the rest is not a place to walk to.
NOT_HERE = re.compile("Fungus2_13|Deepnest_Spider_Town|GG_|White_Palace|Dream_|Room_|Crossroads")

LEAST_GEO = 90  # for a room to be worth it
MOST_GEO_PER_ENEMY = 60  # more than that is a boss
MOST_SPIKES = 30  # units of length
MOST_NEAR_SPIKES = 0.2  # part of the enemies
NEAR = 8  # units

NAIL_DAMAGE = 13
SECONDS_PER_HIT = 0.45
WALKING_SPEED = 8.3

# How PersistentBoolItem says whether an enemy comes back
GONE_FOR_GOOD, NOT_REMEMBERED = 0, -1


def read_enemies(scene):
    """[name, health, geo, whether it is there from the start, how it comes back, in a fight, path] of each enemy."""
    room = Room(scene, scripts=("HealthManager", "PersistentBoolItem"))
    comes_back = {script.owner: script.data[32] for script in room.scripts["PersistentBoolItem"]}
    enemies = []
    for script in room.scripts["HealthManager"]:
        # The fields of HealthManager in their order; the ones without a name are not needed here.
        at = 32 + 12 + 24 + 72 + 48 + 36
        health = script.integer(at)
        at += 8 + 12 + 4 + 12
        fight = script.long(at + 4)
        at += 36
        name_length = script.integer(at)
        assert 0 <= name_length < 200, f"The fields of HealthManager are different in {scene}"
        at += 4 + (name_length + 3) // 4 * 4
        small, medium, large = (script.integer(at + 4 * i) for i in range(3))
        names = room.names(script.owner)
        enemies.append(
            dict(
                name=names[0],
                health=health,
                geo=small + 5 * medium + 25 * large,
                active=room.is_active(script.owner),
                comes_back=comes_back.get(script.owner, NOT_REMEMBERED),
                in_fight=fight != 0 or any("attle" in name for name in names[1:]),
            )
        )
    return scene, enemies


def read_spikes(scene):
    """How long the spikes, thorns and acid of a room are together, and which part of its enemies is close to them."""
    room = Room(scene, colliders=(BOX, POLYGON, EDGE, CIRCLE), scripts=("HealthManager", "DamageHero"))
    enemies = {script.owner for script in room.scripts["HealthManager"]}
    hurts = {script.owner for script in room.scripts["DamageHero"] if script.integer(32) > 0}
    spikes = []
    for kind, collider in room.colliders:
        owner = collider["m_GameObject"]["m_PathID"]
        if owner in hurts and room.is_active(owner) and not enemies.intersection(room.family(owner)):
            spikes += room.outlines(kind, collider)

    def extent(line, axis):
        return max(point[axis] for point in line) - min(point[axis] for point in line)

    def is_near_spikes(place):
        return any(math.dist(place, point) < NEAR for line in spikes for point in line)

    length = sum(max(extent(line, 0), extent(line, 1)) for line in spikes)
    places = [room.to_world(owner) for owner in enemies if room.is_active(owner)]
    near = sum(is_near_spikes(place) for place in places) / max(1, len(places))
    return scene, round(length), round(near, 2)


def seconds_to_beat(enemy):
    extra = 15 if enemy["health"] >= 100 else 10 if enemy["name"].startswith("Super Spitter") else 0
    return enemy["health"] / NAIL_DAMAGE * SECONDS_PER_HIT + 1 + extra


def farm(scene, enemies, size):
    """The entry in guide.json for a room, or None when it is not worth it."""
    enemies = [
        enemy
        for enemy in enemies
        if enemy["active"]
        and enemy["comes_back"] != GONE_FOR_GOOD
        and not enemy["in_fight"]
        and "Turret" not in enemy["name"]
        and 0 < enemy["geo"] < MOST_GEO_PER_ENEMY
    ]
    geo = sum(enemy["geo"] for enemy in enemies)
    if geo < LEAST_GEO:
        return None
    width, height = size
    walking = (width + height * 0.5) / WALKING_SPEED * 1.5 + 4
    return dict(
        scene=scene,
        geo=geo,
        # what is back as soon as the player comes back in, without a rest
        again=sum(enemy["geo"] for enemy in enemies if enemy["comes_back"] == NOT_REMEMBERED),
        secs=round(sum(seconds_to_beat(enemy) for enemy in enemies) + walking),
    )


def main():
    guide = load_guide()
    with Pool() as pool:
        scenes = [x for x in scene_numbers() if x in guide["area"] and not NOT_HERE.match(x)]
        rooms = pool.map(read_enemies, scenes, chunksize=2)
        farms = [farm(scene, enemies, guide["tile"].get(scene, (100, 40))) for scene, enemies in rooms]
        farms = [x for x in farms if x]
        spikes = pool.map(read_spikes, [x["scene"] for x in farms], chunksize=1)

    good, dangerous = [], []
    for entry, (scene, length, near) in zip(farms, spikes):
        if length > MOST_SPIKES or near > MOST_NEAR_SPIKES:
            dangerous.append(scene)
            continue
        entry["spikes"] = length
        if scene in RECOMMENDED:
            entry["how"] = RECOMMENDED[scene]
        good.append(entry)
    assert sum("how" in entry for entry in good) == len(RECOMMENDED)
    guide["farms"] = good
    save_guide(guide)
    print(f"farms: {len(good)} rooms; too many spikes in {', '.join(dangerous)}")


if __name__ == "__main__":
    main()
