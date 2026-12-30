"""Writes out/objects.json: the path, position and state of every object in every room of the game."""

import json
from multiprocessing import Pool

from common import OUT
from game_files import DATA, Room, scene_numbers


def read(name):
    try:
        room = Room(name)
        found = []
        for owner in room.owners():
            if owner in room.objects:
                x, y = room.to_world(owner)
                path = "/".join(reversed(room.names(owner)))
                found.append((path, round(x, 2), round(y, 2), int(room.objects[owner]["m_IsActive"])))
        return name, found, None
    except Exception as error:  # one broken room should not stop the rest
        return name, None, repr(error)[:200]


def main():
    def size(name):
        return (DATA / f"level{scene_numbers()[name]}").stat().st_size

    names = [name for name, number in scene_numbers().items() if (DATA / f"level{number}").exists()]
    rooms, errors = {}, {}
    with Pool() as pool:
        for name, found, error in pool.imap_unordered(read, sorted(names, key=size, reverse=True)):
            if error:
                errors[name] = error
            else:
                rooms[name] = found
    (OUT / "objects.json").write_text(json.dumps(rooms))
    print(f"{len(rooms)} rooms, {sum(map(len, rooms.values()))} objects, errors: {errors or 'none'}")


if __name__ == "__main__":
    main()
